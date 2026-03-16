using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Snapshot Polling Stream Viewer
    /// Her 500ms'de snapshot al ve PictureBox'da göster
    /// Dayzip ve benzer kameralar için çalışır
    /// </summary>
    public class SnapshotStreamViewer : IDisposable
    {
        private PictureBox _pictureBox;
        private string _snapshotUrl;
        private string _username;
        private string _password;
        private CancellationTokenSource _cancellation;
        private Thread _pollThread;
        private bool _isRunning;
        private const int POLL_INTERVAL_MS = 500; // 500ms = 2 FPS
        private const int HEALTH_CHECK_INTERVAL_MS = 30000; // 30 saniye
        private const int MAX_CONSECUTIVE_ERRORS = 5;
        private int _consecutiveErrors = 0;
        private DateTime _lastSuccessfulFrame = DateTime.Now;

        public event EventHandler<Exception> OnError;
        public event EventHandler<string> OnLog;
        public event EventHandler<bool> OnConnectionStatusChanged;

        public bool IsRunning => _isRunning;

        public SnapshotStreamViewer(PictureBox pictureBox)
        {
            _pictureBox = pictureBox ?? throw new ArgumentNullException(nameof(pictureBox));
        }

        /// <summary>
        /// Snapshot stream'i dinlemeye başla (polling)
        /// </summary>
        public void StartStream(string snapshotUrl, string username = "", string password = "")
        {
            if (_isRunning)
                StopStream();

            _snapshotUrl = snapshotUrl;
            _username = username;
            _password = password;
            _cancellation = new CancellationTokenSource();
            _isRunning = true;

            _pollThread = new Thread(() => PollWorker())
            {
                IsBackground = true,
                Name = "Snapshot Poll Thread"
            };
            _pollThread.Start();

            LogMessage("Snapshot polling başladı: " + snapshotUrl);
        }

        /// <summary>
        /// Stream'i durdur
        /// </summary>
        public void StopStream()
        {
            _isRunning = false;
            _cancellation?.Cancel();
            _pollThread?.Join(5000);
            LogMessage("Snapshot polling durduruldu");
        }

        /// <summary>
        /// Polling worker thread
        /// Her POLL_INTERVAL_MS'de yeni snapshot çekmek
        /// Health check: 30 saniyede bir durum kontrolü yap
        /// </summary>
        private void PollWorker()
        {
            try
            {
                DateTime lastHealthCheck = DateTime.Now;

                while (_isRunning && !_cancellation.Token.IsCancellationRequested)
                {
                    try
                    {
                        var jpegData = FetchSnapshot();
                        if (jpegData != null && jpegData.Length > 0)
                        {
                            DisplayFrame(jpegData);
                            _lastSuccessfulFrame = DateTime.Now;
                            _consecutiveErrors = 0; // Başarılı frame alındı, hata sayısını sıfırla
                        }
                    }
                    catch (Exception ex)
                    {
                        _consecutiveErrors++;
                        OnError?.Invoke(this, ex);
                        LogMessage($"Snapshot hatası ({_consecutiveErrors}/{MAX_CONSECUTIVE_ERRORS}): {ex.Message}");

                        // 5 hatadan sonra bağlantı kesildi say
                        if (_consecutiveErrors >= MAX_CONSECUTIVE_ERRORS)
                        {
                            OnConnectionStatusChanged?.Invoke(this, false);
                            LogMessage("Bağlantı kesildi - reconnect deneniyor...");
                            _consecutiveErrors = 0; // Sayacı sıfırla
                        }
                    }

                    // Health check: 30 saniyede bir yapıl
                    if ((DateTime.Now - lastHealthCheck).TotalMilliseconds >= HEALTH_CHECK_INTERVAL_MS)
                    {
                        PerformHealthCheck();
                        lastHealthCheck = DateTime.Now;
                    }

                    // Bir sonraki poll'a kadar bekle
                    Thread.Sleep(POLL_INTERVAL_MS);
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// Health check: Bağlantı sağlık kontrolü
        /// 60 saniyeden fazla başarılı frame gelmezse reconnect dene
        /// </summary>
        private void PerformHealthCheck()
        {
            var timeSinceLastFrame = DateTime.Now - _lastSuccessfulFrame;
            
            if (timeSinceLastFrame.TotalSeconds > 60)
            {
                LogMessage($"⚠️ Health Check: {timeSinceLastFrame.TotalSeconds:F1}s boyunca frame gelmedi - reconnect deneniyor...");
                OnConnectionStatusChanged?.Invoke(this, false);
                _lastSuccessfulFrame = DateTime.Now; // Timer'ı reset et
            }
            else
            {
                LogMessage($"✅ Health Check: {timeSinceLastFrame.TotalSeconds:F1}s, bağlantı sağlam");
            }
        }

        /// <summary>
        /// Kameradan snapshot al
        /// </summary>
        private byte[] FetchSnapshot()
        {
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(_snapshotUrl);
                request.Timeout = 3000; // 3 saniyelik timeout
                request.ReadWriteTimeout = 3000;
                request.KeepAlive = false;

                // Basic Auth
                if (!string.IsNullOrEmpty(_username))
                {
                    var authString = Convert.ToBase64String(
                        Encoding.ASCII.GetBytes($"{_username}:{_password}"));
                    request.Headers[HttpRequestHeader.Authorization] = $"Basic {authString}";
                }

                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode != HttpStatusCode.OK)
                    {
                        throw new Exception($"HTTP {response.StatusCode}");
                    }

                    using (var stream = response.GetResponseStream())
                    using (var ms = new MemoryStream())
                    {
                        byte[] buffer = new byte[4096];
                        int bytesRead;
                        while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            ms.Write(buffer, 0, bytesRead);
                        }

                        return ms.ToArray();
                    }
                }
            }
            catch (WebException ex)
            {
                // Bağlantı hatası - reconnect için exception throw et
                throw ex;
            }
        }

        /// <summary>
        /// JPEG frame'i PictureBox'da göster
        /// </summary>
        private void DisplayFrame(byte[] jpegData)
        {
            try
            {
                // JPEG signature kontrol et (0xFFD8)
                if (jpegData.Length < 2 || jpegData[0] != 0xFF || jpegData[1] != 0xD8)
                {
                    throw new Exception("Geçersiz JPEG verisi");
                }

                using (var ms = new MemoryStream(jpegData))
                {
                    var image = Image.FromStream(ms);
                    
                    if (_pictureBox.InvokeRequired)
                    {
                        _pictureBox.Invoke(new Action(() =>
                        {
                            var oldImage = _pictureBox.Image;
                            _pictureBox.Image = (Image)image.Clone();
                            oldImage?.Dispose();
                            image?.Dispose();
                        }));
                    }
                    else
                    {
                        var oldImage = _pictureBox.Image;
                        _pictureBox.Image = (Image)image.Clone();
                        oldImage?.Dispose();
                        image?.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        private void LogMessage(string message)
        {
            OnLog?.Invoke(this, $"[Snapshot] {message}");
        }

        public void Dispose()
        {
            StopStream();
            _pictureBox?.Dispose();
            _cancellation?.Dispose();
        }
    }
}
