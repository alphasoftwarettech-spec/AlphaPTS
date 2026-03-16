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
    /// MJPEG HTTP Stream Viewer
    /// PictureBox'a canlı görüntü akışını gösterir
    /// </summary>
    public class MJPEGStreamViewer : IDisposable
    {
        private PictureBox _pictureBox;
        private string _streamUrl;
        private string _username;
        private string _password;
        private CancellationTokenSource _cancellation;
        private Thread _streamThread;
        private bool _isRunning;

        public event EventHandler<Exception> OnError;
        public event EventHandler<string> OnLog;

        public bool IsRunning => _isRunning;

        public MJPEGStreamViewer(PictureBox pictureBox)
        {
            _pictureBox = pictureBox ?? throw new ArgumentNullException(nameof(pictureBox));
        }

        /// <summary>
        /// MJPEG stream'i dinlemeye başla
        /// </summary>
        public void StartStream(string streamUrl, string username = "", string password = "")
        {
            if (_isRunning)
                StopStream();

            _streamUrl = streamUrl;
            _username = username;
            _password = password;
            _cancellation = new CancellationTokenSource();
            _isRunning = true;

            _streamThread = new Thread(() => StreamWorker())
            {
                IsBackground = true,
                Name = "MJPEG Stream Thread"
            };
            _streamThread.Start();

            LogMessage("MJPEG stream başladı: " + streamUrl);
        }

        /// <summary>
        /// Stream'i durdur
        /// </summary>
        public void StopStream()
        {
            _isRunning = false;
            _cancellation?.Cancel();
            _streamThread?.Join(5000);
            LogMessage("MJPEG stream durduruldu");
        }

        /// <summary>
        /// Stream worker thread
        /// </summary>
        private void StreamWorker()
        {
            try
            {
                while (_isRunning && !_cancellation.Token.IsCancellationRequested)
                {
                    try
                    {
                        ProcessMJPEGStream();
                    }
                    catch (Exception ex)
                    {
                        OnError?.Invoke(this, ex);
                        LogMessage($"Stream hatası: {ex.Message}");
                        Thread.Sleep(3000); // Reconnect delay
                    }
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// MJPEG stream'i işle
        /// </summary>
        private void ProcessMJPEGStream()
        {
            var request = (HttpWebRequest)WebRequest.Create(_streamUrl);
            request.Timeout = 5000;
            request.ReadWriteTimeout = 5000;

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

                // Content-Type: multipart/x-mixed-replace; boundary=boundary
                string contentType = response.ContentType;
                string boundary = ExtractBoundary(contentType);

                if (string.IsNullOrEmpty(boundary))
                {
                    throw new Exception("MJPEG boundary bulunamadı");
                }

                using (var stream = response.GetResponseStream())
                using (var reader = new BinaryReader(stream))
                {
                    byte[] buffer = new byte[65536]; // 64KB
                    byte[] jpegBuffer = new byte[2097152]; // 2MB
                    int jpegIndex = 0;

                    while (_isRunning && !_cancellation.Token.IsCancellationRequested)
                    {
                        int bytesRead = reader.Read(buffer, 0, buffer.Length);
                        if (bytesRead == 0)
                            break;

                        // Buffer'ı jpeg buffer'a kopyala
                        for (int i = 0; i < bytesRead; i++)
                        {
                            jpegBuffer[jpegIndex++] = buffer[i];

                            // JPEG end marker (0xFFD9) bul
                            if (jpegIndex >= 2 && 
                                jpegBuffer[jpegIndex - 2] == 0xFF && 
                                jpegBuffer[jpegIndex - 1] == 0xD9)
                            {
                                // JPEG start (0xFFD8) bul
                                int jpegStart = -1;
                                for (int j = jpegIndex - 2; j >= 1; j--)
                                {
                                    if (jpegBuffer[j - 1] == 0xFF && jpegBuffer[j] == 0xD8)
                                    {
                                        jpegStart = j - 1;
                                        break;
                                    }
                                }

                                if (jpegStart >= 0)
                                {
                                    try
                                    {
                                        // JPEG frame'i çıkar ve göster
                                        byte[] jpegData = new byte[jpegIndex - jpegStart];
                                        Array.Copy(jpegBuffer, jpegStart, jpegData, 0, jpegData.Length);

                                        DisplayFrame(jpegData);

                                        // Buffer'ı sıfırla
                                        jpegIndex = 0;
                                    }
                                    catch (ArgumentException)
                                    {
                                        // Invalid JPEG frame data, skip and continue
                                        jpegIndex = 0;
                                    }
                                }
                            }

                            // Buffer overflow kontrol
                            if (jpegIndex >= jpegBuffer.Length - 1)
                            {
                                jpegIndex = 0;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// JPEG frame'i PictureBox'da göster
        /// </summary>
        private void DisplayFrame(byte[] jpegData)
        {
            try
            {
                using (var ms = new MemoryStream(jpegData))
                {
                    var image = Image.FromStream(ms);
                    
                    if (_pictureBox.InvokeRequired)
                    {
                        _pictureBox.Invoke(new Action(() =>
                        {
                            var oldImage = _pictureBox.Image;
                            _pictureBox.Image = image;
                            oldImage?.Dispose();
                        }));
                    }
                    else
                    {
                        var oldImage = _pictureBox.Image;
                        _pictureBox.Image = image;
                        oldImage?.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// Content-Type'dan boundary parametresini çıkar
        /// Örn: "multipart/x-mixed-replace; boundary=--boundary" -> "--boundary"
        /// </summary>
        private string ExtractBoundary(string contentType)
        {
            if (string.IsNullOrEmpty(contentType))
                return null;

            const string boundaryKey = "boundary=";
            int index = contentType.IndexOf(boundaryKey, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                return null;

            string boundary = contentType.Substring(index + boundaryKey.Length).Trim();
            if (boundary.StartsWith("\""))
                boundary = boundary.Trim('"');

            return boundary;
        }

        private void LogMessage(string message)
        {
            OnLog?.Invoke(this, $"[MJPEG] {message}");
        }

        public void Dispose()
        {
            StopStream();
            _pictureBox?.Dispose();
            _cancellation?.Dispose();
        }
    }
}
