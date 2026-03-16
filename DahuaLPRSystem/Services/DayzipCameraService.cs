using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using AlphaPTS.Models;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Dayzip IP Kamerası - Tam SDK Entegrasyonu
    /// HTTP API + Event Push + License Plate Recognition
    /// </summary>
    public class DayzipCameraService
    {
        private readonly HttpClient _httpClient;
        private HttpListener _httpListener;
        private string _cameraIp;
        private int _cameraPort;
        private string _username;
        private string _password;
        private CancellationTokenSource _listenerCancellation;
        private string _callbackUrl; // Event push callback URL

        // Events
        public event EventHandler<string> OnConnectionStatusChanged;
        public event EventHandler<Exception> OnError;
        public event EventHandler<LicensePlateEvent> OnPlateDetected;
        public event EventHandler<string> OnEventReceived;

        public bool IsConnected { get; private set; }
        public bool IsListeningForEvents { get; private set; }

        public DayzipCameraService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(10);
        }

        /// <summary>
        /// Dayzip kamerasına HTTP API üzerinden bağlan
        /// </summary>
        public async Task<bool> ConnectAsync(Camera camera)
        {
            try
            {
                _cameraIp = camera.IpAddress;
                _cameraPort = camera.Port;
                _username = camera.Username;
                _password = camera.Password;

                // Basic Auth başlığını ayarla
                var authString = Convert.ToBase64String(
                    Encoding.ASCII.GetBytes($"{_username}:{_password}"));
                _httpClient.DefaultRequestHeaders.Authorization = 
                    new AuthenticationHeaderValue("Basic", authString);

                // API Test: Device Info
                var deviceInfo = await GetDeviceInfoAsync();
                if (string.IsNullOrEmpty(deviceInfo))
                {
                    IsConnected = false;
                    OnError?.Invoke(this, new Exception("Cihaz bilgisi alınamadı"));
                    return false;
                }

                IsConnected = true;
                OnConnectionStatusChanged?.Invoke(this, "Dayzip kamerasına bağlandı");
                return true;
            }
            catch (Exception ex)
            {
                IsConnected = false;
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        #region RTSP Stream Management

        /// <summary>
        /// Dayzip RTSP URL'sini dinamik olarak üret
        /// Format: rtsp://ip:554/rtsp/streaming?channel=X (kullanıcı/şifre gerektirmez)
        /// </summary>
        public string GetRtspUrl(int channel = 0)
        {
            if (!IsConnected)
                throw new Exception("Kamera bağlı değil");

            return $"rtsp://{_cameraIp}:554/rtsp/streaming?channel={channel}";
        }

        /// <summary>
        /// Desteklenen tüm RTSP URL formatlarını döndür
        /// </summary>
        public string[] GetAllRtspUrlFormats(int channel = 0)
        {
            return new[]
            {
                // Primary - Dayzip için doğru format
                $"rtsp://{_username}:{_password}@{_cameraIp}:554/rtsp/streaming?channel={channel}",
                
                // Alternatif formatlar
                $"rtsp://{_username}:{_password}@{_cameraIp}:554/rtsp/streaming?channel={channel}&subtype=0",
                $"rtsp://{_username}:{_password}@{_cameraIp}:554/ch{channel:D2}/0",
                $"rtsp://{_username}:{_password}@{_cameraIp}:554/stream/profile0",
                $"rtsp://{_username}:{_password}@{_cameraIp}:554/main",
                $"rtsp://{_username}:{_password}@{_cameraIp}:554/stream0",
            };
        }

        /// <summary>
        /// Kameradan snapshot al
        /// </summary>
        public async Task<byte[]> GetSnapshotAsync(int channel = 1)
        {
            try
            {
                if (!IsConnected)
                    throw new Exception("Kamera bağlı değil");

                var snapshotUrls = new[]
                {
                    $"http://{_cameraIp}:{_cameraPort}/api/snap/jpeg?channel={channel}",
                    $"http://{_cameraIp}:{_cameraPort}/cgi-bin/snapshot.cgi?channel={channel}",
                    $"http://{_cameraIp}:{_cameraPort}/jpeg?profile=0",
                    $"http://{_cameraIp}:{_cameraPort}/snapshot.jpg",
                };

                foreach (var url in snapshotUrls)
                {
                    try
                    {
                        var response = await _httpClient.GetAsync(url);
                        if (response.IsSuccessStatusCode)
                        {
                            return await response.Content.ReadAsByteArrayAsync();
                        }
                    }
                    catch (Exception)
                    {
                        // Retry with next URL format
                    }
                }

                throw new Exception("Snapshot alınamadı");
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return null;
            }
        }

        #endregion

        #region License Plate Recognition API

        /// <summary>
        /// Plaka tanıma veritabanından plaka sorgusu yap
        /// </summary>
        public async Task<List<LicensePlateData>> QueryLicensePlatesAsync(string plateNumber = null, int limit = 100)
        {
            try
            {
                if (!IsConnected)
                    throw new Exception("Kamera bağlı değil");

                var url = $"http://{_cameraIp}:{_cameraPort}/api/ai/recognize/licensePlate/query";
                var queryParams = new Dictionary<string, string>
                {
                    { "pageNo", "1" },
                    { "pageSize", limit.ToString() }
                };

                if (!string.IsNullOrEmpty(plateNumber))
                {
                    queryParams["plateNumber"] = plateNumber;
                }

                var queryString = BuildQueryString(queryParams);
                var response = await _httpClient.GetAsync(url + queryString);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<dynamic>(json);
                    
                    var plates = new List<LicensePlateData>();
                    if (result?.list != null)
                    {
                        foreach (var item in result.list)
                        {
                            plates.Add(new LicensePlateData
                            {
                                PlateNumber = item.plateNumber,
                                Confidence = (float)(item.confidence ?? 0),
                                Timestamp = DateTime.Parse(item.captureTime ?? DateTime.Now.ToString()),
                                Channel = (int)(item.channel ?? 1)
                            });
                        }
                    }

                    return plates;
                }

                return new List<LicensePlateData>();
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return new List<LicensePlateData>();
            }
        }

        /// <summary>
        /// Belirli bir plakayı veritabanında ara ve eşleştir
        /// </summary>
        public async Task<List<LicensePlateMatchResult>> SearchAndMatchLicensePlateAsync(string plateNumber)
        {
            try
            {
                if (!IsConnected)
                    throw new Exception("Kamera bağlı değil");

                var url = $"http://{_cameraIp}:{_cameraPort}/api/ai/recognize/licensePlate/search";
                var body = new
                {
                    plateNumber = plateNumber,
                    searchType = "exactMatch" // exactMatch, fuzzyMatch
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(body),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<dynamic>(json);
                    
                    var matches = new List<LicensePlateMatchResult>();
                    if (result?.list != null)
                    {
                        foreach (var item in result.list)
                        {
                            matches.Add(new LicensePlateMatchResult
                            {
                                PlateNumber = item.plateNumber,
                                MatchConfidence = (float)(item.matchConfidence ?? 0),
                                Timestamp = DateTime.Parse(item.captureTime ?? DateTime.Now.ToString()),
                                SnapshotUrl = item.snapshotUrl
                            });
                        }
                    }

                    return matches;
                }

                return new List<LicensePlateMatchResult>();
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return new List<LicensePlateMatchResult>();
            }
        }

        /// <summary>
        /// Plaka grubuna yeni plaka ekle (whitelist/blacklist)
        /// </summary>
        public async Task<bool> AddPlateToGroupAsync(string plateNumber, string groupId, string groupName)
        {
            try
            {
                if (!IsConnected)
                    throw new Exception("Kamera bağlı değil");

                var url = $"http://{_cameraIp}:{_cameraPort}/api/ai/recognize/licensePlateGroup/add";
                var body = new
                {
                    groupID = groupId,
                    groupName = groupName,
                    plateNumber = plateNumber
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(body),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.PostAsync(url, content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        #endregion

        #region Event Push & Subscription

        /// <summary>
        /// Kamera Event Push'ını dinlemeye başla
        /// Sistem, tespit edilen plakaları HTTP callback'le gönderir
        /// </summary>
        public async Task<bool> StartListeningForEventsAsync(string callbackUrl, int httpListenPort = 8888)
        {
            try
            {
                if (!IsConnected)
                    return false;

                _callbackUrl = callbackUrl;
                _listenerCancellation = new CancellationTokenSource();

                // HTTP Listener'ı başlat (callback URL'i receive etmek için)
                _httpListener = new HttpListener();
                _httpListener.Prefixes.Add($"http://localhost:{httpListenPort}/event/");
                _httpListener.Start();
                IsListeningForEvents = true;

                OnConnectionStatusChanged?.Invoke(this, $"Event dinleme başladı (port: {httpListenPort})");

                // Event dinleme thread'ini başlat
                _ = Task.Run(async () => await ListenForEventsAsync(httpListenPort), _listenerCancellation.Token);

                // Kamerayı callback URL'e abone et
                var subscribed = await SubscribeToCameraEventsAsync(callbackUrl);
                return subscribed;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                IsListeningForEvents = false;
                return false;
            }
        }

        /// <summary>
        /// HTTP callback'leri dinle
        /// </summary>
        private async Task ListenForEventsAsync(int port)
        {
            try
            {
                while (IsListeningForEvents && _httpListener != null)
                {
                    var context = await Task.Run(() => _httpListener.GetContext(), _listenerCancellation.Token);
                    
                    var request = context.Request;
                    var response = context.Response;

                    try
                    {
                        // POST body'yi oku
                        using (var reader = new System.IO.StreamReader(request.InputStream))
                        {
                            var body = await reader.ReadToEndAsync();
                            OnEventReceived?.Invoke(this, body);

                            // Plaka event'ini parse et
                            await ProcessEventAsync(body);
                        }

                        // HTTP 200 OK response'u gönder
                        response.StatusCode = 200;
                        response.Close();
                    }
                    catch (Exception ex)
                    {
                        OnError?.Invoke(this, ex);
                        response.StatusCode = 500;
                        response.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_listenerCancellation.Token.IsCancellationRequested)
                {
                    OnError?.Invoke(this, ex);
                }
            }
        }

        /// <summary>
        /// Gelen event'i işle ve plaka tespit event'i oluştur
        /// </summary>
        private async Task ProcessEventAsync(string eventJson)
        {
            try
            {
                var jObject = JObject.Parse(eventJson);
                
                // Event tipi kontrol et
                var eventType = jObject["eventType"]?.ToString();
                
                if (eventType == "LicensePlateDetection" || eventType?.Contains("licensePlate", StringComparison.OrdinalIgnoreCase) == true)
                {
                    var plateEvent = new LicensePlateEvent
                    {
                        PlateNumber = jObject["plateNumber"]?.ToString(),
                        Confidence = float.Parse(jObject["confidence"]?.ToString() ?? "0"),
                        Timestamp = DateTime.Parse(jObject["timestamp"]?.ToString() ?? DateTime.Now.ToString()),
                        SnapshotUrl = jObject["snapshotUrl"]?.ToString(),
                        SnapshotBase64 = jObject["snapshot"]?.ToString(),
                        Channel = int.Parse(jObject["channel"]?.ToString() ?? "1"),
                        VehicleColor = jObject["vehicleColor"]?.ToString(),
                        VehicleType = jObject["vehicleType"]?.ToString(),
                    };

                    OnPlateDetected?.Invoke(this, plateEvent);
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// Kamerayı Event Push için abone et
        /// </summary>
        private async Task<bool> SubscribeToCameraEventsAsync(string callbackUrl)
        {
            try
            {
                var url = $"http://{_cameraIp}:{_cameraPort}/api/event/subscribe";
                var body = new
                {
                    eventType = new[] { "LicensePlateDetection" },
                    callbackURL = callbackUrl,
                    httpMethod = "POST",
                    enabled = true
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(body),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.PostAsync(url, content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Event Push dinlemeyi durdur
        /// </summary>
        public void StopListeningForEvents()
        {
            IsListeningForEvents = false;
            _listenerCancellation?.Cancel();
            _httpListener?.Stop();
            _httpListener?.Close();
            OnConnectionStatusChanged?.Invoke(this, "Event dinleme durduruldu");
        }

        #endregion

        #region Device Info

        /// <summary>
        /// Cihazın temel bilgilerini al
        /// </summary>
        public async Task<string> GetDeviceInfoAsync()
        {
            try
            {
                if (!IsConnected)
                    return null;

                var infoUrl = $"http://{_cameraIp}:{_cameraPort}/api/system/general/get";
                var response = await _httpClient.GetAsync(infoUrl);
                
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }

                return null;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return null;
            }
        }

        #endregion

        #region Helpers

        private string BuildQueryString(Dictionary<string, string> parameters)
        {
            var sb = new StringBuilder("?");
            foreach (var kvp in parameters)
            {
                if (sb.Length > 1) sb.Append("&");
                sb.Append($"{kvp.Key}={Uri.EscapeDataString(kvp.Value)}");
            }
            return sb.ToString();
        }

        #endregion

        #region Cleanup

        public void Disconnect()
        {
            IsConnected = false;
            StopListeningForEvents();
            OnConnectionStatusChanged?.Invoke(this, "Bağlantı kesildi");
        }

        public void Dispose()
        {
            Disconnect();
            _httpClient?.Dispose();
        }

        #endregion
    }

    /// <summary>
    /// Plaka tespit event'i
    /// </summary>
    public class LicensePlateEvent
    {
        public string PlateNumber { get; set; }
        public float Confidence { get; set; }
        public DateTime Timestamp { get; set; }
        public string SnapshotUrl { get; set; }
        public string SnapshotBase64 { get; set; }
        public int Channel { get; set; }
        public string VehicleColor { get; set; }
        public string VehicleType { get; set; }
    }

    /// <summary>
    /// Plaka verisi (veritabanında)
    /// </summary>
    public class LicensePlateData
    {
        public string PlateNumber { get; set; }
        public float Confidence { get; set; }
        public DateTime Timestamp { get; set; }
        public int Channel { get; set; }
    }

    /// <summary>
    /// Plaka arama sonucu
    /// </summary>
    public class LicensePlateMatchResult
    {
        public string PlateNumber { get; set; }
        public float MatchConfidence { get; set; }
        public DateTime Timestamp { get; set; }
        public string SnapshotUrl { get; set; }
    }
}
