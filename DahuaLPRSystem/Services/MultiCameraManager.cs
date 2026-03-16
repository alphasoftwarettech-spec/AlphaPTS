using System;
using System.Collections.Generic;
using System.Linq;
using AlphaPTS.Models;
using AlphaPTS.Data;

namespace AlphaPTS.Services
{
    public class MultiCameraManager : IDisposable
    {
        private readonly CameraRepository _cameraRepository;
        private readonly AccessLogRepository _accessLogRepository;
        private readonly Dictionary<int, ICameraService> _cameraServices = new Dictionary<int, ICameraService>();
        private readonly AccessControlService _accessControlService;
        private readonly CameraPerformanceOptimizer _performanceOptimizer = new CameraPerformanceOptimizer();
        private readonly RssCameraEventListener _rssCameraEventListener;
        private readonly Dictionary<string, Camera> _rssCamerasByIp = new Dictionary<string, Camera>();
        
        // Acil Durum Modu
        private bool _emergencyModeActive = false;
        private System.Threading.Timer _emergencyModeTimer;

        public event EventHandler<CameraStatusChangedEventArgs> OnCameraStatusChanged;
        public event EventHandler<PlateRecognitionEvent> OnPlateRecognized;
        public event EventHandler<AccessDecision> OnAccessDecision;
        public event EventHandler<UnknownVehicle> OnUnknownVehicleDetected;
        public event EventHandler<string> OnEmergencyModeChanged;

        public MultiCameraManager(
            CameraRepository cameraRepository,
            AccessLogRepository accessLogRepository,
            PlateRepository plateRepository,
            QuotaRepository quotaRepository,
            UnknownVehicleRepository unknownVehicleRepository = null)
        {
            _cameraRepository = cameraRepository;
            _accessLogRepository = accessLogRepository;
            
            var tempCameraService = new DahuaCameraService();
            _accessControlService = new AccessControlService(
                plateRepository,
                accessLogRepository,
                quotaRepository,
                tempCameraService,
                cameraRepository,
                unknownVehicleRepository
            );

            if (_accessControlService != null)
            {
                _accessControlService.OnUnknownVehicleDetected += (sender, unknownVehicle) =>
                {
                    OnUnknownVehicleDetected?.Invoke(this, unknownVehicle);
                };
            }

            // RssCamera Event Listener başlat (HTTP Push için port 8888)
            _rssCameraEventListener = new RssCameraEventListener(8888);
            _rssCameraEventListener.OnPlateRecognized += RssCameraEventListener_OnPlateRecognized;
            _rssCameraEventListener.Start();
            System.Diagnostics.Debug.WriteLine("[MULTI-CAMERA] RssCameraEventListener started on port 8888");
        }

        private void RssCameraEventListener_OnPlateRecognized(object sender, PlateRecognitionEvent plateEvent)
        {
            try
            {
                // Kaynak IP'ye göre kamera bul
                var sourceIp = plateEvent.EventTypeDesc?.Contains("(") == true 
                    ? plateEvent.EventTypeDesc.Split('(').Last().TrimEnd(')') 
                    : null;
                
                Camera camera = null;
                if (!string.IsNullOrEmpty(sourceIp) && _rssCamerasByIp.TryGetValue(sourceIp, out camera))
                {
                    // CameraChannel zaten RssCameraEventListener tarafından doğru şekilde set edilmiş
                    // Eğer 0 ise, kameraya ait channel'ı kullan
                    if (plateEvent.CameraChannel <= 0)
                    {
                        plateEvent.CameraChannel = camera.Channel > 0 ? camera.Channel : camera.Id;
                        System.Diagnostics.Debug.WriteLine($"[RSSCAMERA HTTP PUSH] CameraChannel was 0, set from DB: {plateEvent.CameraChannel}");
                    }
                    
                    // Kamera type'ını event'e ekle (Giriş/Çıkış)
                    plateEvent.EventType = camera.CameraType ?? "Entry"; // Default: Giriş
                }
                else if (plateEvent.CameraChannel <= 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[RSSCAMERA HTTP PUSH WARNING] Camera not found for IP {sourceIp}, Channel is {plateEvent.CameraChannel}");
                }
                
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA HTTP PUSH] Plate: {plateEvent.PlateNumber}, Camera: {camera?.Name ?? "Unknown"}, Channel: {plateEvent.CameraChannel}, Type: {plateEvent.EventType}");
                
                OnPlateRecognized?.Invoke(this, plateEvent);
                
                try
                {
                    string logPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plate_process.log");
                    System.IO.File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] RSSCAMERA BEFORE ProcessPlate: {plateEvent.PlateNumber}, Channel={plateEvent.CameraChannel}\n");
                }
                catch { }
                
                var decision = _accessControlService.ProcessPlateRecognition(plateEvent);
                
                // Lisans kontrolü ve bariyer açma
                var license = AlphaPTS.License.LicenseManager.CheckLicenseFromRegistry();
                
                System.Diagnostics.Debug.WriteLine($"[BARRIER DECISION] OpenBarrier={decision.OpenBarrier}, License={license != null}, Camera={camera != null}, ServiceRegistered={camera != null && _cameraServices.ContainsKey(camera.Id)}, Plate={plateEvent.PlateNumber}");
                
                if (decision.OpenBarrier && license != null && camera != null && _cameraServices.ContainsKey(camera.Id))
                {
                    var cameraService = _cameraServices[camera.Id];
                    int barrierChannel = plateEvent.CameraChannel > 0 ? plateEvent.CameraChannel : camera.Id;
                    
                    System.Diagnostics.Debug.WriteLine($"[BARRIER OPEN ATTEMPT] CameraId={camera.Id}, CameraChannel={plateEvent.CameraChannel}, BarrierChannel={barrierChannel}, Plate={plateEvent.PlateNumber}");
                    
                    bool barrierResult = cameraService.OpenBarrier(barrierChannel, plateEvent.PlateNumber);
                    
                    System.Diagnostics.Debug.WriteLine($"[BARRIER RESULT] {(barrierResult ? "✓ SUCCESS" : "✗ FAILED")} - CameraId={camera.Id}, BarrierChannel={barrierChannel}, Plate={plateEvent.PlateNumber}");
                }
                else if (!decision.OpenBarrier)
                {
                    System.Diagnostics.Debug.WriteLine($"[BARRIER NOT OPENED] Decision=OpenBarrier:false, Reason={decision.Reason}");
                }
                
                OnAccessDecision?.Invoke(this, decision);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RSSCAMERA HTTP PUSH ERROR] {ex.Message}");
                try
                {
                    string logPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plate_process.log");
                    System.IO.File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] RSSCAMERA ERROR: {ex.Message}\n{ex.StackTrace}\n\n");
                }
                catch { }
            }
        }

        public void InitializeAllCameras()
        {
            var cameras = _cameraRepository.GetActive();
            
            foreach (var camera in cameras)
            {
                ConnectCamera(camera);
            }
        }

        public bool ConnectCamera(Camera camera)
        {
            try
            {
                if (_cameraServices.ContainsKey(camera.Id))
                {
                    DisconnectCamera(camera.Id);
                }

                // Brand'e göre uygun servisi oluştur
                ICameraService service;
                if (camera.Brand?.Equals("RssCamera", StringComparison.OrdinalIgnoreCase) == true)
                {
                    System.Diagnostics.Debug.WriteLine($"[CAMERA] Creating RssCameraSdkCameraService for {camera.Name}");
                    service = new RssCameraSdkCameraService();
                    
                    // RssCamera kamerayı IP'ye göre kaydet (HTTP Push için)
                    if (!string.IsNullOrEmpty(camera.IpAddress))
                    {
                        _rssCamerasByIp[camera.IpAddress] = camera;
                        _rssCameraEventListener?.RegisterCamera(camera.IpAddress, null, camera);
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[CAMERA] Creating DahuaCameraService for {camera.Name}");
                    service = new DahuaCameraService();
                }
                service.Initialize();

                service.OnPlateRecognized += (sender, plateEvent) =>
                {
                    try
                    {
                        // CameraChannel sadece set edilmemişse ekle (0 veya default)
                        if (plateEvent.CameraChannel <= 0)
                        {
                            plateEvent.CameraChannel = camera.Channel > 0 ? camera.Channel : camera.Id;
                            System.Diagnostics.Debug.WriteLine($"[DAHUA EVENT] CameraChannel set from DB: {plateEvent.CameraChannel}");
                        }
                        
                        OnPlateRecognized?.Invoke(this, plateEvent);
                        
                        try
                        {
                            string logPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plate_process.log");
                            System.IO.File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] DAHUA BEFORE ProcessPlate: {plateEvent.PlateNumber}, Channel={plateEvent.CameraChannel}\n");
                        }
                        catch { }
                        
                        var decision = _accessControlService.ProcessPlateRecognition(plateEvent);
                        
                        // ✅ Lisans yoksa kapı açılmaz
                        var license = AlphaPTS.License.LicenseManager.CheckLicenseFromRegistry();
                        if (decision.OpenBarrier && license != null && _cameraServices.ContainsKey(camera.Id))
                        {
                            var cameraService = _cameraServices[camera.Id];
                            int barrierChannel = plateEvent.CameraChannel > 0 ? plateEvent.CameraChannel : camera.Id;
                            cameraService.OpenBarrier(barrierChannel, plateEvent.PlateNumber);
                            System.Diagnostics.Debug.WriteLine($"[DAHUA BARRIER] Channel={barrierChannel}, Plate={plateEvent.PlateNumber}");
                        }
                        
                        OnAccessDecision?.Invoke(this, decision);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[DAHUA PLATE ERROR] {ex.Message}");
                        try
                        {
                            string logPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plate_process.log");
                            System.IO.File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] DAHUA ERROR: {ex.Message}\n{ex.StackTrace}\n\n");
                        }
                        catch { }
                    }
                };

                service.OnConnectionStatusChanged += (sender, status) =>
                {
                    OnCameraStatusChanged?.Invoke(this, new CameraStatusChangedEventArgs
                    {
                        CameraId = camera.Id,
                        CameraName = camera.Name,
                        Status = status,
                        Timestamp = DateTime.Now
                    });
                };

                service.OnError += (sender, error) =>
                {
                    OnCameraStatusChanged?.Invoke(this, new CameraStatusChangedEventArgs
                    {
                        CameraId = camera.Id,
                        CameraName = camera.Name,
                        Status = $"Error: {error.Message}",
                        Timestamp = DateTime.Now
                    });
                };

                if (service.Login(camera))
                {
                    _cameraServices[camera.Id] = service;
                    _cameraRepository.UpdateConnectionStatus(camera.Id, true);
                    _performanceOptimizer.RegisterIPUsage(camera.IpAddress);
                    
                    // RssCamera için: Event polling zaten RssCameraSdkCameraService içinde yapılıyor
                    // HTTP push listener gerekirse ayrıca başlatılabilir
                    
                    OnCameraStatusChanged?.Invoke(this, new CameraStatusChangedEventArgs
                    {
                        CameraId = camera.Id,
                        CameraName = camera.Name,
                        Status = "Connected",
                        Timestamp = DateTime.Now
                    });

                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                OnCameraStatusChanged?.Invoke(this, new CameraStatusChangedEventArgs
                {
                    CameraId = camera.Id,
                    CameraName = camera.Name,
                    Status = $"Failed: {ex.Message}",
                    Timestamp = DateTime.Now
                });
                
                return false;
            }
        }

        public bool StartCameraLiveView(int cameraId, IntPtr windowHandle)
        {
            if (!_cameraServices.ContainsKey(cameraId))
                return false;

            var service = _cameraServices[cameraId];
            var camera = _cameraRepository.GetById(cameraId);
            
            if (camera == null)
                return false;

            return service.StartLiveView(windowHandle, camera.Channel);
        }

        public bool SubscribeCameraPlateEvents(int cameraId)
        {
            if (!_cameraServices.ContainsKey(cameraId))
                return false;

            var service = _cameraServices[cameraId];
            var camera = _cameraRepository.GetById(cameraId);
            
            if (camera == null)
                return false;

            return service.SubscribePlateRecognitionEvents(camera.Channel);
        }

        public bool DisconnectCamera(int cameraId)
        {
            if (!_cameraServices.ContainsKey(cameraId))
                return false;

            try
            {
                var camera = _cameraRepository.GetById(cameraId);
                var service = _cameraServices[cameraId];
                service.Dispose();
                _cameraServices.Remove(cameraId);
                _cameraRepository.UpdateConnectionStatus(cameraId, false);
                
                if (camera != null)
                {
                    _performanceOptimizer.UnregisterIPUsage(camera.IpAddress);
                    
                    // RssCamera kamerayı listeden kaldır
                    if (camera.Brand?.Equals("RssCamera", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        _rssCamerasByIp.Remove(camera.IpAddress);
                        _rssCameraEventListener?.UnregisterCamera(camera.IpAddress);
                    }
                }

                OnCameraStatusChanged?.Invoke(this, new CameraStatusChangedEventArgs
                {
                    CameraId = cameraId,
                    Status = "Disconnected",
                    Timestamp = DateTime.Now
                });

                return true;
            }
            catch
            {
                return false;
            }
        }

        public void DisconnectAllCameras()
        {
            var cameraIds = _cameraServices.Keys.ToList();
            foreach (var id in cameraIds)
            {
                DisconnectCamera(id);
            }
        }

        public bool IsCameraConnected(int cameraId)
        {
            return _cameraServices.ContainsKey(cameraId) && 
                   _cameraServices[cameraId].IsConnected;
        }

        public Dictionary<int, bool> GetCameraStatuses()
        {
            var statuses = new Dictionary<int, bool>();
            var cameras = _cameraRepository.GetAll();

            foreach (var camera in cameras)
            {
                statuses[camera.Id] = IsCameraConnected(camera.Id);
            }

            return statuses;
        }

        public string GetPerformanceReport()
        {
            return _performanceOptimizer.GetPerformanceReport();
        }

        public bool ManualTriggerBarrier(int cameraChannel)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[MANUAL TRIGGER] ★★★ Channel: {cameraChannel} ★★★");
                
                var camera = _cameraRepository.GetActive().FirstOrDefault(c => c.Channel == cameraChannel);
                
                if (camera == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[MANUAL TRIGGER] ✗ Kamera bulunamadı - Channel: {cameraChannel}");
                    return false;
                }
                
                System.Diagnostics.Debug.WriteLine($"[MANUAL TRIGGER] ✓ Kamera bulundu: {camera.Name}, Brand: {camera.Brand}");
                
                if (!_cameraServices.ContainsKey(camera.Id))
                {
                    System.Diagnostics.Debug.WriteLine($"[MANUAL TRIGGER] ✗ Service kayıtlı değil - CameraId: {camera.Id}");
                    return false;
                }
                
                var service = _cameraServices[camera.Id];
                System.Diagnostics.Debug.WriteLine($"[MANUAL TRIGGER] ✓ Service bulundu: {service.GetType().Name}");
                
                // Kamera markanına göre tetik gönder
                bool result = service.OpenBarrier(cameraChannel, camera.Name);
                
                if (result)
                {
                    System.Diagnostics.Debug.WriteLine($"[MANUAL TRIGGER] ✓✓✓ BAŞARILI - Camera: {camera.Name} ({camera.Brand}), Channel: {cameraChannel}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[MANUAL TRIGGER] ✗✗✗ BAŞARISIZ - Camera: {camera.Name} ({camera.Brand}), Channel: {cameraChannel}");
                }
                
                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MANUAL TRIGGER ERROR] {ex.Message}\n{ex.StackTrace}");
                return false;
            }
        }

        public List<Camera> GetConnectedCameras()
        {
            var connectedCameras = new List<Camera>();
            foreach (var kvp in _cameraServices)
            {
                if (kvp.Value.IsConnected)
                {
                    var camera = _cameraRepository.GetById(kvp.Key);
                    if (camera != null)
                    {
                        connectedCameras.Add(camera);
                    }
                }
            }
            return connectedCameras;
        }

        public bool TriggerBarrier(int cameraChannel)
        {
            return ManualTriggerBarrier(cameraChannel);
        }

        /// <summary>
        /// Acil Durum: Röleyi açık tut (DPSDK OPEN komutu - 0)
        /// </summary>
        public bool KeepBarrierOpenEmergency(int cameraChannel)
        {
            try
            {
                var camera = _cameraRepository.GetAll().FirstOrDefault(c => c.Channel == cameraChannel);
                if (camera != null && _cameraServices.ContainsKey(camera.Id))
                {
                    var service = _cameraServices[camera.Id];
                    
                    // Acil durum modunda - tetik açık kalsın (momentary=false, continuous)
                    if (service is RssCameraSdkCameraService rssService)
                    {
                        rssService.OpenBarrier(cameraChannel, camera.Name, momentary: false);
                    }
                    else
                    {
                        // Diğer kameralar için KeepRelayOpen kullan
                        service.KeepRelayOpen(cameraChannel);
                    }
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Acil Durum: Röleyi kapat
        /// </summary>
        public bool CloseBarrierEmergency(int cameraChannel)
        {
            try
            {
                var camera = _cameraRepository.GetAll().FirstOrDefault(c => c.Channel == cameraChannel);
                if (camera != null && _cameraServices.ContainsKey(camera.Id))
                {
                    var service = _cameraServices[camera.Id];
                    
                    // RssCamera için özel handling - relay kapat
                    if (service is RssCameraSdkCameraService rssService)
                    {
                        rssService.CloseRelay(cameraChannel);
                        System.Diagnostics.Debug.WriteLine($"[EMERGENCY CLOSE] RssCamera barrier closed - Channel:{cameraChannel}");
                    }
                    else
                    {
                        service.CloseRelay(cameraChannel);
                    }
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY CLOSE ERROR] {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// ACİL DURUM: Tüm Bariyerleri Açık Tut (sürekli)
        /// </summary>
        public bool ActivateEmergencyMode()
        {
            try
            {
                _emergencyModeActive = true;
                System.Diagnostics.Debug.WriteLine("[EMERGENCY] Mode ACTIVATED - All barriers will remain OPEN");
                
                // Tüm kameraların bariyerlerini aç
                var allCameras = _cameraRepository.GetAll().Where(c => c.IsActive).ToList();
                int successCount = 0;

                foreach (var camera in allCameras)
                {
                    if (_cameraServices.ContainsKey(camera.Id))
                    {
                        try
                        {
                            // Use OpenBarrier with momentary=false (continuous mode - tetik açık kalsın)
                            var service = _cameraServices[camera.Id];
                            if (service is RssCameraSdkCameraService rssService)
                            {
                                rssService.OpenBarrier(camera.Channel, camera.Name, momentary: false);
                            }
                            else
                            {
                                service.KeepRelayOpen(camera.Channel);
                            }
                            successCount++;
                            System.Diagnostics.Debug.WriteLine($"[EMERGENCY] Barrier OPEN (Continuous) - Camera: {camera.Name} (Channel:{camera.Channel})");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[EMERGENCY] Failed to open {camera.Name}: {ex.Message}");
                        }
                    }
                }

                // Timer başlat - her 5 saniyede bir tüm bariyerleri açık tut
                if (_emergencyModeTimer != null)
                {
                    _emergencyModeTimer.Dispose();
                }

                _emergencyModeTimer = new System.Threading.Timer(
                    state => KeepAllBarriersOpen(),
                    null,
                    TimeSpan.FromSeconds(0),
                    TimeSpan.FromSeconds(5)
                );

                OnEmergencyModeChanged?.Invoke(this, $"✓ ACİL DURUM BAŞLATILDI - {successCount}/{allCameras.Count} bariyeri açıldı");
                return successCount > 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY ERROR] {ex.Message}");
                OnEmergencyModeChanged?.Invoke(this, $"✗ Hata: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// ACİL DURUM: Kapat - Tüm Bariyerleri Kapat
        /// </summary>
        public bool DeactivateEmergencyMode()
        {
            try
            {
                _emergencyModeActive = false;
                System.Diagnostics.Debug.WriteLine("[EMERGENCY] Mode DEACTIVATED - Closing all barriers");

                // Timer'ı durdur
                if (_emergencyModeTimer != null)
                {
                    _emergencyModeTimer.Dispose();
                    _emergencyModeTimer = null;
                }

                // Tüm kameraların bariyerlerini kapat
                var allCameras = _cameraRepository.GetAll().Where(c => c.IsActive).ToList();
                int successCount = 0;

                foreach (var camera in allCameras)
                {
                    if (_cameraServices.ContainsKey(camera.Id))
                    {
                        try
                        {
                            _cameraServices[camera.Id].CloseRelay(camera.Channel);
                            successCount++;
                            System.Diagnostics.Debug.WriteLine($"[EMERGENCY] Barrier CLOSED - Camera: {camera.Name} (Channel:{camera.Channel})");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[EMERGENCY] Failed to close {camera.Name}: {ex.Message}");
                        }
                    }
                }

                OnEmergencyModeChanged?.Invoke(this, $"✓ ACİL DURUM KAPATıLDı - {successCount}/{allCameras.Count} bariyeri kapatıldı");
                return successCount > 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY ERROR] {ex.Message}");
                OnEmergencyModeChanged?.Invoke(this, $"✗ Hata: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Acil durum: Tüm bariyerleri açık tut (interval callback)
        /// </summary>
        private void KeepAllBarriersOpen()
        {
            if (!_emergencyModeActive)
                return;

            try
            {
                var allCameras = _cameraRepository.GetAll().Where(c => c.IsActive).ToList();
                foreach (var camera in allCameras)
                {
                    if (_cameraServices.ContainsKey(camera.Id))
                    {
                        try
                        {
                            var service = _cameraServices[camera.Id];
                            // Acil durum - tetik açık kalsın (continuous mode)
                            if (service is RssCameraSdkCameraService rssService)
                            {
                                rssService.OpenBarrier(camera.Channel, camera.Name, momentary: false);
                            }
                            else
                            {
                                service.KeepRelayOpen(camera.Channel);
                            }
                        }
                        catch (ObjectDisposedException)
                        {
                            // Relay service disposed during emergency mode
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY MODE] Relay control failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Acil Durum Aktif mi?
        /// </summary>
        public bool IsEmergencyModeActive => _emergencyModeActive;

        /// <summary>
        /// Kameradan yüksek çözünürlüklü fotoğraf alır
        /// </summary>
        public byte[] GetHighResSnapshot(int cameraId, int channel = 0)
        {
            try
            {
                if (_cameraServices.ContainsKey(cameraId))
                {
                    var service = _cameraServices[cameraId];
                    System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Getting from camera ID: {cameraId}");
                    return service.GetHighResSnapshot(channel);
                }
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT ERROR] {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Kameradan fotoğraf alıp dosyaya kaydeder
        /// </summary>
        public bool SaveHighResSnapshot(int cameraId, string filePath, int channel = 0)
        {
            try
            {
                if (_cameraServices.ContainsKey(cameraId))
                {
                    var service = _cameraServices[cameraId];
                    System.Diagnostics.Debug.WriteLine($"[SNAPSHOT SAVE] Saving from camera ID: {cameraId} to: {filePath}");
                    return service.SaveHighResSnapshot(filePath, channel);
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT SAVE ERROR] {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Tüm aktif kameralardan snapshot alır
        /// </summary>
        public Dictionary<int, byte[]> GetHighResSnapshotFromAllCameras(int channel = 0)
        {
            var results = new Dictionary<int, byte[]>();
            try
            {
                var allCameras = _cameraRepository.GetAll().Where(c => c.IsActive).ToList();
                foreach (var camera in allCameras)
                {
                    if (_cameraServices.ContainsKey(camera.Id))
                    {
                        try
                        {
                            var imageData = _cameraServices[camera.Id].GetHighResSnapshot(channel);
                            if (imageData != null && imageData.Length > 0)
                            {
                                results.Add(camera.Id, imageData);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Failed to get snapshot from camera {camera.Id}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT ALL] Failed to enumerate cameras: {ex.Message}");
            }
            return results;
        }
        
        /// <summary>
        /// ✅ Kamera zoom kontrolü (1=zoom in, -1=zoom out)
        /// </summary>
        public bool ZoomCamera(int cameraId, int direction)
        {
            try
            {
                if (!_cameraServices.ContainsKey(cameraId))
                {
                    System.Diagnostics.Debug.WriteLine($"[ZOOM] Camera service not found for {cameraId}");
                    return false;
                }

                var service = _cameraServices[cameraId];
                var camera = _cameraRepository.GetById(cameraId);

                if (camera == null)
                    return false;

                System.Diagnostics.Debug.WriteLine($"[ZOOM] Zooming camera {cameraId}, direction: {direction}");
                
                // Dahua SDK'da zoom kontrolü
                bool result = service.ZoomCamera(camera.Channel, direction);
                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ZOOM ERROR] {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Brand'e göre uygun kamera servisini oluşturur
        /// </summary>
        private ICameraService CreateCameraService(string brand)
        {
            if (string.IsNullOrEmpty(brand))
                brand = "Dahua"; // Varsayılan

            switch (brand.ToLower())
            {
                case "rsscamera":
                    System.Diagnostics.Debug.WriteLine("[CAMERA] Creating RssCameraSdkCameraService");
                    return new RssCameraSdkCameraService();
                
                case "dahua":
                default:
                    System.Diagnostics.Debug.WriteLine("[CAMERA] Creating DahuaCameraService");
                    return new DahuaCameraService();
            }
        }

        #region Beyaz Liste Senkronizasyonu

        /// <summary>
        /// Tek bir plakayı tüm bağlı kameralara ekler
        /// </summary>
        public void AddPlateToAllCameras(string plateNumber, string ownerName = "")
        {
            System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC] Adding plate {plateNumber} to all cameras...");
            
            foreach (var kvp in _cameraServices)
            {
                try
                {
                    var success = kvp.Value.AddPlateToWhiteList(plateNumber, ownerName);
                    var camera = _cameraRepository.GetById(kvp.Key);
                    System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC] {camera?.Name ?? kvp.Key.ToString()}: {(success ? "OK" : "FAILED")}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC ERROR] Camera {kvp.Key}: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Tek bir plakayı tüm bağlı kameralardan siler
        /// </summary>
        public void RemovePlateFromAllCameras(string plateNumber)
        {
            System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC] Removing plate {plateNumber} from all cameras...");
            
            foreach (var kvp in _cameraServices)
            {
                try
                {
                    var success = kvp.Value.RemovePlateFromWhiteList(plateNumber);
                    var camera = _cameraRepository.GetById(kvp.Key);
                    System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC] {camera?.Name ?? kvp.Key.ToString()}: {(success ? "OK" : "FAILED")}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC ERROR] Camera {kvp.Key}: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Tüm plakaları tüm bağlı kameralara senkronize eder
        /// </summary>
        public Dictionary<int, int> SyncAllPlatesToAllCameras(System.Collections.Generic.List<CameraPlateInfo> plates)
        {
            var results = new Dictionary<int, int>();
            
            System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC] Starting full sync of {plates.Count} plates to {_cameraServices.Count} cameras...");
            
            foreach (var kvp in _cameraServices)
            {
                try
                {
                    var successCount = kvp.Value.SyncAllPlatesToWhiteList(plates);
                    results[kvp.Key] = successCount;
                    
                    var camera = _cameraRepository.GetById(kvp.Key);
                    System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC] {camera?.Name ?? kvp.Key.ToString()}: {successCount}/{plates.Count} plates synced");
                }
                catch (Exception ex)
                {
                    results[kvp.Key] = 0;
                    System.Diagnostics.Debug.WriteLine($"[WHITELIST SYNC ERROR] Camera {kvp.Key}: {ex.Message}");
                }
            }
            
            return results;
        }

        #endregion

        public void Dispose()
        {
            // Acil durum modu kapat
            if (_emergencyModeActive)
            {
                DeactivateEmergencyMode();
            }

            // Timer'ı temizle
            _emergencyModeTimer?.Dispose();

            DisconnectAllCameras();
            
            // RssCameraEventListener'ı durdur
            _rssCameraEventListener?.Stop();
            _rssCameraEventListener?.Dispose();
            _rssCamerasByIp.Clear();
        }
    }

    public class CameraStatusChangedEventArgs : EventArgs
    {
        public int CameraId { get; set; }
        public string CameraName { get; set; }
        public string Status { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
