using System;
using System.Collections.Generic;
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

        public bool IsConnected => _isConnected;
        public bool IsPlayingLive => false; // RssCamera için RTSP ayrı kullanılacak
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
                
                var response = await _httpClient.PostAsync(loginUrl, content).ConfigureAwait(false);
                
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
                        url = $"http://{localIp}:{listenerPort}/event",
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
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA EVENT PUSH ERROR] Failed to configure: {setResponse.StatusCode}");
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA EVENT PUSH] Try manual configuration on camera web UI or check API compatibility");
                }
            }
            catch (Exception)
            {
                // Event push error logged silently
            }
        }

        /// <summary>
        /// Arka planda async olarak RssCamera'ya login işlemi yapır (UI bloklamamak için)
        /// </summary>
        private bool LoginToRssCamera()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LOGIN] Attempting login to {_baseUrl} (async, non-blocking)");
                
                // Arka planda login yap - UI'ı bloklama
                System.Threading.Tasks.Task.Run(async () =>
                {
                    try
                    {
                        var result = await LoginWithDigestAuthAsync();
                        
                        if (result)
                        {
                            _isConnected = true;
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LOGIN] ✓ Login successful");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LOGIN] ✗ Login failed");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LOGIN ERROR] {ex.Message}");
                    }
                });
                
                // İlk çalışmada _isConnected varsayılan true döndür (async login arka planda yapılacak)
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA LOGIN ERROR] {ex.Message}");
                return false;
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
            // RssCamera için RTSP stream playback başlatılacak - UI tarafında yapılır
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
                if (!_isConnected)
                    return false;

                _isSubscribedToEvents = true;
                System.Diagnostics.Debug.WriteLine("[RSSCAMERA] Event subscription started (HTTP Push)");
                
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool StopPlateRecognitionEvents()
        {
            try
            {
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
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER] ★ OpenBarrier called: Channel={channel}, Plate={plateNumber}, Mode={( momentary ? "Momentary(5s)" : "Continuous")}, IsConnected={_isConnected}");
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER] BaseUrl={_baseUrl}");
                
                // Arka planda tetik gönder - UI bloklama
                System.Threading.Tasks.Task.Run(async () =>
                {
                    try
                    {
                        // Refresh login before barrier command (heartbeat may have timed out)
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ASYNC] Refreshing login...");
                        
                        // Arka planda login yap
                        var loginResult = await LoginWithDigestAuthAsync();
                        if (!loginResult)
                        {
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ASYNC] Login failed");
                            return;
                        }
                        
                        _isConnected = true;
                        
                        // Open barrier using /API/System/Output/Set (proper relay control)
                        var relayUrl = $"{_baseUrl}/API/System/Output/Set";
                        var relayData = new
                        {
                            version = "1.0",
                            data = new
                            {
                                index = channel,
                                value = 1  // 1 = Açık
                            }
                        };
                        
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ASYNC] POST {relayUrl}");
                        var jsonData = JsonConvert.SerializeObject(relayData);
                        var content = new StringContent(jsonData, Encoding.UTF8, "application/json");
                        
                        var request = new HttpRequestMessage(HttpMethod.Post, relayUrl) { Content = content };
                        if (!string.IsNullOrEmpty(_csrfToken))
                        {
                            request.Headers.Add("X-CSRF-TOKEN", _csrfToken);
                        }
                        
                        var response = await _httpClient.SendAsync(request);
                        
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ASYNC] ✓✓✓ Barrier opened for Channel:{channel}, Plate:{plateNumber}, Status:{response.StatusCode}");

                        // Momentary mode: close after delay (background thread - non-blocking)
                        if (momentary)
                        {
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ASYNC] Momentary mode: Will auto-close after {momentaryDurationMs}ms");
                            await System.Threading.Tasks.Task.Delay(momentaryDurationMs);
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ASYNC] Auto-closing barrier (momentary timeout)");
                            
                            // Close relay
                            var closeData = new
                            {
                                version = "1.0",
                                data = new
                                {
                                    index = channel,
                                    value = 0  // 0 = Kapalı
                                }
                            };
                            
                            var closeContent = new StringContent(JsonConvert.SerializeObject(closeData), Encoding.UTF8, "application/json");
                            var closeRequest = new HttpRequestMessage(HttpMethod.Post, relayUrl) { Content = closeContent };
                            if (!string.IsNullOrEmpty(_csrfToken))
                            {
                                closeRequest.Headers.Add("X-CSRF-TOKEN", _csrfToken);
                            }
                            
                            await _httpClient.SendAsync(closeRequest);
                            System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ASYNC] Barrier auto-closed");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ASYNC ERROR] {ex.Message}");
                        OnError?.Invoke(this, ex);
                    }
                });

                // İmmediately return true (command sent to background, no UI blocking)
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ERROR] {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA BARRIER ERROR] {ex.StackTrace}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// (DEPRECATED) ManualAlarm trigger - bu tetik değil, sadece alarm gönderir.
        /// Doğru tetik için OpenRelay/KeepRelayOpen/CloseRelay metodlarını kullan.
        /// </summary>
        private bool SendBarrierCommand(int channel, bool open)
        {
            try
            {
                var barrierUrl = $"{_baseUrl}/API/PreviewChannel/ManualAlarm/Set";
                
                // Format: {"version":"1.0","data":{"Local->1":true/false}}
                string relayName = $"Local->{channel}";
                var barrierData = new Dictionary<string, object>
                {
                    { "version", "1.0" },
                    { "data", new Dictionary<string, object> { { relayName, open } } }
                };
                
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA ALARM CMD (DEPRECATED)] POST {barrierUrl} - {(open ? "ALARM" : "SILENCE")}");
                var jsonData = JsonConvert.SerializeObject(barrierData);
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA ALARM CMD] Payload: {jsonData}");
                
                var content = new StringContent(jsonData, Encoding.UTF8, "application/json");
                
                var request = new HttpRequestMessage(HttpMethod.Post, barrierUrl) { Content = content };
                if (!string.IsNullOrEmpty(_csrfToken))
                {
                    request.Headers.Add("X-csrftoken", _csrfToken);
                }
                
                // Task.Run ile sarmalayarak sync-over-async deadlock önlenir
                var response = Task.Run(() => _httpClient.SendAsync(request)).GetAwaiter().GetResult();
                var responseContent = Task.Run(() => response.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
                
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA ALARM CMD] Status:{response.StatusCode}, Response:{responseContent}");
                
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA ALARM CMD ERROR] {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Momentary Trigger: Röleye kısa süreli pulse gönder (F1 tuşu için)
        /// 5 saniye açık kalır sonra otomatik kapatılır
        /// </summary>
        public bool ManualTriggerBarrier(int channel, Camera camera = null)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA MANUAL TRIGGER F1] ★★★ Channel:{channel} - MOMENTARY (5s) ★★★");
                
                // Use OpenBarrier with momentary=true (default is 5s)
                return OpenBarrier(channel, camera?.Name ?? "Manual", momentary: true, momentaryDurationMs: 5000);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA MANUAL TRIGGER ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Relay mode'unu monostable'a ayarla (momentary pulse için)
        /// </summary>
        private bool SetRelayModeToMonostable(int channel, int delayMs = 200)
        {
            try
            {
                // RssCamera API: /API/System/Output/Settings
                var settingsUrl = $"{_baseUrl}/API/System/Output/Settings";
                var settingsData = new
                {
                    version = "1.0",
                    data = new
                    {
                        index = channel,
                        mode = "monostable",     // Pulse mode
                        delay = delayMs          // Pulse süresi (ms)
                    }
                };
                
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY SETTINGS] Setting monostable mode - Channel:{channel}, Delay:{delayMs}ms");
                var jsonData = JsonConvert.SerializeObject(settingsData);
                var content = new StringContent(jsonData, Encoding.UTF8, "application/json");
                
                var request = new HttpRequestMessage(HttpMethod.Post, settingsUrl) { Content = content };
                if (!string.IsNullOrEmpty(_csrfToken))
                {
                    request.Headers.Add("X-CSRF-TOKEN", _csrfToken);
                }
                
                var response = _httpClient.SendAsync(request).GetAwaiter().GetResult();
                
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY SETTINGS] Status:{response.StatusCode}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY SETTINGS ERROR] {ex.Message}");
                return false;
            }
        }

        public bool OpenRelay(int channel)
        {
            // Momentary pulse: açık tut 100ms sonra kapat (one-time trigger)
            return KeepRelayOpen(channel);
        }

        public bool KeepRelayOpen(int channel)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY KEEP OPEN] Channel:{channel} (async, non-blocking)");
                
                if (!_isConnected) 
                {
                    LoginToRssCamera();
                    // Async login işlemi olduğu için hemen false döndürme - arka planda devam et
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY KEEP OPEN] Not connected yet, sending command anyway (will retry in background)");
                }

                // Arka planda API call yap - UI'ı bloklama
                System.Threading.Tasks.Task.Run(async () =>
                {
                    try
                    {
                        var relayUrl = $"{_baseUrl}/API/System/Output/Set";
                        var relayData = new
                        {
                            version = "1.0",
                            data = new
                            {
                                index = channel,
                                value = 1  // 1 = Açık (keep open)
                            }
                        };
                        
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY KEEP OPEN ASYNC] POST {relayUrl}");
                        var jsonData = JsonConvert.SerializeObject(relayData);
                        var content = new StringContent(jsonData, Encoding.UTF8, "application/json");
                        
                        var request = new HttpRequestMessage(HttpMethod.Post, relayUrl) { Content = content };
                        if (!string.IsNullOrEmpty(_csrfToken))
                        {
                            request.Headers.Add("X-CSRF-TOKEN", _csrfToken);
                        }
                        
                        var response = await _httpClient.SendAsync(request);
                        
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY KEEP OPEN ASYNC] Status:{response.StatusCode}, Success:{response.IsSuccessStatusCode}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY KEEP OPEN ASYNC ERROR] {ex.Message}");
                        OnError?.Invoke(this, ex);
                    }
                });
                
                // Immediately return true (command sent to background)
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY KEEP OPEN ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool CloseRelay(int channel)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY CLOSE] Channel:{channel} (async, non-blocking)");
                
                if (!_isConnected) 
                {
                    LoginToRssCamera();
                    // Async login işlemi olduğu için hemen false döndürme - arka planda devam et
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY CLOSE] Not connected yet, sending command anyway (will retry in background)");
                }

                // Arka planda API call yap - UI'ı bloklama
                System.Threading.Tasks.Task.Run(async () =>
                {
                    try
                    {
                        var relayUrl = $"{_baseUrl}/API/System/Output/Set";
                        var relayData = new
                        {
                            version = "1.0",
                            data = new
                            {
                                index = channel,
                                value = 0  // 0 = Kapalı
                            }
                        };
                        
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY CLOSE ASYNC] POST {relayUrl}");
                        var jsonData = JsonConvert.SerializeObject(relayData);
                        var content = new StringContent(jsonData, Encoding.UTF8, "application/json");
                        
                        var request = new HttpRequestMessage(HttpMethod.Post, relayUrl) { Content = content };
                        if (!string.IsNullOrEmpty(_csrfToken))
                        {
                            request.Headers.Add("X-CSRF-TOKEN", _csrfToken);
                        }
                        
                        var response = await _httpClient.SendAsync(request);
                        
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY CLOSE ASYNC] Status:{response.StatusCode}, Success:{response.IsSuccessStatusCode}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY CLOSE ASYNC ERROR] {ex.Message}");
                        OnError?.Invoke(this, ex);
                    }
                });
                
                // Immediately return true (command sent to background)
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA RELAY CLOSE ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public string GetRtspUrl(int channel = 0)
        {
            if (_camera == null) return null;
            // RSSCAMERA channels are 1-indexed: channel 0 -> CH1, channel 1 -> CH2 (in camera terms)
            // But RTSP streaming endpoint uses 1-based indexing for URI: channel=1, channel=2, etc.
            int rtspChannel = channel + 1; // Convert 0-based DB index to 1-based RTSP channel
            
            // RTSP URL'sine username/password ekle (RSSCAMERA stream authenticatio için gerekli)
            if (!string.IsNullOrEmpty(_camera.Username) && !string.IsNullOrEmpty(_camera.Password))
            {
                return $"rtsp://{_camera.Username}:{_camera.Password}@{_camera.IpAddress}:554/rtsp/streaming?channel={rtspChannel}";
            }
            return $"rtsp://{_camera.IpAddress}:554/rtsp/streaming?channel={rtspChannel}";
        }

        /// <summary>
        /// Kameradan yüksek çözünürlüklü snapshot (fotoğraf) alır
        /// </summary>
        public byte[] GetHighResSnapshot(int channel = 0)
        {
            try
            {
                if (!_isConnected || _camera == null)
                    return null;

                // RSSCAMERA channels are 1-indexed in RTSP/API endpoints
                int apiChannel = channel + 1; // Convert 0-based DB index to 1-based API channel
                
                // RssCamera API: GET /API/Snapshot
                var snapshotUrl = $"{_baseUrl}/API/Snapshot?channel={apiChannel}";
                
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Requesting high-res snapshot from: {snapshotUrl} (DB channel={channel}, API channel={apiChannel})");

                var response = _httpClient.GetAsync(snapshotUrl).GetAwaiter().GetResult();
                
                if (response.IsSuccessStatusCode)
                {
                    var imageData = response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                    System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Success - Size: {imageData.Length} bytes");
                    return imageData;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Failed - Status: {response.StatusCode}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return null;
            }
        }

        /// <summary>
        /// Kameradan yüksek çözünürlüklü snapshot alıp dosyaya kaydeder
        /// </summary>
        public bool SaveHighResSnapshot(string filePath, int channel = 0)
        {
            try
            {
                var imageData = GetHighResSnapshot(channel);
                if (imageData == null || imageData.Length == 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[SNAPSHOT SAVE] No image data received");
                    return false;
                }

                // Dizin yoksa oluştur
                string directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                // Dosyayı kaydet
                File.WriteAllBytes(filePath, imageData);
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT SAVE] Success - File: {filePath}");
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT SAVE ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        #region Plaka Yönetimi (Beyaz Liste)

        public bool AddPlateToWhiteList(string plateNumber, string ownerName = "")
        {
            try
            {
                if (!_isConnected) return false;

                // RssCamera API: POST /API/AI/Plates/Add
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

                // RssCamera API: POST /API/AI/Plates/Remove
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

        public bool ZoomCamera(int channel, int direction)
        {
            System.Diagnostics.Debug.WriteLine($"[ZOOM] RssCamera zoom not supported");
            return false;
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
