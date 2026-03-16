using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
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
        private Task _cleanupTask;
        private readonly int _port;
        private readonly Dictionary<string, Action<PlateRecognitionEvent>> _cameraCallbacks;
        private bool _isRunning;
        private readonly SnapIdCache _snapIdCache;
        
        // ✅ MEMORY LEAK FIX: Image cache size sınırı
        // RssCamera resim-plaka eşleştirmesi: Son gelen resim cache'i (IP-based)
        private readonly Dictionary<string, (byte[] buffer, string cameraName, DateTime time)> _lastImageByIp = new Dictionary<string, (byte[], string, DateTime)>();
        private readonly object _imageCacheLock = new object();
        private const int MAX_IMAGE_CACHE_SIZE = 10; // Max 10 IP başına resim tut
        private const int IMAGE_CACHE_TIMEOUT_SECONDS = 60; // 60 saniye sonra sil

        public event EventHandler<PlateRecognitionEvent> OnPlateRecognized;
        public event EventHandler<string> OnEventReceived;
        public event EventHandler<Exception> OnError;

        public bool IsRunning => _isRunning;
        public int Port => _port;

        private Dictionary<string, Camera> _rssCamerasByIp = new Dictionary<string, Camera>();

        public RssCameraEventListener(int port = 8888)
        {
            _port = port;
            _cameraCallbacks = new Dictionary<string, Action<PlateRecognitionEvent>>();
            _snapIdCache = new SnapIdCache(30); // 10s -> 30s (RSSCAMERA event delay tolerance arttır)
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
                
                // Cache cleanup task (her 5 saniyede çalışır)
                _cleanupTask = Task.Run(async () => await CleanupCacheAsync(_cancellationTokenSource.Token));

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
                
                // Cache'i temizle
                _snapIdCache?.Clear();

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Stopped");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER STOP ERROR] {ex.Message}");
            }
        }

        public void RegisterCamera(string cameraIp, Action<PlateRecognitionEvent> callback, Camera camera = null)
        {
            _cameraCallbacks[cameraIp] = callback;
            if (camera != null)
            {
                _rssCamerasByIp[cameraIp] = camera;
            }
            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Registered camera: {cameraIp}");
        }

        public void UnregisterCamera(string cameraIp)
        {
            _cameraCallbacks.Remove(cameraIp);
            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Unregistered camera: {cameraIp}");
        }

        private async Task CleanupCacheAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _isRunning)
            {
                try
                {
                    await Task.Delay(5000, cancellationToken); // Her 5 saniyede
                    _snapIdCache.CleanupExpired();
                    
                    // ✅ Memory leak fix: Image cache temizle
                    CleanupImageCache();
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[SNAPID CACHE CLEANUP ERROR] {ex.Message}");
                }
            }
        }

        /// <summary>
        /// ✅ MEMORY LEAK FIX: Image cache boyutunu sınırla ve eski entry'leri sil
        /// </summary>
        private void CleanupImageCache()
        {
            lock (_imageCacheLock)
            {
                var now = DateTime.Now;
                var expiredKeys = new List<string>();

                // Timeout'u geçen entry'leri bul
                foreach (var kvp in _lastImageByIp)
                {
                    if ((now - kvp.Value.time).TotalSeconds > IMAGE_CACHE_TIMEOUT_SECONDS)
                    {
                        expiredKeys.Add(kvp.Key);
                    }
                }

                // Expired entry'leri sil
                foreach (var key in expiredKeys)
                {
                    _lastImageByIp.Remove(key);
                    System.Diagnostics.Debug.WriteLine($"[IMAGE CACHE] Removed expired entry for IP: {key}");
                }

                // Cache boyutu limiti aşarsa en eski entry'leri sil
                if (_lastImageByIp.Count > MAX_IMAGE_CACHE_SIZE)
                {
                    var oldestEntries = _lastImageByIp
                        .OrderBy(kvp => kvp.Value.time)
                        .Take(_lastImageByIp.Count - MAX_IMAGE_CACHE_SIZE)
                        .Select(kvp => kvp.Key)
                        .ToList();

                    foreach (var key in oldestEntries)
                    {
                        _lastImageByIp.Remove(key);
                        System.Diagnostics.Debug.WriteLine($"[IMAGE CACHE] Removed oldest entry for IP: {key} (cache size exceeded)");
                    }
                }
            }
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
                        // ProcessRequestAsync'i bekleme ama exception'ları log et
                        _ = ProcessRequestAsync(context).ContinueWith(task =>
                        {
                            if (task.IsFaulted)
                            {
                                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER ERROR] ProcessRequestAsync failed: {task.Exception?.InnerException?.Message}");
                                OnError?.Invoke(this, task.Exception?.InnerException);
                            }
                        });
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

                // ✅ MEMORY LEAK FIX: Request body size sınırı (max 10MB)
                const int MAX_REQUEST_SIZE = 10 * 1024 * 1024; // 10MB
                if (request.ContentLength64 > MAX_REQUEST_SIZE)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Request too large: {request.ContentLength64} bytes");
                    response.StatusCode = 413; // Payload Too Large
                    response.Close();
                    return;
                }

                // İstek gövdesini oku
                string requestBody = "";
                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
                {
                    requestBody = await reader.ReadToEndAsync();
                }

                string remoteIp = request.RemoteEndPoint?.Address?.ToString() ?? "unknown";
                string logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [RSSCAMERA LISTENER] HTTP Push from: {remoteIp}";
                File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rsscamera_listener.log"), logMsg);

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] HTTP Push received from: {remoteIp}");
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA EVENT] From: {remoteIp}, Path: {request.Url.AbsolutePath}");
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA EVENT BODY] {requestBody.Substring(0, Math.Min(200, requestBody.Length))}...");

                // KeepLive (heartbeat) mesajlarını ignore et
                if (request.Url.AbsolutePath.Contains("KeepLive"))
                {
                    response.StatusCode = 200;
                    response.ContentType = "application/json";
                    byte[] keepAliveBuffer = Encoding.UTF8.GetBytes("{\"status\":\"ok\"}");
                    response.ContentLength64 = keepAliveBuffer.Length;
                    await response.OutputStream.WriteAsync(keepAliveBuffer, 0, keepAliveBuffer.Length);
                    response.Close();
                    return;
                }

                OnEventReceived?.Invoke(this, $"From: {remoteIp}, Body: {requestBody}");

                // Event'i işle
                if (!string.IsNullOrWhiteSpace(requestBody))
                {
                    var plateEvent = ParseEventData(requestBody, remoteIp);

                    if (plateEvent == null)
                    {
                        // Parse başarısız - raw JSON'ı logla (ilk 500 char)
                        string rawBodyPreview = requestBody.Length > 500 ? requestBody.Substring(0, 500) + "..." : requestBody;
                        logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [RSSCAMERA LISTENER] Failed to parse - Raw JSON: {rawBodyPreview}\n";
                        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rsscamera_listener.log"), logMsg);
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Failed parse - Raw: {rawBodyPreview}");
                    }

                    if (plateEvent != null)
                    {
                        var eventType = string.IsNullOrWhiteSpace(plateEvent.PlateNumber) ? "image" : plateEvent.PlateNumber;
                        var snapIdStr = plateEvent.SnapId ?? "N/A";
                        logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [RSSCAMERA LISTENER] Event parsed: Type={eventType}, SnapId={snapIdStr}\n";
                        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rsscamera_listener.log"), logMsg);

                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Event parsed: Plate={plateEvent.PlateNumber}, SnapId={plateEvent.SnapId}, HasImage={plateEvent.PlateImage != null}, ImagePath={plateEvent.PlateImagePath ?? "null"}");

                        if (!string.IsNullOrWhiteSpace(plateEvent.PlateNumber))
                        {
                            OnPlateRecognized?.Invoke(this, plateEvent);
                            InvokeCameraCallback(remoteIp, plateEvent);
                        }
                        else
                        {
                            logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [RSSCAMERA LISTENER] Image-only event acknowledged (no plate)";
                            File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rsscamera_listener.log"), logMsg);
                        }
                    }
                    else
                    {
                        logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [RSSCAMERA LISTENER] Failed to parse event";
                        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rsscamera_listener.log"), logMsg);

                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Failed to parse event");
                    }
                }
                else
                {
                    logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [RSSCAMERA LISTENER] Empty request body";
                    File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rsscamera_listener.log"), logMsg);

                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] Request body is empty");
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
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA PROCESS ERROR] {ex.Message}");
                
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
                
                // 🔍 DEBUG: Full JSON'u output'a yaz
                System.Diagnostics.Debug.WriteLine($"\n[RSSCAMERA RAW EVENT]\n{json.ToString(Formatting.Indented)}\n");
                
                string snapId = ExtractSnapId(json);
                string plateNumber = ExtractPlateNumber(json);
                string imageData = ExtractImageData(json);

                bool hasPlate = !string.IsNullOrWhiteSpace(plateNumber);
                bool hasImage = !string.IsNullOrEmpty(imageData);

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA PARSE] HasPlate={hasPlate}, HasImage={hasImage}, SnapId={snapId}");

                if (hasImage && !hasPlate)
                {
                    CacheImageOnlyEvent(snapId, imageData, sourceIp);
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA PARSE] Image only event, caching and returning");
                    return CreateImageOnlyEvent(snapId, sourceIp);
                }

                // ✅ FİX: Plaka yoksa da event'i gönder (SnapId ile fallback)
                if (!hasPlate)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA PARSE] Plate missing, using SnapId as fallback: {snapId}");
                    plateNumber = snapId;  // SnapId'yi plaka olarak kullan
                    
                    if (string.IsNullOrWhiteSpace(plateNumber))
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA PARSE] No plate and no snapId, dropping event");
                        return null;
                    }
                }

                return CreatePlateRecognitionEvent(json, sourceIp, snapId, plateNumber, imageData);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA PARSE ERROR] {ex.Message}");
                return null;
            }
        }

        private void CacheImageOnlyEvent(string snapId, string imageData, string sourceIp)
        {
            if (string.IsNullOrWhiteSpace(snapId) || string.IsNullOrWhiteSpace(imageData))
                return;

            var cameraName = ResolveCameraName(sourceIp);
            var cacheDesc = $"RssCamera Push Event ({sourceIp})";
            _snapIdCache.CacheImage(snapId, imageData, cameraName, cacheDesc);
            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA CACHE] Image-only event cached: SnapId={snapId}");
            
            // IP-based cache'e de resim ekle (plaka event'i ile eşleştirmek için)
            try
            {
                byte[] imageBuffer = Convert.FromBase64String(imageData);
                lock (_imageCacheLock)
                {
                    _lastImageByIp[sourceIp] = (imageBuffer, cameraName, DateTime.Now);
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE CACHE] Cached image for IP {sourceIp}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE CACHE ERROR] {ex.Message}");
            }
        }

        private PlateRecognitionEvent CreatePlateRecognitionEvent(JObject json, string sourceIp, string snapId, string plateNumber, string imageData)
        {
            var cameraName = ResolveCameraName(sourceIp);
            var cacheDesc = $"RssCamera Push Event ({sourceIp})";
            string normalizedPlate = plateNumber?.Trim().ToUpper() ?? "";
            string base64Image = imageData;

            if (!string.IsNullOrWhiteSpace(snapId))
            {
                var cacheEntry = _snapIdCache.CachePlate(snapId, normalizedPlate, cameraName, cacheDesc);
                if (string.IsNullOrWhiteSpace(base64Image) && cacheEntry != null && !string.IsNullOrWhiteSpace(cacheEntry.ImageData))
                {
                    base64Image = cacheEntry.ImageData;
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA CACHE] Retrieved cached image for SnapId={snapId}");
                }

                _snapIdCache.TryRemoveEntry(snapId, out _);
            }

            // Eğer hala resim yoksa, IP cache'den son resmi al (farklı event format desteği)
            byte[] imageBuffer = null;
            if (string.IsNullOrWhiteSpace(base64Image))
            {
                lock (_imageCacheLock)
                {
                    if (_lastImageByIp.TryGetValue(sourceIp, out var cachedImage))
                    {
                        // Son 5 saniye içinde cache'lenen resim
                        if ((DateTime.Now - cachedImage.time).TotalSeconds < 5)
                        {
                            imageBuffer = cachedImage.buffer;
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Retrieved image from IP cache for plate={normalizedPlate}");
                        }
                        else
                        {
                            // Cache'li resim eski
                            _lastImageByIp.Remove(sourceIp);
                        }
                    }
                }
            }
            else
            {
                // base64Image varsa decode et
                try
                {
                    imageBuffer = Convert.FromBase64String(base64Image);
                    
                    // ✅ Decode sonrası JPEG validation
                    if (imageBuffer != null && imageBuffer.Length >= 2)
                    {
                        if (imageBuffer[0] != 0xFF || imageBuffer[1] != 0xD8)
                        {
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE DECODE] Warning: Decoded image has invalid JPEG header - bytes[0]={imageBuffer[0]:X2} bytes[1]={imageBuffer[1]:X2}");
                            imageBuffer = null; // Invalid JPEG
                        }
                        else if (imageBuffer.Length < 500)
                        {
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE DECODE] Warning: Decoded JPEG too small ({imageBuffer.Length} bytes) - likely corrupted");
                            imageBuffer = null;
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Decoded valid JPEG from event data for plate={normalizedPlate}, size={imageBuffer.Length}");
                        }
                    }
                }
                catch (FormatException fex)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE DECODE ERROR] Base64 format invalid: {fex.Message}. ImageData length={base64Image?.Length ?? 0}");
                    imageBuffer = null;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE DECODE ERROR] {ex.Message}");
                    imageBuffer = null;
                }
            }

            string imagePath = null;
            byte[] fallbackBuffer = null;
            
            if (imageBuffer != null && imageBuffer.Length > 0)
            {
                try
                {
                    imagePath = SaveEventImage(imageBuffer, normalizedPlate, cameraName);
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA SAVE IMAGE] Plate={normalizedPlate}, ImagePath={imagePath}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE ERROR] {ex.Message}");
                }
            }
            else
            {
                // Eğer hiç resim yoksa, en son cache'lenmiş resim var mı kontrol et (fallback)
                lock (_imageCacheLock)
                {
                    if (_lastImageByIp.TryGetValue(sourceIp, out var lastImage))
                    {
                        fallbackBuffer = lastImage.buffer;
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Found cached image for IP {sourceIp}, will use as fallback if needed");
                    }
                }
                
                if (fallbackBuffer != null && fallbackBuffer.Length > 0)
                {
                    try
                    {
                        imagePath = SaveEventImage(fallbackBuffer, normalizedPlate, cameraName);
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA FALLBACK IMAGE] Using cached image for plate={normalizedPlate}, Path={imagePath}");
                        
                        // PlateImage buffer'ına da koy
                        if (imageBuffer == null)
                            imageBuffer = fallbackBuffer;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA FALLBACK ERROR] {ex.Message}");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA NO IMAGE] No image or cache available for plate={normalizedPlate}");
                }
            }

            DateTime eventTime = DateTime.Now;
            var timeToken = json["time"] ?? json["timestamp"] ?? json["eventTime"] ?? json["UTC"];
            if (timeToken != null && DateTime.TryParse(timeToken.ToString(), out var parsedTime))
            {
                eventTime = parsedTime;
            }

            // ✅ FİX: Kamera bilgisini _rssCamerasByIp'den al
            int cameraChannel = 0;
            string cameraType = "Entry";  // Default
            var channelToken = json["channel"]?.ToObject<int>();
            if (channelToken.HasValue && channelToken > 0)
            {
                cameraChannel = channelToken.Value;
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA CHANNEL] Got from JSON: {cameraChannel}");
            }
            
            // IP'ye göre kamera bul ve bilgilerini al
            if (_rssCamerasByIp.TryGetValue(sourceIp, out var camera))
            {
                if (cameraChannel <= 0)
                {
                    cameraChannel = camera.Channel > 0 ? camera.Channel : camera.Id;
                }
                cameraType = camera.CameraType ?? "Entry";  // ✅ CameraType'ı al
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA CAMERA INFO] IP={sourceIp}, Channel={cameraChannel}, Type={cameraType}, Name={camera.Name}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA WARNING] Camera not found for IP={sourceIp}, using default Channel={cameraChannel}, Type={cameraType}");
            }

            return new PlateRecognitionEvent
            {
                PlateNumber = normalizedPlate,
                PlateColor = json["plateColor"]?.ToString() ?? json["plate_color"]?.ToString() ?? "",
                PlateType = json["plateType"]?.ToString() ?? json["plate_type"]?.ToString() ?? "",
                VehicleColor = json["vehicleColor"]?.ToString() ?? json["vehicle_color"]?.ToString() ?? "",
                VehicleType = json["vehicleType"]?.ToString() ?? json["vehicle_type"]?.ToString() ?? "",
                LaneNumber = json["lane"]?.ToObject<int>() ?? json["laneNumber"]?.ToObject<int>() ?? 0,
                EventTime = eventTime,
                CameraChannel = cameraChannel,
                EventType = cameraType,  // ✅ EventType'ı set et
                EventTypeDesc = cacheDesc,
                PlateImage = imageBuffer,
                PlateImagePath = imagePath,
                VehicleImagePath = imagePath,
                Speed = json["speed"]?.ToObject<decimal>() ?? 0,
                SnapId = snapId
            };
        }

        private string ResolveCameraName(string sourceIp)
        {
            if (!string.IsNullOrEmpty(sourceIp) && _rssCamerasByIp.TryGetValue(sourceIp, out var camera))
            {
                // Channel'a göre adlandır (Cam1, Cam2, Cam3 şeklinde)
                int cameraNumber = camera.Channel > 0 ? camera.Channel : camera.Id;
                return $"Cam{cameraNumber}";
            }

            return "RssCamera";
        }

        private PlateRecognitionEvent CreateImageOnlyEvent(string snapId, string sourceIp)
        {
            // Kamera IP'sinden channel'ı al
            var cameraChannel = 0;
            if (_rssCamerasByIp.TryGetValue(sourceIp, out var camera))
            {
                cameraChannel = camera.Channel > 0 ? camera.Channel : camera.Id;
            }
            
            return new PlateRecognitionEvent
            {
                PlateNumber = string.Empty,
                SnapId = snapId,
                EventTime = DateTime.Now,
                CameraChannel = cameraChannel,
                EventTypeDesc = $"RssCamera Image Cache ({sourceIp})"
            };
        }

        private void InvokeCameraCallback(string remoteIp, PlateRecognitionEvent plateEvent)
        {
            if (_cameraCallbacks.TryGetValue(remoteIp, out var callback))
            {
                var logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [RSSCAMERA LISTENER] ✅ Callback invoked for IP: {remoteIp}\n";
                File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rsscamera_listener.log"), logMsg);

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] ✅ Camera callback found for IP: {remoteIp}");
                callback?.Invoke(plateEvent);
            }
            else
            {
                var logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [RSSCAMERA LISTENER] ⚠️ No callback for IP: {remoteIp}\n";
                File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rsscamera_listener.log"), logMsg);

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LISTENER] ⚠️ No callback registered for IP: {remoteIp}");
            }
        }

        private string ExtractSnapId(JObject json)
        {
            try
            {
                // Format 1: RssCamera - data.ai_snap_picture.PlateInfo[0].SnapId
                var dataNode = json["data"];
                if (dataNode != null)
                {
                    var aiSnapPicture = dataNode["ai_snap_picture"];
                    if (aiSnapPicture != null)
                    {
                        var plateInfoArray = aiSnapPicture["PlateInfo"];
                        if (plateInfoArray != null && plateInfoArray.Type == JTokenType.Array && plateInfoArray.HasValues)
                        {
                            var firstPlateInfo = plateInfoArray[0];
                            var snapId = firstPlateInfo?["SnapId"]?.ToString();
                            if (!string.IsNullOrWhiteSpace(snapId))
                            {
                                return snapId;
                            }
                        }
                    }
                    
                    // Format 2: RssCamera - data.alarm_snap_data[0].img_id
                    var alarmSnapData = dataNode["alarm_snap_data"];
                    if (alarmSnapData != null && alarmSnapData.Type == JTokenType.Array && alarmSnapData.HasValues)
                    {
                        var firstSnap = alarmSnapData[0];
                        var imgId = firstSnap?["img_id"]?.ToString() ?? firstSnap?["SnapId"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(imgId))
                        {
                            return imgId;
                        }
                    }
                }
                
                // Format 3: Genel SnapId alanları
                var snapIdFields = new[] { "SnapId", "snap_id", "snapId", "img_id", "imageId", "image_id" };
                foreach (var field in snapIdFields)
                {
                    var value = json[field]?.ToString();
                    if (!string.IsNullOrWhiteSpace(value))
                        return value;
                }
                
                return null;
            }
            catch
            {
                return null;
            }
        }

        private string ExtractPlateNumber(JObject json)
        {
            // Format 1: RssCamera yeni formatı - data.ai_snap_picture.PlateInfo[0].xxx
            var dataNode = json["data"];
            if (dataNode != null)
            {
                var aiSnapPicture = dataNode["ai_snap_picture"];
                if (aiSnapPicture != null)
                {
                    var plateInfoArray = aiSnapPicture["PlateInfo"];
                    if (plateInfoArray != null && plateInfoArray.Type == JTokenType.Array && plateInfoArray.HasValues)
                    {
                        var firstPlateInfo = plateInfoArray[0];
                        if (firstPlateInfo != null)
                        {
                            // Plaka numarası alanlarını ara
                            var plateFieldList = new[] { "PlateNumber", "plateNumber", "plate", "PlateTxt", "PlateStr" };
                            foreach (var field in plateFieldList)
                            {
                                var value = firstPlateInfo[field]?.ToString();
                                if (!string.IsNullOrWhiteSpace(value))
                                {
                                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Found plate in data.ai_snap_picture.PlateInfo[0].{field}: {value}");
                                    return value;
                                }
                            }
                            
                            // Fallback: SnapId (eğer gerçek plaka numarası yoksa)
                            var snapId = firstPlateInfo["SnapId"]?.ToString();
                            if (!string.IsNullOrWhiteSpace(snapId))
                            {
                                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Fallback - using SnapId as plate: {snapId}");
                                return snapId;
                            }
                        }
                    }
                }
            }

            // Format 2: RssCamera eski formatı - PicData.PlateInfo.Id
            var picData = json["PicData"];
            if (picData != null)
            {
                var plateInfo = picData["PlateInfo"];
                if (plateInfo != null)
                {
                    var plateId = plateInfo["Id"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(plateId))
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Found plate in PicData.PlateInfo.Id: {plateId}");
                        return plateId;
                    }
                }
            }
            
            // Format 3: Genel formatlar
            string[] plateFields = {
                "plate", "PlateNumber", "plateNumber", "license_plate", "licensePlate",
                "plate_number", "plateNo", "plate_no", "LicensePlate", "carPlate",
                "car_plate", "vehiclePlate", "vehicle_plate", "Id", "SnapId"
            };

            foreach (var field in plateFields)
            {
                var value = json[field]?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }

            // Format 4: Nested object kontrol
            dataNode = json["data"] ?? json["event"] ?? json["result"];
            if (dataNode != null)
            {
                foreach (var field in plateFields)
                {
                    var value = dataNode[field]?.ToString();
                    if (!string.IsNullOrWhiteSpace(value))
                        return value;
                }
            }

            // Format 5: TrafficCar yapısı (Dahua-like)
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
            // Format 1a: RssCamera yeni formatı - data.ai_snap_picture.PlateInfo[0].PlateImg/BgImg
            var dataNode = json["data"];
            if (dataNode != null)
            {
                var aiSnapPicture = dataNode["ai_snap_picture"];
                if (aiSnapPicture != null)
                {
                    var plateInfoArray = aiSnapPicture["PlateInfo"];
                    if (plateInfoArray != null && plateInfoArray.Type == JTokenType.Array && plateInfoArray.HasValues)
                    {
                        var firstPlateInfo = plateInfoArray[0];
                        if (firstPlateInfo != null)
                        {
                            // Plaka resmi
                            var plateImg = firstPlateInfo["PlateImg"]?.ToString();
                            if (!string.IsNullOrWhiteSpace(plateImg))
                            {
                                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Found image in data.ai_snap_picture.PlateInfo[0].PlateImg");
                                return plateImg;
                            }
                            
                            // Arka plan resmi
                            var bgImg = firstPlateInfo["BgImg"]?.ToString();
                            if (!string.IsNullOrWhiteSpace(bgImg))
                            {
                                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Found image in data.ai_snap_picture.PlateInfo[0].BgImg");
                                return bgImg;
                            }
                        }
                    }
                }
            }

            // Format 1b: RssCamera yeni formatı - data.alarm_snap_data[0].img_data
            if (dataNode != null)
            {
                var alarmSnapData = dataNode["alarm_snap_data"];
                if (alarmSnapData != null && alarmSnapData.Type == JTokenType.Array && alarmSnapData.HasValues)
                {
                    var firstSnap = alarmSnapData[0];
                    if (firstSnap != null)
                    {
                        var imgData = firstSnap["img_data"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(imgData))
                        {
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Found image in data.alarm_snap_data[0].img_data");
                            return imgData;
                        }
                    }
                }
            }

            // Format 2: RssCamera eski formatı - PicData.PlateInfo.PlateImg/BgImg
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
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Found plate image in PicData.PlateInfo.PlateImg");
                        return plateImg;
                    }
                    
                    var bgImg = plateInfo["BgImg"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(bgImg))
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Found background image in PicData.PlateInfo.BgImg");
                        return bgImg;
                    }
                }
            }
            
            // Format 3: Genel formatlar (Dayzip de burada gözükmeli)
            string[] imageFields = {
                "image", "plateImage", "plate_image", "picture", "snap", "pic",
                "snapshot", "imageData", "image_data", "base64Image", "imgData",
                "img_data", "PlateImg", "BgImg", "Photo", "photo", "img", "Image"
            };

            foreach (var field in imageFields)
            {
                var value = json[field]?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }

            // Format 4: Nested kontrolü
            dataNode = json["data"] ?? json["event"] ?? json["result"];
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

        private string SaveEventImage(byte[] imageBuffer, string plateNumber, string cameraName)
        {
            if (imageBuffer == null || imageBuffer.Length == 0)
                return null;

            try
            {
                // ✅ JPEG validation - magic bytes kontrol et (0xFFD8 = JPEG start)
                if (imageBuffer.Length < 2 || imageBuffer[0] != 0xFF || imageBuffer[1] != 0xD8)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE VALIDATION] Invalid JPEG header - bytes[0]={imageBuffer[0]:X2} bytes[1]={imageBuffer[1]:X2} (expected FFD8)");
                    return null; // Bozuk JPEG - kaydetme
                }

                // ✅ JPEG end marker kontrolü (0xFFD9)
                if (imageBuffer.Length < 4 || imageBuffer[imageBuffer.Length - 2] != 0xFF || imageBuffer[imageBuffer.Length - 1] != 0xD9)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE VALIDATION] Invalid JPEG footer - bytes[-2]={imageBuffer[imageBuffer.Length - 2]:X2} bytes[-1]={imageBuffer[imageBuffer.Length - 1]:X2} (expected FFD9). Size={imageBuffer.Length}");
                    // Warning sadece - bozuk JPEG'ler kaydedilebiliyor
                }

                // ✅ Minimum JPEG boyut kontrolü (küçük resimleri kontrol et)
                if (imageBuffer.Length < 500)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE VALIDATION] JPEG too small - Size={imageBuffer.Length} bytes (minimum 500). Likely corrupted.");
                    return null;
                }

                DateTime now = DateTime.Now;
                string timestamp = now.ToString("yyyyMMdd_HHmmss_fff");
                string fileName = $"{timestamp}_{plateNumber}.jpg";

                // RssCamera fallback'i Cam0 olarak ayarla (eğer gerçek kamera bilgisi yoksa)
                string folderName = cameraName;
                if (cameraName == "RssCamera")
                {
                    folderName = "Cam0";
                }

                string imagesDir = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Resimler",
                    now.Year.ToString(),
                    now.Month.ToString("D2"),
                    folderName
                );

                if (!Directory.Exists(imagesDir))
                    Directory.CreateDirectory(imagesDir);

                string filePath = Path.Combine(imagesDir, fileName);
                File.WriteAllBytes(filePath, imageBuffer);

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA IMAGE SAVED] {filePath}, Size: {imageBuffer.Length} bytes");
                return filePath;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA SAVE IMAGE ERROR] {ex.Message}");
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
