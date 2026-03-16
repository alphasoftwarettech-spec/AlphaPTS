using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.IO;

namespace AlphaPTS.UI.Services
{
    /// <summary>
    /// Basit MJPEG sunucusu - Kamera frame'lerini mobil uygulamaya yayınlar
    /// </summary>
    public class MjpegServer
    {
        private HttpListener _httpListener;
        private Thread _listenerThread;
        private Dictionary<int, Bitmap> _cameraFrames = new Dictionary<int, Bitmap>();
        private object _frameLock = new object();
        private int _port = 8080;
        private bool _isRunning = false;

        public MjpegServer(int port = 80)
        {
            _port = port;
        }

        /// <summary>
        /// Sunucuyu başlat
        /// </summary>
        public void Start()
        {
            if (_isRunning) return;

            try
            {
                _httpListener = new HttpListener();
                _httpListener.Prefixes.Add($"http://+:{_port}/");
                _httpListener.Start();
                _isRunning = true;

                _listenerThread = new Thread(HandleRequests)
                {
                    IsBackground = true,
                    Name = "MjpegServerThread"
                };
                _listenerThread.Start();

                Debug.WriteLine($"[MJPEG Server] Başlatıldı: http://localhost:{_port}/camera/{{id}}");
            }
            catch (HttpListenerException ex)
            {
                Debug.WriteLine($"[MJPEG Server] HttpListener Hatası: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                Debug.WriteLine($"[MJPEG Server] InvalidOperation Hatası: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MJPEG Server] Beklenmeyen Hata: {ex.Message}");
            }
        }

        /// <summary>
        /// Sunucuyu durdur
        /// </summary>
        public void Stop()
        {
            _isRunning = false;
            _httpListener?.Stop();
            _httpListener?.Close();
            _listenerThread?.Join(2000);
            Debug.WriteLine("[MJPEG Server] Durduruldu");
        }

        /// <summary>
        /// Kamera frame'ini güncelle
        /// </summary>
        public void UpdateCameraFrame(int cameraId, Bitmap frame)
        {
            lock (_frameLock)
            {
                if (_cameraFrames.ContainsKey(cameraId))
                {
                    _cameraFrames[cameraId]?.Dispose();
                }
                _cameraFrames[cameraId] = frame == null ? null : (Bitmap)frame.Clone();
            }
        }

        /// <summary>
        /// HTTP istek handler
        /// </summary>
        private void HandleRequests()
        {
            while (_isRunning)
            {
                try
                {
                    HttpListenerContext context = _httpListener.GetContext();
                    ThreadPool.QueueUserWorkItem(_ => ProcessRequest(context));
                }
                catch (HttpListenerException ex)
                {
                    if (_isRunning)
                        Debug.WriteLine($"[MJPEG Server] HttpListener Handler Hatası: {ex.Message}");
                }
                catch (ObjectDisposedException ex)
                {
                    if (_isRunning)
                        Debug.WriteLine($"[MJPEG Server] Disposed Handler Hatası: {ex.Message}");
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                        Debug.WriteLine($"[MJPEG Server] Beklenmeyen Handler Hatası: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// İstemi işle
        /// </summary>
        private void ProcessRequest(HttpListenerContext context)
        {
            try
            {
                var request = context.Request;
                var response = context.Response;

                // Route: /camera/{id}
                if (request.RawUrl.StartsWith("/camera/"))
                {
                    string cameraIdStr = request.RawUrl.Split('/').Last();
                    if (int.TryParse(cameraIdStr, out int cameraId))
                    {
                        SendMjpegStream(response, cameraId);
                        return;
                    }
                }

                // Health check: /health
                if (request.RawUrl == "/health")
                {
                    response.StatusCode = 200;
                    response.ContentType = "application/json";
                    string json = "{\"status\":\"ok\"}";
                    byte[] buffer = System.Text.Encoding.UTF8.GetBytes(json);
                    response.ContentLength64 = buffer.Length;
                    response.OutputStream.Write(buffer, 0, buffer.Length);
                    response.Close();
                    return;
                }

                // 404
                response.StatusCode = 404;
                response.Close();
            }
            catch (NullReferenceException ex)
            {
                Debug.WriteLine($"[MJPEG Server] NullReference İstek Hatası: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                Debug.WriteLine($"[MJPEG Server] InvalidOperation İstek Hatası: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MJPEG Server] Beklenmeyen İstek Hatası: {ex.Message}");
            }
        }

        /// <summary>
        /// MJPEG stream'i gönder
        /// </summary>
        private void SendMjpegStream(HttpListenerResponse response, int cameraId)
        {
            try
            {
                response.StatusCode = 200;
                response.ContentType = "multipart/x-mixed-replace; boundary=--boundary";
                response.KeepAlive = true;

                byte[] boundaryBytes = System.Text.Encoding.ASCII.GetBytes("--boundary\r\n");

                while (_isRunning)
                {
                    Bitmap frame = null;
                    lock (_frameLock)
                    {
                        if (_cameraFrames.ContainsKey(cameraId) && _cameraFrames[cameraId] != null)
                        {
                            frame = (Bitmap)_cameraFrames[cameraId].Clone();
                        }
                    }

                    if (frame != null)
                    {
                        // JPEG'e dönüştür
                        byte[] jpegData = BitmapToJpeg(frame);
                        frame.Dispose();

                        try
                        {
                            // Boundary
                            response.OutputStream.Write(boundaryBytes, 0, boundaryBytes.Length);

                            // Header
                            string header = $"Content-Type: image/jpeg\r\nContent-Length: {jpegData.Length}\r\n\r\n";
                            byte[] headerBytes = System.Text.Encoding.ASCII.GetBytes(header);
                            response.OutputStream.Write(headerBytes, 0, headerBytes.Length);

                            // JPEG data
                            response.OutputStream.Write(jpegData, 0, jpegData.Length);

                            // CRLF
                            byte[] crlfBytes = System.Text.Encoding.ASCII.GetBytes("\r\n");
                            response.OutputStream.Write(crlfBytes, 0, crlfBytes.Length);

                            response.OutputStream.Flush();
                        }
                        catch (IOException ex)
                        {
                            Debug.WriteLine($"[MJPEG Server] IOException Stream (Camera {cameraId}): {ex.Message}");
                            break;
                        }
                        catch (ObjectDisposedException ex)
                        {
                            Debug.WriteLine($"[MJPEG Server] ObjectDisposed Stream (Camera {cameraId}): {ex.Message}");
                            break;
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"[MJPEG Server] Beklenmeyen Stream Hatası (Camera {cameraId}): {ex.Message}");
                            break;
                        }
                    }
                    else
                    {
                        Thread.Sleep(100); // Frame yok, bekle
                    }
                }

                response.Close();
            }
            catch (InvalidOperationException ex)
            {
                Debug.WriteLine($"[MJPEG Server] InvalidOperation SendMjpeg Hatası: {ex.Message}");
                try { response.Close(); } catch (ObjectDisposedException) { }
            }
            catch (IOException ex)
            {
                Debug.WriteLine($"[MJPEG Server] IOException SendMjpeg Hatası: {ex.Message}");
                try { response.Close(); } catch (ObjectDisposedException) { }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MJPEG Server] Beklenmeyen SendMjpeg Hatası: {ex.Message}");
                try { response.Close(); } catch (ObjectDisposedException) { }
            }
        }

        /// <summary>
        /// Bitmap'i JPEG byte array'ine dönüştür
        /// </summary>
        private byte[] BitmapToJpeg(Bitmap bitmap)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                return ms.ToArray();
            }
        }
    }
}
