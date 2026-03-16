using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AlphaPTS.Models;
using DahuaLPRSystem;

namespace AlphaPTS.Services
{
    /// <summary>
    /// RssCamera Kamera Entegrasyonu - Ana Yönetici
    /// 
    /// Sorumluluğu:
    /// 1. Kameraya bağlan (RTSP + HTTP API)
    /// 2. Stream dinle (Event Push)
    /// 3. Plaka tespit et
    /// 4. Abone kontrol et
    /// 5. Tetik ver (kapı açma, alarm, işık, ses)
    /// 6. Event log'la
    /// </summary>
    public class RssCameraIntegrationManager : IDisposable
    {
        private readonly RssCameraService _cameraService;
        private readonly LicensePlateTriggerService _triggerService;
        private readonly StreamProcessingService _streamService;
        private readonly System.Windows.Forms.PictureBox _videoDisplay;
        private RTSPStreamViewer _rtspViewer;

        // State
        private Camera _currentCamera;
        private bool _isRunning;

        // Events
        public event EventHandler<string> OnStatusChanged;
        public event EventHandler<LicensePlateEvent> OnPlateDetected;
        public event EventHandler<TriggerResult> OnTriggerExecuted;
        public event EventHandler<string> OnLog;
        public event EventHandler<Exception> OnError;

        public RssCameraIntegrationManager(System.Windows.Forms.PictureBox videoDisplay = null)
        {
            _cameraService = new RssCameraService();
            _triggerService = new LicensePlateTriggerService();
            _streamService = new StreamProcessingService();
            _videoDisplay = videoDisplay;

            // Event'leri forward et
            _cameraService.OnPlateDetected += (s, e) => OnPlateDetected?.Invoke(this, e);
            _cameraService.OnConnectionStatusChanged += (s, status) => UpdateStatus(status);
            _cameraService.OnError += (s, ex) => OnError?.Invoke(this, ex);

            _triggerService.OnTriggerExecuted += (s, args) => 
            {
                UpdateStatus($"Tetik: {args.PlateNumber} -> {args.TriggerType}");
            };
            _triggerService.OnLog += (s, log) => OnLog?.Invoke(this, log);
            _triggerService.OnError += (s, ex) => OnError?.Invoke(this, ex);
        }

        /// <summary>
        /// RssCamera kamerası ile tam entegrasyonu başlat
        /// 1. Kameraya bağlan
        /// 2. Event Push dinlemeye başla
        /// 3. Stream işlemeye başla (RTSP)
        /// 4. Canlı görüntüyü PictureBox'da göster
        /// </summary>
        public async Task<bool> InitializeAsync(Camera camera, 
            int httpListenPort = 8888,
            string callbackUrl = null)
        {
            try
            {
                _currentCamera = camera;
                UpdateStatus("RssCamera kamerasına bağlanıyor...");

                // 1. Kameraya HTTP API ile bağlan
                var connected = await _cameraService.ConnectAsync(camera);
                if (!connected)
                {
                    UpdateStatus("Kameraya bağlanılamadı");
                    return false;
                }

                UpdateStatus("Kamerayla bağlantı kuruldu");

                // 2. Event Push callback URL'i ayarla
                if (string.IsNullOrEmpty(callbackUrl))
                {
                    // Varsayılan: localhost:8888/event/
                    callbackUrl = $"http://localhost:{httpListenPort}/event/";
                }

                // 3. Event dinlemeye başla
                var eventListenerStarted = await _cameraService.StartListeningForEventsAsync(callbackUrl, httpListenPort);
                if (!eventListenerStarted)
                {
                    UpdateStatus("Event dinleme başlatılamadı (uyarı)");
                    // Devam et, çünkü RTSP stream yine de çalışabilir
                }

                // 4. RTSP stream işlemeye başla
                var rtspUrl = _cameraService.GetRtspUrl(camera.Channel);
                var streamStarted = await _streamService.StartStreamProcessingAsync(
                    rtspUrl, 
                    camera.Username, 
                    camera.Password
                );

                if (!streamStarted)
                {
                    UpdateStatus("RTSP stream işlenemedi (uyarı)");
                }

                // 5. PictureBox'da RTSP stream'i göster (varsa)
                if (_videoDisplay != null)
                {
                    var rtspUrl = GetRtspUrl(camera);
                    _rtspViewer = new RTSPStreamViewer(_videoDisplay);
                    _rtspViewer.OnError += (s, ex) => OnError?.Invoke(this, ex);
                    _rtspViewer.OnLog += (s, log) => OnLog?.Invoke(this, log);
                    _rtspViewer.StartStream(rtspUrl, camera.Username, camera.Password);
                    UpdateStatus("Canlı RTSP görüntüsü gösterilmesi başlandı");
                }

                _isRunning = true;
                UpdateStatus("RssCamera entegrasyonu aktif");
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                UpdateStatus($"Hata: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// RTSP URL'sini üret
        /// RssCamera: rtsp://user:pass@ip:554/rtsp/streaming?channel=X
        /// </summary>
        private string GetRtspUrl(Camera camera)
        {
            return $"rtsp://{camera.Username}:{camera.Password}@{camera.IpAddress}:554/rtsp/streaming?channel={camera.Channel}";
        }

        /// <summary>
        /// Tespit edilen plakayı işle
        /// </summary>
        public async Task ProcessPlateAsync(LicensePlateEvent plateEvent, string triggerType = "Geçiş")
        {
            try
            {
                if (_currentCamera == null)
                {
                    OnError?.Invoke(this, new Exception("Kamera tanımlanmamış"));
                    return;
                }

                // Tetiklemeyi yap
                var result = await _triggerService.ProcessDetectedPlateAsync(
                    plateEvent,
                    _currentCamera,
                    triggerType
                );

                OnTriggerExecuted?.Invoke(this, result);
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// Veritabanından belirli bir plakayı ara
        /// </summary>
        public async Task<List<LicensePlateData>> QueryPlatesAsync(string plateNumber = null)
        {
            return await _cameraService.QueryLicensePlatesAsync(plateNumber);
        }

        /// <summary>
        /// Plakayı abone grubuna ekle (whitelist/blacklist)
        /// </summary>
        public async Task<bool> AddPlateToGroupAsync(string plateNumber, string groupId, string groupName)
        {
            return await _cameraService.AddPlateToGroupAsync(plateNumber, groupId, groupName);
        }

        /// <summary>
        /// Entegrasyon durumunu al
        /// </summary>
        public Dictionary<string, object> GetStatus()
        {
            return new Dictionary<string, object>
            {
                { "IsRunning", _isRunning },
                { "IsConnected", _cameraService.IsConnected },
                { "IsListeningForEvents", _cameraService.IsListeningForEvents },
                { "IsProcessingStream", _streamService.IsProcessing },
                { "Camera", _currentCamera?.CameraName },
                { "Timestamp", DateTime.Now }
            };
        }

        /// <summary>
        /// Kamerayı test et (bağlantı + RTSP)
        /// </summary>
        public async Task<CameraTestResult> TestCameraAsync(Camera camera)
        {
            try
            {
                var result = new CameraTestResult { CameraName = camera.CameraName };

                // HTTP API test
                var tempService = new RssCameraService();
                result.HttpConnectionSuccess = await tempService.ConnectAsync(camera);

                if (result.HttpConnectionSuccess)
                {
                    result.HttpConnectionSuccess = !string.IsNullOrEmpty(await tempService.GetDeviceInfoAsync());
                }

                // RTSP test
                try
                {
                    var rtspUrl = tempService.GetRtspUrl(camera.Channel);
                    var streamService = new StreamProcessingService();
                    result.RtspConnectionSuccess = await streamService.TestConnectionAsync(rtspUrl, camera.Username, camera.Password);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[RTSP TEST] Connection test failed: {ex.Message}");
                }

                // Snapshot test
                try
                {
                    var snapshot = await tempService.GetSnapshotAsync(camera.Channel);
                    result.SnapshotSuccess = snapshot != null && snapshot.Length > 0;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[SNAPSHOT TEST] Snapshot test failed: {ex.Message}");
                }

                result.IsSuccessful = result.HttpConnectionSuccess || result.RtspConnectionSuccess;
                tempService.Dispose();

                return result;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return new CameraTestResult { CameraName = camera.CameraName, IsSuccessful = false };
            }
        }

        /// <summary>
        /// Kamera snapshot'ı al
        /// </summary>
        public async Task<byte[]> GetCameraSnapshotAsync()
        {
            if (_currentCamera == null)
                return null;

            return await _cameraService.GetSnapshotAsync(_currentCamera.Channel);
        }

        /// <summary>
        /// Entegrasyon'u durdur
        /// </summary>
        public void Stop()
        {
            _isRunning = false;
            _rtspViewer?.StopStream();
            _cameraService?.StopListeningForEvents();
            _streamService?.StopProcessing();
            _cameraService?.Disconnect();
            UpdateStatus("RssCamera entegrasyonu durduruldu");
        }

        private void UpdateStatus(string status)
        {
            OnStatusChanged?.Invoke(this, status);
            OnLog?.Invoke(this, $"[{DateTime.Now:HH:mm:ss}] {status}");
        }

        public void Dispose()
        {
            Stop();
            _rtspViewer?.Dispose();
            _cameraService?.Dispose();
            _triggerService?.Dispose();
            _streamService?.Dispose();
        }
    }

    /// <summary>
    /// Kamera test sonucu
    /// </summary>
    public class CameraTestResult
    {
        public string CameraName { get; set; }
        public bool HttpConnectionSuccess { get; set; }
        public bool RtspConnectionSuccess { get; set; }
        public bool SnapshotSuccess { get; set; }
        public bool IsSuccessful { get; set; }
    }
}
