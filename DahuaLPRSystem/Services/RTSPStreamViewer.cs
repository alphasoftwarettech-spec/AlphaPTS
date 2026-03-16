using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AlphaPTS.Services
{
    /// <summary>
    /// RTSP Stream Viewer - FFmpeg ile
    /// RTSP stream'ini PictureBox'da gösterir
    /// Performance optimized: Frame coalescing + throttling
    /// </summary>
    public class RTSPStreamViewer : IDisposable
    {
        private PictureBox _pictureBox;
        private string _rtspUrl;
        private Process _ffmpegProcess;
        private bool _isRunning;
        private CancellationTokenSource _cancellation;

        // ✅ Performance: Frame coalescing - sadece son frame UI'a gider
        private volatile Bitmap _latestDecodedFrame;  // Pre-decoded bitmap (decode off UI thread)
        private int _uiUpdatePending = 0;

        // ✅ STABILITY: Network reconnect optimization for RssCamera
        private DateTime _lastUIUpdate = DateTime.MinValue;
        private readonly TimeSpan _minFrameInterval = TimeSpan.FromMilliseconds(200); // 5 FPS (smoother)
        
        // ✅ STABILITY: Watchdog - stream stall detection (RssCamera can be slow)
        private DateTime _lastFrameReceived = DateTime.Now;
        private readonly TimeSpan _watchdogTimeout = TimeSpan.FromSeconds(120); // 120s (very tolerant for RssCamera)

        // ✅ Performance: Previous byte for marker detection across buffer boundaries
        private byte _previousByte = 0;

        public event EventHandler<Exception> OnError;
        public event EventHandler<string> OnLog;

        public bool IsRunning => _isRunning;

        public RTSPStreamViewer(PictureBox pictureBox)
        {
            _pictureBox = pictureBox ?? throw new ArgumentNullException(nameof(pictureBox));
        }

        /// <summary>
        /// RTSP stream'i başlat
        /// </summary>
        public void StartStream(string rtspUrl, string username = "", string password = "")
        {
            if (_isRunning)
                StopStream();

            _rtspUrl = rtspUrl;
            _cancellation = new CancellationTokenSource();
            _isRunning = true;

            // ✅ Use dedicated thread (LongRunning) to avoid ThreadPool starvation
            Task.Factory.StartNew(
                () => StreamWorker(username, password),
                _cancellation.Token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default
            );
            LogMessage("RTSP stream başladı: " + rtspUrl);
        }

        /// <summary>
        /// Stream worker - FFmpeg process
        /// </summary>
        private async Task StreamWorker(string username, string password)
        {
            int reconnectAttempts = 0;
            int maxReconnectDelay = 10000; // Max 10 saniye

            try
            {
                while (_isRunning && !_cancellation.Token.IsCancellationRequested)
                {
                    try
                    {
                        reconnectAttempts = 0; // Başarılı bağlantıda sıfırla
                        await RunFFmpegStream(username, password);
                    }
                    catch (Exception ex)
                    {
                        if (_isRunning && !_cancellation.Token.IsCancellationRequested)
                        {
                            reconnectAttempts++;
                            // Progressive delay: 1s, 2s, 4s, 8s, max 10s
                            int delay = Math.Min(1000 * (int)Math.Pow(2, reconnectAttempts - 1), maxReconnectDelay);

                            // Sadece ilk 3 denemede log yaz (spam önleme)
                            if (reconnectAttempts <= 3)
                            {
                                OnError?.Invoke(this, ex);
                                LogMessage($"Stream hatası: {ex.Message} - {delay / 1000}s sonra reconnect...");
                            }

                            await Task.Delay(delay, _cancellation.Token);
                        }
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// FFmpeg ile RTSP stream'ini JPEG frame'lerine çevir
        /// </summary>
        private async Task RunFFmpegStream(string username, string password)
        {
            // FFmpeg yolunu bul
            var ffmpegPath = FindFFmpeg();
            if (string.IsNullOrEmpty(ffmpegPath))
            {
                throw new Exception("FFmpeg bulunamadı. Lütfen FFmpeg'i yükleyin.");
            }

            // RTSP URL'sini username/password ile formatlayın
            var rtspUrl = FormatRtspUrl(_rtspUrl, username, password);

            // ✅ STABILITY FIX: FFmpeg arguments optimized for RssCamera
            // -rtsp_transport tcp (UDP yerine TCP - daha stabil)
            // -timeout 30s - bağlantı timeout'u
            // -fflags nobuffer - buffer'ı devre dışı bırak (canlı stream için daha iyi)
            // -analyzeduration 5s - format analiz zamanı
            // fps=5 - 5 frame/saniye (stabillik için)
            // -q:v 7 - kalite
            var arguments = $"-rtsp_transport tcp -timeout 30000000 " +
                            $"-fflags nobuffer -analyzeduration 5000000 " +
                            $"-i \"{rtspUrl}\" " +
                            $"-vf \"fps=5,scale=1280:720\" -f mjpeg -q:v 7 pipe:1";

            System.Diagnostics.Debug.WriteLine($"[RTSP] FFmpeg path: {ffmpegPath}");
            System.Diagnostics.Debug.WriteLine($"[RTSP] FFmpeg args: {arguments}");

            var psi = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            _ffmpegProcess = Process.Start(psi);

            if (_ffmpegProcess == null)
                throw new Exception("FFmpeg process başlatılamadı");

            // Stderr'i ayrı thread'de oku (blocking önlemek için)
            _ = Task.Run(() =>
            {
                try
                {
                    string line;
                    while ((line = _ffmpegProcess?.StandardError?.ReadLine()) != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[FFMPEG] {line}");
                    }
                }
                catch (ObjectDisposedException)
                {
                    // Process was disposed during error reading
                }
            });

            try
            {
                var stream = _ffmpegProcess.StandardOutput.BaseStream;
                byte[] buffer = new byte[16384]; // Larger buffer for fewer reads
                int bytesRead;
                bool foundStart = false;
                _previousByte = 0;

                // ✅ Bellek sızıntısı önleme - frame boyutu sınırı (max 5MB)
                const int MAX_FRAME_SIZE = 5 * 1024 * 1024;
                byte[] frameBuffer = new byte[MAX_FRAME_SIZE];
                int frameBufferPos = 0;

                try
                {

                    while (_isRunning && !_cancellation.Token.IsCancellationRequested)
                    {
                        // ✅ Watchdog: Check for stream stall
                        if ((DateTime.Now - _lastFrameReceived) > _watchdogTimeout)
                        {
                            throw new Exception($"Stream stall detected - no frames for {_watchdogTimeout.TotalSeconds:F0} seconds");
                        }

                        bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, _cancellation.Token);

                        if (bytesRead == 0)
                        {
                            await Task.Delay(50, _cancellation.Token);
                            continue;
                        }

                        // ✅ JPEG frame'leri bul - buffer boundary safe
                        for (int i = 0; i < bytesRead; i++)
                        {
                            byte currentByte = buffer[i];

                            // JPEG start marker (0xFFD8) - check with previous byte for boundary
                            bool isStartMarker = (_previousByte == 0xFF && currentByte == 0xD8) ||
                                                 (i > 0 && buffer[i - 1] == 0xFF && currentByte == 0xD8);

                            if (isStartMarker)
                            {
                                frameBufferPos = 0;
                                frameBuffer[frameBufferPos++] = 0xFF;
                                frameBuffer[frameBufferPos++] = 0xD8;
                                foundStart = true;
                                _previousByte = currentByte;
                                continue;
                            }

                            if (foundStart)
                            {
                                // ✅ Bellek sızıntısı önleme - frame boyutunu kontrol et
                                if (frameBufferPos >= MAX_FRAME_SIZE)
                                {
                                    System.Diagnostics.Debug.WriteLine($"[RTSP] Frame too large ({frameBufferPos} bytes), dropping");
                                    frameBufferPos = 0;
                                    foundStart = false;
                                    continue;
                                }
                                frameBuffer[frameBufferPos++] = currentByte;
                            }

                            // JPEG end marker (0xFFD9) - check with previous byte for boundary
                            bool isEndMarker = (_previousByte == 0xFF && currentByte == 0xD9) ||
                                               (i > 0 && buffer[i - 1] == 0xFF && currentByte == 0xD9);

                            if (foundStart && isEndMarker)
                            {
                                if (frameBufferPos > 500) // Valid JPEG (min size)
                                {
                                    _lastFrameReceived = DateTime.Now;
                                    
                                    // ✅ DEBUG: Frame geldi mi kontrol et
                                    System.Diagnostics.Debug.WriteLine($"[RTSP] Frame received: {frameBufferPos} bytes");

                                    // ✅ Performance: Throttle UI updates
                                    if ((DateTime.Now - _lastUIUpdate) >= _minFrameInterval)
                                    {
                                        byte[] jpegData = new byte[frameBufferPos];
                                        Array.Copy(frameBuffer, jpegData, frameBufferPos);
                                        EnqueueFrame(jpegData);
                                        System.Diagnostics.Debug.WriteLine($"[RTSP] Frame enqueued for display");
                                    }
                                    // Else: drop frame (UI can't keep up)
                                }
                                frameBufferPos = 0;
                                foundStart = false;
                            }

                            _previousByte = currentByte;
                        }
                    }
                }
                finally
                {
                    frameBuffer = null;
                }
            }
            finally
            {
                if (_ffmpegProcess != null && !_ffmpegProcess.HasExited)
                {
                    _ffmpegProcess.Kill();
                    _ffmpegProcess.WaitForExit(3000);
                }
                _ffmpegProcess?.Dispose();
                _ffmpegProcess = null;
            }
        }

        /// <summary>
        /// RTSP URL'sini username/password ile formatlayın
        /// rtsp://ip:port/path → rtsp://user:pass@ip:port/path
        /// </summary>
        private string FormatRtspUrl(string rtspUrl, string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return rtspUrl;

            // rtsp://192.168.1.246:554/rtsp/streaming?channel=1
            // → rtsp://user:pass@192.168.1.246:554/rtsp/streaming?channel=1
            var uri = new Uri(rtspUrl);
            return $"{uri.Scheme}://{username}:{password}@{uri.Host}:{uri.Port}{uri.PathAndQuery}";
        }

        /// <summary>
        /// FFmpeg path'ini bul
        /// </summary>
        private string FindFFmpeg()
        {
            // Mevcut dizinde kontrol et
            var localFFmpeg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");
            if (File.Exists(localFFmpeg))
                return localFFmpeg;

            // PATH environment variable'ında kontrol et
            var pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathEnv))
            {
                foreach (var path in pathEnv.Split(Path.PathSeparator))
                {
                    var ffmpegPath = Path.Combine(path, "ffmpeg.exe");
                    if (File.Exists(ffmpegPath))
                        return ffmpegPath;
                }
            }

            // Yaygın konumları kontrol et
            var commonPaths = new[]
            {
                "C:\\ffmpeg\\bin\\ffmpeg.exe",
                "C:\\Program Files\\ffmpeg\\bin\\ffmpeg.exe",
                "C:\\Program Files (x86)\\ffmpeg\\bin\\ffmpeg.exe",
            };

            foreach (var path in commonPaths)
            {
                if (File.Exists(path))
                    return path;
            }

            return null;
        }

        /// <summary>
        /// ✅ Performance: Frame coalescing - decode OFF UI thread, queue for display
        /// Only the latest frame is displayed, preventing UI backlog
        /// </summary>
        private void EnqueueFrame(byte[] jpegData)
        {
            // ✅ DECODE OFF UI THREAD - This is the key performance fix
            // ✅ MEMORY LEAK FIX: MemoryStream'i doğru dispose et
            Bitmap decoded = null;
            try
            {
                System.Diagnostics.Debug.WriteLine($"[RTSP] Decoding frame: {jpegData.Length} bytes");
                
                using (var ms = new MemoryStream(jpegData, false)) // false = don't buffer entire array
                {
                    using (var img = Image.FromStream(ms, false, false))
                    {
                        decoded = new Bitmap(img);
                    }
                }
                
                System.Diagnostics.Debug.WriteLine($"[RTSP] Frame decoded successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RTSP] Decode error: {ex.Message}");
                decoded?.Dispose();
                return; // Invalid JPEG, skip
            }

            // Store decoded bitmap, dispose old one
            var old = System.Threading.Interlocked.Exchange(ref _latestDecodedFrame, decoded);
            old?.Dispose();

            // Only enqueue one UI update at a time
            if (System.Threading.Interlocked.Exchange(ref _uiUpdatePending, 1) == 0)
            {
                PostBitmapToUI();
            }
        }

        /// <summary>
        /// Post pre-decoded bitmap to UI thread (minimal UI work)
        /// </summary>
        private void PostBitmapToUI()
        {
            try
            {
                if (_pictureBox == null || _pictureBox.IsDisposed)
                {
                    System.Threading.Interlocked.Exchange(ref _uiUpdatePending, 0);
                    return;
                }

                _pictureBox.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        // Reset pending flag first
                        System.Threading.Interlocked.Exchange(ref _uiUpdatePending, 0);

                        if (_pictureBox == null || _pictureBox.IsDisposed)
                            return;

                        // Get pre-decoded bitmap (already decoded off UI thread)
                        var bmp = System.Threading.Interlocked.Exchange(ref _latestDecodedFrame, null);
                        if (bmp == null)
                            return;

                        // ✅ UI thread only does: swap image + dispose old (FAST)
                        var oldImage = _pictureBox.Image;
                        _pictureBox.Image = bmp;
                        _lastUIUpdate = DateTime.Now;
                        oldImage?.Dispose();
                    }
                    catch (ObjectDisposedException) { }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[RTSP_DISPLAY] Error: {ex.Message}");
                    }
                }));
            }
            catch (ObjectDisposedException)
            {
                System.Threading.Interlocked.Exchange(ref _uiUpdatePending, 0);
            }
        }

        /// <summary>
        /// JPEG frame'i PictureBox'da göster (legacy - direct call)
        /// </summary>
        private void DisplayFrame(byte[] jpegData)
        {
            try
            {
                // JPEG data doğrulaması
                if (jpegData == null || jpegData.Length < 100)
                    return;

                // MemoryStream'den bağımsız bir Image oluştur
                Image newImage = null;
                try
                {
                    using (var ms = new MemoryStream(jpegData, false))
                    {
                        // Bitmap kopyası oluştur (stream'den bağımsız)
                        using (var tempImage = Image.FromStream(ms, false, false))
                        {
                            newImage = new Bitmap(tempImage);
                        }
                    }
                }
                catch
                {
                    return; // Geçersiz JPEG, atla
                }

                if (newImage == null)
                    return;

                // PictureBox disposed olmuş olabilir
                if (_pictureBox == null || _pictureBox.IsDisposed)
                {
                    newImage.Dispose();
                    return;
                }

                if (_pictureBox.InvokeRequired)
                {
                    _pictureBox.BeginInvoke(new Action(() =>
                    {
                        if (_pictureBox != null && !_pictureBox.IsDisposed)
                        {
                            var oldImage = _pictureBox.Image;
                            _pictureBox.Image = newImage;
                            oldImage?.Dispose();
                        }
                        else
                        {
                            newImage?.Dispose();
                        }
                    }));
                }
                else
                {
                    var oldImage = _pictureBox.Image;
                    _pictureBox.Image = newImage;
                    oldImage?.Dispose();
                }
            }
            catch (ObjectDisposedException)
            {
                // PictureBox disposed, sessizce geç
            }
            catch (Exception ex)
            {
                // Sadece kritik hatalarda log
                System.Diagnostics.Debug.WriteLine($"[RTSP_DISPLAY] Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Stream'i durdur
        /// </summary>
        public void StopStream()
        {
            _isRunning = false;
            _cancellation?.Cancel();

            try
            {
                if (_ffmpegProcess != null && !_ffmpegProcess.HasExited)
                {
                    _ffmpegProcess.Kill();
                    _ffmpegProcess.WaitForExit(3000);
                }
                _ffmpegProcess?.Dispose();
            }
            catch (InvalidOperationException)
            {
                // Process already exited or disposed
            }

            LogMessage("RTSP stream durduruldu");
        }

        private void LogMessage(string message)
        {
            OnLog?.Invoke(this, $"[RTSP] {message}");
        }

        public void Dispose()
        {
            StopStream();
            _cancellation?.Dispose();

            // ✅ Dispose any pending decoded frame
            var pendingFrame = System.Threading.Interlocked.Exchange(ref _latestDecodedFrame, null);
            pendingFrame?.Dispose();

            // ⚠️ Do NOT dispose _pictureBox - it's owned by the Form, not by us
            _pictureBox = null;
        }
    }
}
