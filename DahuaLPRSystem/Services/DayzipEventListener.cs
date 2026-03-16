using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AlphaPTS.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AlphaPTS.Services
{
    /// <summary>
    /// RssCamera kameralarından gelen HTTP Push event'lerini dinleyen listener.
    /// Kamera Event Push yapılandırması bu listener'ın IP ve Port'unu göstermelidir.
    /// </summary>
    public class RssCameraEventListener : IDisposable
    {
        private HttpListener _httpListener;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _listenerTask;
        private readonly int _port;
        private readonly Dictionary<string, Action<PlateRecognitionEvent>> _cameraCallbacks;
        private bool _isRunning;

        public event EventHandler<PlateRecognitionEvent> OnPlateRecognized;
        public event EventHandler<string> OnEventReceived;
        public event EventHandler<Exception> OnError;

        public bool IsRunning => _isRunning;
        public int Port => _port;

        public RssCameraEventListener(int port = 8888)
        {
            _port = port;
            _cameraCallbacks = new Dictionary<string, Action<PlateRecognitionEvent>>();
        }

        public bool Start()
        {
            try
            {
                if (_isRunning) return true;

                _httpListener = new HttpListener();
                
                // Önce localhost dene (admin yetkisi gerekmez)
                // Kamera push için "http://+:port/" gerekir ama bu admin yetkisi ister
                try
                {
                    _httpListener.Prefixes.Add($"http://+:{_port}/");
                    _httpListener.Start();
                }
                catch (HttpListenerException)
                {
                    // Admin yetkisi yoksa localhost ile dene
                    _httpListener = new HttpListener();
                    _httpListener.Prefixes.Add($"http://localhost:{_port}/");
                    _httpListener.Prefixes.Add($"http://127.0.0.1:{_port}/");
                    _httpListener.Start();
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Fallback to localhost (no admin rights)");
                }
                
                _cancellationTokenSource = new CancellationTokenSource();
                _isRunning = true;

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Started on port {_port}");

                _listenerTask = Task.Run(async () => await ListenForRequestsAsync(_cancellationTokenSource.Token));

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public void Stop()
        {
            try
            {
                _isRunning = false;
                _cancellationTokenSource?.Cancel();
                
                if (_httpListener != null && _httpListener.IsListening)
                {
                    _httpListener.Stop();
                    _httpListener.Close();
                }

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Stopped");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER STOP ERROR] {ex.Message}");
            }
        }

        public void RegisterCamera(string cameraIp, Action<PlateRecognitionEvent> callback)
        {
            _cameraCallbacks[cameraIp] = callback;
            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Registered camera: {cameraIp}");
        }

        public void UnregisterCamera(string cameraIp)
        {
            _cameraCallbacks.Remove(cameraIp);
            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Unregistered camera: {cameraIp}");
        }

        private async Task ListenForRequestsAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _httpListener.IsListening)
            {
                try
                {
                    var contextTask = _httpListener.GetContextAsync();
                    
                    using (cancellationToken.Register(() => _httpListener.Stop()))
                    {
                        var context = await contextTask;
                        _ = ProcessRequestAsync(context);
                    }
                }
                catch (HttpListenerException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER ERROR] {ex.Message}");
                }
            }
        }

        private async Task ProcessRequestAsync(HttpListenerContext context)
        {
            try
            {
                var request = context.Request;
                var response = context.Response;

                // İstek gövdesini oku
                string requestBody = "";
                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
                {
                    requestBody = await reader.ReadToEndAsync();
                }

                string remoteIp = request.RemoteEndPoint?.Address?.ToString() ?? "unknown";
                
                System.Diagnostics.Debug.WriteLine($"[DAYZIP EVENT] From: {remoteIp}, Path: {request.Url.AbsolutePath}");
                System.Diagnostics.Debug.WriteLine($"[DAYZIP EVENT BODY] {requestBody}");

                OnEventReceived?.Invoke(this, $"From: {remoteIp}, Body: {requestBody}");

                // Event'i işle
                if (!string.IsNullOrWhiteSpace(requestBody))
                {
                    var plateEvent = ParseEventData(requestBody, remoteIp);
                    
                    if (plateEvent != null)
                    {
                        // Global event
                        OnPlateRecognized?.Invoke(this, plateEvent);

                        // Kamera-specific callback
                        if (_cameraCallbacks.TryGetValue(remoteIp, out var callback))
                        {
                            callback?.Invoke(plateEvent);
                        }
                    }
                }

                // OK yanıtı gönder
                response.StatusCode = 200;
                response.ContentType = "application/json";
                byte[] buffer = Encoding.UTF8.GetBytes("{\"status\":\"ok\"}");
                response.ContentLength64 = buffer.Length;
                await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                response.Close();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAYZIP PROCESS ERROR] {ex.Message}");
                
                try
                {
                    context.Response.StatusCode = 500;
                    context.Response.Close();
                }
                catch (Exception)
                {
                    // Response already closed or client disconnected
                }
            }
        }

        private PlateRecognitionEvent ParseEventData(string jsonData, string sourceIp)
        {
            try
            {
                var json = JObject.Parse(jsonData);

                // Plaka numarasını farklı formatlardan çıkar
                string plateNumber = ExtractPlateNumber(json);
                
                if (string.IsNullOrWhiteSpace(plateNumber))
                {
                    System.Diagnostics.Debug.WriteLine($"[DAYZIP PARSE] No plate number found in: {jsonData}");
                    return null;
                }

                // Resim verisini çıkar
                byte[] imageBuffer = null;
                string imagePath = null;
                
                string imageData = ExtractImageData(json);
                if (!string.IsNullOrEmpty(imageData))
                {
                    try
                    {
                        imageBuffer = Convert.FromBase64String(imageData);
                        imagePath = SaveEventImage(imageBuffer, plateNumber, sourceIp);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[DAYZIP IMAGE ERROR] {ex.Message}");
                    }
                }

                // Zaman damgası
                DateTime eventTime = DateTime.Now;
                var timeToken = json["time"] ?? json["timestamp"] ?? json["eventTime"] ?? json["UTC"];
                if (timeToken != null)
                {
                    if (DateTime.TryParse(timeToken.ToString(), out var parsedTime))
                    {
                        eventTime = parsedTime;
                    }
                }

                return new PlateRecognitionEvent
                {
                    PlateNumber = plateNumber.Trim().ToUpper(),
                    PlateColor = json["plateColor"]?.ToString() ?? json["plate_color"]?.ToString() ?? "",
                    PlateType = json["plateType"]?.ToString() ?? json["plate_type"]?.ToString() ?? "",
                    VehicleColor = json["vehicleColor"]?.ToString() ?? json["vehicle_color"]?.ToString() ?? "",
                    VehicleType = json["vehicleType"]?.ToString() ?? json["vehicle_type"]?.ToString() ?? "",
                    LaneNumber = json["lane"]?.ToObject<int>() ?? json["laneNumber"]?.ToObject<int>() ?? 0,
                    EventTime = eventTime,
                    CameraChannel = json["channel"]?.ToObject<int>() ?? 0,
                    EventTypeDesc = $"Dayzip Push Event ({sourceIp})",
                    PlateImage = imageBuffer,
                    PlateImagePath = imagePath,
                    VehicleImagePath = imagePath,
                    Speed = json["speed"]?.ToObject<decimal>() ?? 0
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAYZIP PARSE ERROR] {ex.Message}");
                return null;
            }
        }

        private string ExtractPlateNumber(JObject json)
        {
            // Dayzip API formatı: PicData.PlateInfo.Id
            var picData = json["PicData"];
            if (picData != null)
            {
                var plateInfo = picData["PlateInfo"];
                if (plateInfo != null)
                {
                    var plateId = plateInfo["Id"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(plateId))
                    {
                        System.Diagnostics.Debug.WriteLine($"[DAYZIP] Found plate in PicData.PlateInfo.Id: {plateId}");
                        return plateId;
                    }
                }
            }
            
            // Farklı API formatlarını destekle
            string[] plateFields = {
                "plate", "PlateNumber", "plateNumber", "license_plate", "licensePlate",
                "plate_number", "plateNo", "plate_no", "LicensePlate", "carPlate",
                "car_plate", "vehiclePlate", "vehicle_plate", "Id"
            };

            foreach (var field in plateFields)
            {
                var value = json[field]?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }

            // Nested object kontrol
            var dataNode = json["data"] ?? json["event"] ?? json["result"];
            if (dataNode != null)
            {
                foreach (var field in plateFields)
                {
                    var value = dataNode[field]?.ToString();
                    if (!string.IsNullOrWhiteSpace(value))
                        return value;
                }
            }

            // TrafficCar yapısı (Dahua-like)
            var trafficCar = json["stTrafficCar"] ?? json["trafficCar"] ?? json["TrafficCar"];
            if (trafficCar != null)
            {
                var value = trafficCar["szPlateNumber"]?.ToString() ?? trafficCar["plateNumber"]?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }

            return null;
        }

        private string ExtractImageData(JObject json)
        {
            // Dayzip API formatı: PicData.PlateInfo.PlateImg veya BgImg
            var picData = json["PicData"];
            if (picData != null)
            {
                var plateInfo = picData["PlateInfo"];
                if (plateInfo != null)
                {
                    // Önce plaka resmi, yoksa arka plan resmi
                    var plateImg = plateInfo["PlateImg"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(plateImg))
                    {
                        System.Diagnostics.Debug.WriteLine($"[DAYZIP] Found plate image in PicData.PlateInfo.PlateImg");
                        return plateImg;
                    }
                    
                    var bgImg = plateInfo["BgImg"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(bgImg))
                    {
                        System.Diagnostics.Debug.WriteLine($"[DAYZIP] Found background image in PicData.PlateInfo.BgImg");
                        return bgImg;
                    }
                }
            }
            
            string[] imageFields = {
                "image", "plateImage", "plate_image", "picture", "snap",
                "snapshot", "imageData", "image_data", "base64Image", "imgData",
                "PlateImg", "BgImg"
            };

            foreach (var field in imageFields)
            {
                var value = json[field]?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }

            // Nested kontrolü
            var dataNode = json["data"] ?? json["event"] ?? json["result"];
            if (dataNode != null)
            {
                foreach (var field in imageFields)
                {
                    var value = dataNode[field]?.ToString();
                    if (!string.IsNullOrWhiteSpace(value))
                        return value;
                }
            }

            return null;
        }

        private string SaveEventImage(byte[] imageBuffer, string plateNumber, string sourceIp)
        {
            if (imageBuffer == null || imageBuffer.Length == 0)
                return null;

            try
            {
                DateTime now = DateTime.Now;
                string timestamp = now.ToString("yyyyMMdd_HHmmss_fff");
                string cameraName = $"Dayzip_{sourceIp.Replace(".", "_")}";
                string fileName = $"{timestamp}_{plateNumber}.jpg";

                string imagesDir = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Resimler",
                    now.Year.ToString(),
                    now.Month.ToString("D2"),
                    cameraName
                );

                if (!Directory.Exists(imagesDir))
                    Directory.CreateDirectory(imagesDir);

                string filePath = Path.Combine(imagesDir, fileName);
                File.WriteAllBytes(filePath, imageBuffer);

                System.Diagnostics.Debug.WriteLine($"[DAYZIP IMAGE SAVED] {filePath}");
                return filePath;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAYZIP SAVE IMAGE ERROR] {ex.Message}");
                return null;
            }
        }

        public void Dispose()
        {
            Stop();
            _cancellationTokenSource?.Dispose();
        }
    }
}
