using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AlphaPTS.Services
{
    /// <summary>
    /// RTSP Stream İşleme Servisi
    /// 
    /// Sorumluluğu:
    /// 1. RTSP stream'ini bağlantısını test et
    /// 2. Stream'den frame'ler çek
    /// 3. Her frame'i plaka tanıma algoritmalarına gönder
    /// </summary>
    public class StreamProcessingService : IDisposable
    {
        private HttpClient _httpClient;
        private CancellationTokenSource _cancellation;
        private string _rtspUrl;
        private bool _isProcessing;

        public bool IsProcessing => _isProcessing;

        public event EventHandler<byte[]> OnFrameReceived;
        public event EventHandler<string> OnLog;
        public event EventHandler<Exception> OnError;

        public StreamProcessingService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        /// <summary>
        /// RTSP stream'ine bağlantı testi yap
        /// </summary>
        public async Task<bool> TestConnectionAsync(string rtspUrl, string username, string password)
        {
            try
            {
                // RTSP bağlantısı TCP port 554'e ölçülür
                var ipPort = rtspUrl.Split(':');
                if (ipPort.Length < 2)
                    return false;

                var ip = ipPort[1].Trim('/');
                var port = int.TryParse(ipPort[2]?.Split('/')[0], out var p) ? p : 554;

                using (var client = new TcpClient())
                {
                    var task = client.ConnectAsync(ip, port);
                    var completed = await Task.WhenAny(task, Task.Delay(5000));
                    
                    return completed == task && client.Connected;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// RTSP stream işlemeye başla
        /// </summary>
        public async Task<bool> StartStreamProcessingAsync(string rtspUrl, string username, string password)
        {
            try
            {
                _rtspUrl = rtspUrl;
                _isProcessing = true;
                _cancellation = new CancellationTokenSource();

                LogMessage("RTSP stream işlemeye başlanıyor...");

                // RTSP bağlantısını başlat
                _ = Task.Run(async () => await ProcessStreamAsync(username, password), _cancellation.Token);

                LogMessage($"Stream: {rtspUrl}");
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                _isProcessing = false;
                return false;
            }
        }

        /// <summary>
        /// RTSP stream'ini işle
        /// </summary>
        private async Task ProcessStreamAsync(string username, string password)
        {
            try
            {
                while (_isProcessing && !_cancellation.Token.IsCancellationRequested)
                {
                    try
                    {
                        // RTSP stream'i HTTP GET ile al (kamera tarafından RTSP'den HTTP'ye dönüştürmesi gerekebilir)
                        // Alternatif: FFmpeg/LibVLC kütüphaneleri kullanılabilir

                        // Temel HTTP bağlantı denemesi
                        var request = new HttpRequestMessage(HttpMethod.Get, _rtspUrl);
                        
                        // Basic auth header
                        var authString = Convert.ToBase64String(
                            Encoding.ASCII.GetBytes($"{username}:{password}"));
                        request.Headers.Add("Authorization", $"Basic {authString}");

                        var response = await _httpClient.SendAsync(
                            request,
                            HttpCompletionOption.ResponseHeadersRead,
                            _cancellation.Token
                        );

                        if (response.IsSuccessStatusCode)
                        {
                            LogMessage("RTSP stream bağlantısı başarılı");
                            
                            // Stream'i frame'lere ayır (MJPEG ise bu işi yapar)
                            await ProcessMJPEGStreamAsync(response);
                        }
                        else
                        {
                            LogMessage($"RTSP hatası: {response.StatusCode}");
                            await Task.Delay(5000, _cancellation.Token);
                        }
                    }
                    catch (Exception ex)
                    {
                        if (!_cancellation.Token.IsCancellationRequested)
                        {
                            LogMessage($"Stream hatası: {ex.Message}");
                            await Task.Delay(5000, _cancellation.Token);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_cancellation.Token.IsCancellationRequested)
                {
                    OnError?.Invoke(this, ex);
                }
            }
        }

        /// <summary>
        /// MJPEG stream'i frame'lere ayır
        /// MJPEG: JPEG frame'ler boundary marker'ı ile ayrılır
        /// </summary>
        private async Task ProcessMJPEGStreamAsync(HttpResponseMessage response)
        {
            try
            {
                using (var stream = await response.Content.ReadAsStreamAsync())
                {
                    var buffer = new byte[65536]; // 64KB buffer
                    var frameBuffer = new List<byte>();
                    var readBytes = 0;

                    while (_isProcessing && (readBytes = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    {
                        frameBuffer.AddRange(buffer.Take(readBytes));

                        // JPEG start (0xFFD8) ve end (0xFFD9) marker'larını ara
                        var jpegStart = FindPattern(frameBuffer.ToArray(), new byte[] { 0xFF, 0xD8 });
                        var jpegEnd = FindPattern(frameBuffer.ToArray(), new byte[] { 0xFF, 0xD9 });

                        if (jpegStart >= 0 && jpegEnd > jpegStart)
                        {
                            // JPEG frame'i çıkar
                            var frameData = frameBuffer.Skip(jpegStart).Take(jpegEnd - jpegStart + 2).ToArray();
                            
                            // Frame'i işle (plaka tanıma algoritmasına gönder)
                            OnFrameReceived?.Invoke(this, frameData);

                            // Buffer'dan işlenmiş veriyi sil
                            frameBuffer.RemoveRange(0, jpegEnd + 2);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// Buffer'da byte pattern'ı ara
        /// </summary>
        private int FindPattern(byte[] buffer, byte[] pattern)
        {
            for (int i = 0; i <= buffer.Length - pattern.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < pattern.Length; j++)
                {
                    if (buffer[i + j] != pattern[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return i;
            }
            return -1;
        }

        /// <summary>
        /// Stream işlemeyi durdur
        /// </summary>
        public void StopProcessing()
        {
            _isProcessing = false;
            _cancellation?.Cancel();
            LogMessage("RTSP stream işlemesi durduruldu");
        }

        private void LogMessage(string message)
        {
            OnLog?.Invoke(this, $"[Stream] {message}");
        }

        public void Dispose()
        {
            StopProcessing();
            _cancellation?.Dispose();
            _httpClient?.Dispose();
        }
    }
}
