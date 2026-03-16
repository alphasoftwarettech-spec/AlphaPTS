using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AlphaPTS.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AlphaPTS.Services
{
    /// <summary>
    /// RssCamera kameralar için HTTP API tabanlı servis.
    /// Digest Authentication kullanarak kameraya bağlanır ve LPR olaylarını alır.
    /// </summary>
    public class RssCameraSdkCameraService : ICameraService
    {
        private HttpClient _httpClient;
        private HttpClientHandler _httpHandler;
        private string _baseUrl;
        private string _username;
        private string _password;
        private string _sessionCookie;
        private string _csrfToken;
        private Camera _camera;
        private bool _isConnected;
        private bool _isSubscribedToEvents;
        private CancellationTokenSource _eventPollingCts;
        private Task _eventPollingTask;

        public bool IsConnected => _isConnected;
        public bool IsPlayingLive => false; // Dayzip için RTSP ayrı kullanılacak
        public bool IsSubscribedToEvents => _isSubscribedToEvents;

        public event EventHandler<PlateRecognitionEvent> OnPlateRecognized;
        public event EventHandler<string> OnConnectionStatusChanged;
        public event EventHandler<Exception> OnError;

        public RssCameraSdkCameraService()
        {
            _httpHandler = new HttpClientHandler
            {
                Credentials = null,
                PreAuthenticate = false,
                UseCookies = true,
                CookieContainer = new CookieContainer()
            };
        }

        public bool Initialize()
        {
            try
            {
                _httpClient = new HttpClient(_httpHandler)
                {
                    Timeout = TimeSpan.FromSeconds(10)
                };
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool Login(Camera camera)
        {
            try
            {
                _camera = camera;
                _username = camera.Username;
                _password = camera.Password;
                _baseUrl = $"http://{camera.IpAddress}";

                // RssCamera için basit bağlantı testi - RTSP bağlantısı yapılacak
                // HTTP API login arka planda yapılacak (UI bloklamamak için)
                _isConnected = true;
                OnConnectionStatusChanged?.Invoke(this, "Bağlandı");
                
                // Arka planda HTTP login ve event push yapılandırması
                System.Threading.Tasks.Task.Run(async () =>
                {
                    try
                    {
                        var loginResult = await LoginWithDigestAuthAsync();
                        if (loginResult)
                        {
                            await ConfigureEventPushAsync();
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] HTTP API login successful for {camera.Name}");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Background login error: {ex.Message}");
                    }
                });
                
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        private async Task<bool> LoginWithDigestAuthAsync()
        {
            try
            {
                // Digest Auth handler oluştur
                var credentialCache = new CredentialCache();
                credentialCache.Add(new Uri(_baseUrl), "Digest", new NetworkCredential(_username, _password));

                _httpHandler.Credentials = credentialCache;
                _httpHandler.PreAuthenticate = true;

                // Login endpoint'ine POST
                var loginUrl = $"{_baseUrl}/API/Web/Login";
                var content = new StringContent("{}", Encoding.UTF8, "application/json");
                
                var response = await _httpClient.PostAsync(loginUrl, content);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LOGIN] Success: {responseBody}");
                    
                    // Cookie ve CSRF token'ı kaydet
                    if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
                    {
                        foreach (var cookie in cookies)
                        {
                            _sessionCookie = cookie;
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA COOKIE] {cookie}");
                        }
                    }
                    
                    if (response.Headers.TryGetValues("X-csrftoken", out var tokens))
                    {
                        foreach (var token in tokens)
                        {
                            _csrfToken = token;
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA CSRF] {token}");
                        }
                    }
                    
                    return true;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LOGIN] Failed: {response.StatusCode}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LOGIN ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        private async Task ConfigureEventPushAsync()
        {
            try
            {
                // Local PC IP'sini al
                string localIp = GetLocalIPAddress();
                int listenerPort = 8888;
                
                // API dokümantasyonuna göre Event Push yapılandırması
                // POST /API/AlarmConfig/EventPush/Set
                var pushConfig = new
                {
                    table = new
                    {
                        addr = localIp,
                        port = listenerPort,
                        url = "API/AlarmEvent/EventPush",
                        enable = true,
                        method = "POST",
                        push_way = "HTTP"
                    }
                };
                
                var setUrl = $"{_baseUrl}/API/AlarmConfig/EventPush/Set";
                var setContent = new StringContent(JsonConvert.SerializeObject(pushConfig), Encoding.UTF8, "application/json");
                
                var setResponse = await _httpClient.PostAsync(setUrl, setContent);
                var setResult = await setResponse.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA EVENT PUSH SET] Response: {setResponse.StatusCode} - {setResult}");
                
                if (setResponse.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA] Event Push configured to http://{localIp}:{listenerPort}/API/AlarmEvent/EventPush");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA EVENT PUSH ERROR] {ex.Message}");
            }
        }

        private string GetLocalIPAddress()
        {
            try
            {
                using (var socket = new System.Net.Sockets.Socket(
                    System.Net.Sockets.AddressFamily.InterNetwork,
                    System.Net.Sockets.SocketType.Dgram, 0))
                {
                    socket.Connect("8.8.8.8", 65530);
                    var endPoint = socket.LocalEndPoint as IPEndPoint;
                    return endPoint?.Address.ToString() ?? "192.168.1.36";
                }
            }
            catch
            {
                return "192.168.1.36";
            }
        }

        public bool Logout()
        {
            try
            {
                StopPlateRecognitionEvents();
                
                if (_httpClient != null)
                {
                    var logoutUrl = $"{_baseUrl}/API/Web/Logout";
                    var content = new StringContent("{}", Encoding.UTF8, "application/json");
                    _httpClient.PostAsync(logoutUrl, content).GetAwaiter().GetResult();
                }
                
                _isConnected = false;
                OnConnectionStatusChanged?.Invoke(this, "Disconnected");
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool StartLiveView(IntPtr windowHandle, int channel = 0)
        {
            // Dayzip için RTSP stream ayrı kullanılacak (VLC veya LibVLCSharp ile)
            // Bu metod sadece RTSP URL'ini döndürmek için kullanılabilir
            System.Diagnostics.Debug.WriteLine($"[DAYZIP] RTSP URL: rtsp://{_camera.IpAddress}:554/rtsp/streaming?channel={channel}");
            return true;
        }

        public bool StopLiveView()
        {
            return true;
        }

        public bool SubscribePlateRecognitionEvents(int channel = 0)
        {
            try
            {
                if (!_isConnected) return false;

                _eventPollingCts = new CancellationTokenSource();
                _isSubscribedToEvents = true;
                
                // Event polling başlat
                _eventPollingTask = Task.Run(async () =>
                {
                    while (!_eventPollingCts.Token.IsCancellationRequested)
                    {
                        try
                        {
                            await CheckForEventsAsync(channel);
                            await Task.Delay(1000, _eventPollingCts.Token); // 1 saniye aralıkla kontrol
                        }
                        catch (TaskCanceledException)
                        {
                            break;
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[DAYZIP EVENT POLL ERROR] {ex.Message}");
                        }
                    }
                }, _eventPollingCts.Token);

                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        private async Task CheckForEventsAsync(int channel)
        {
            try
            {
                var eventUrl = $"{_baseUrl}/API/Event/Check";
                var content = new StringContent("{}", Encoding.UTF8, "application/json");
                
                var response = await _httpClient.PostAsync(eventUrl, content);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    
                    if (!string.IsNullOrWhiteSpace(responseBody) && responseBody != "{}")
                    {
                        ProcessEventResponse(responseBody, channel);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAYZIP CHECK EVENTS ERROR] {ex.Message}");
            }
        }

        private void ProcessEventResponse(string jsonResponse, int channel)
        {
            try
            {
                var json = JObject.Parse(jsonResponse);
                
                // LPR event'lerini kontrol et
                if (json["events"] != null)
                {
                    foreach (var eventItem in json["events"])
                    {
                        var eventType = eventItem["type"]?.ToString();
                        
                        if (eventType == "LPR" || eventType == "LicensePlate" || eventType == "TrafficJunction")
                        {
                            var plateEvent = ParsePlateEvent(eventItem, channel);
                            if (plateEvent != null)
                            {
                                OnPlateRecognized?.Invoke(this, plateEvent);
                            }
                        }
                    }
                }
                
                // Alternatif format kontrolü
                if (json["plate"] != null || json["PlateNumber"] != null || json["license_plate"] != null)
                {
                    var plateEvent = ParsePlateEvent(json, channel);
                    if (plateEvent != null)
                    {
                        OnPlateRecognized?.Invoke(this, plateEvent);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAYZIP PARSE EVENT ERROR] {ex.Message}");
            }
        }

        private PlateRecognitionEvent ParsePlateEvent(JToken eventData, int channel)
        {
            try
            {
                string plateNumber = 
                    eventData["plate"]?.ToString() ??
                    eventData["PlateNumber"]?.ToString() ??
                    eventData["license_plate"]?.ToString() ??
                    eventData["plateNumber"]?.ToString() ??
                    eventData["data"]?["plate"]?.ToString();

                if (string.IsNullOrWhiteSpace(plateNumber))
                    return null;

                // Resim verisini al
                byte[] imageBuffer = null;
                string imagePath = null;
                
                var imageData = eventData["image"]?.ToString() ?? 
                               eventData["plateImage"]?.ToString() ??
                               eventData["picture"]?.ToString();
                
                if (!string.IsNullOrEmpty(imageData))
                {
                    try
                    {
                        imageBuffer = Convert.FromBase64String(imageData);
                        imagePath = SaveImageToFile(imageBuffer, plateNumber, channel);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Image processing failed: {ex.Message}");
                    }
                }

                return new PlateRecognitionEvent
                {
                    PlateNumber = plateNumber.Trim().ToUpper(),
                    PlateColor = eventData["plateColor"]?.ToString() ?? "",
                    PlateType = eventData["plateType"]?.ToString() ?? "",
                    VehicleColor = eventData["vehicleColor"]?.ToString() ?? "",
                    VehicleType = eventData["vehicleType"]?.ToString() ?? "",
                    LaneNumber = eventData["lane"]?.ToObject<int>() ?? 0,
                    EventTime = DateTime.Now,
                    CameraChannel = channel,
                    EventType = _camera?.CameraType ?? "Entry",  // ✅ Use camera's CameraType (Entry/Exit)
                    EventTypeDesc = "Dayzip LPR Event",
                    PlateImage = imageBuffer,
                    PlateImagePath = imagePath,
                    VehicleImagePath = imagePath,
                    Speed = 0
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAYZIP PARSE PLATE ERROR] {ex.Message}");
                return null;
            }
        }

        private string SaveImageToFile(byte[] imageBuffer, string plateNumber, int channel)
        {
            if (imageBuffer == null || imageBuffer.Length == 0)
                return null;

            try
            {
                DateTime now = DateTime.Now;
                string timestamp = now.ToString("yyyyMMdd_HHmmss_fff");
                string cameraName = _camera?.Name ?? $"DayzipCam{channel + 1}";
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

        public bool StopPlateRecognitionEvents()
        {
            try
            {
                _eventPollingCts?.Cancel();
                _isSubscribedToEvents = false;
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool OpenBarrier(int channel, string plateNumber = "", bool momentary = true, int momentaryDurationMs = 5000)
        {
            try
            {
                if (!_isConnected) return false;

                // Dayzip kamera üzerinden röle/barrier kontrolü
                var barrierUrl = $"{_baseUrl}/API/System/Output/Set";
                var barrierData = new
                {
                    channel = channel,
                    action = "open",
                    plate = plateNumber
                };
                
                var content = new StringContent(JsonConvert.SerializeObject(barrierData), Encoding.UTF8, "application/json");
                var response = _httpClient.PostAsync(barrierUrl, content).GetAwaiter().GetResult();
                
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER OPEN] Channel:{channel}, Plate:{plateNumber}, Status:{response.StatusCode}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool KeepRelayOpen(int channel)
        {
            try
            {
                if (!_isConnected) return false;

                var relayUrl = $"{_baseUrl}/API/System/Output/Set";
                var relayData = new
                {
                    channel = channel,
                    action = "keep_open",
                    mode = "manual"
                };
                
                var content = new StringContent(JsonConvert.SerializeObject(relayData), Encoding.UTF8, "application/json");
                var response = _httpClient.PostAsync(relayUrl, content).GetAwaiter().GetResult();
                
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool CloseRelay(int channel)
        {
            try
            {
                if (!_isConnected) return false;

                var relayUrl = $"{_baseUrl}/API/System/Output/Set";
                var relayData = new
                {
                    channel = channel,
                    action = "close"
                };
                
                var content = new StringContent(JsonConvert.SerializeObject(relayData), Encoding.UTF8, "application/json");
                var response = _httpClient.PostAsync(relayUrl, content).GetAwaiter().GetResult();
                
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public string GetRtspUrl(int channel = 0)
        {
            if (_camera == null) return null;
            return $"rtsp://{_camera.IpAddress}:554/rtsp/streaming?channel={channel}";
        }

        #region Plaka Yönetimi (Beyaz Liste)

        public bool AddPlateToWhiteList(string plateNumber, string ownerName = "")
        {
            try
            {
                if (!_isConnected) return false;

                // Dayzip API: POST /API/AI/Plates/Add
                var addUrl = $"{_baseUrl}/API/AI/Plates/Add";
                var plateData = new
                {
                    version = "1.0",
                    data = new
                    {
                        Id = plateNumber.ToUpper().Trim(),
                        GrpId = 1, // Beyaz liste grubu
                        Owner = ownerName ?? "",
                        Remark = "AlphaPTS"
                    }
                };

                var content = new StringContent(JsonConvert.SerializeObject(plateData), Encoding.UTF8, "application/json");
                var response = _httpClient.PostAsync(addUrl, content).GetAwaiter().GetResult();
                var result = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA WHITELIST ADD] {plateNumber} - {response.StatusCode}: {result}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA WHITELIST ADD ERROR] {plateNumber}: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool RemovePlateFromWhiteList(string plateNumber)
        {
            try
            {
                if (!_isConnected) return false;

                // Dayzip API: POST /API/AI/Plates/Remove
                var removeUrl = $"{_baseUrl}/API/AI/Plates/Remove";
                var plateData = new
                {
                    version = "1.0",
                    data = new
                    {
                        Id = plateNumber.ToUpper().Trim()
                    }
                };

                var content = new StringContent(JsonConvert.SerializeObject(plateData), Encoding.UTF8, "application/json");
                var response = _httpClient.PostAsync(removeUrl, content).GetAwaiter().GetResult();
                var result = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA WHITELIST REMOVE] {plateNumber} - {response.StatusCode}: {result}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA WHITELIST REMOVE ERROR] {plateNumber}: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public int SyncAllPlatesToWhiteList(System.Collections.Generic.List<CameraPlateInfo> plates)
        {
            int successCount = 0;
            
            if (plates == null || plates.Count == 0)
                return 0;

            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA WHITELIST SYNC] Starting sync of {plates.Count} plates...");

            foreach (var plate in plates)
            {
                if (AddPlateToWhiteList(plate.PlateNumber, plate.OwnerName))
                {
                    successCount++;
                }
                
                // Rate limiting - kamerayı yormamak için
                System.Threading.Thread.Sleep(100);
            }

            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA WHITELIST SYNC] Completed: {successCount}/{plates.Count} plates synced");
            return successCount;
        }

        #endregion

        public void Dispose()
        {
            StopPlateRecognitionEvents();
            Logout();
            _httpClient?.Dispose();
            _httpHandler?.Dispose();
        }
    }
}
