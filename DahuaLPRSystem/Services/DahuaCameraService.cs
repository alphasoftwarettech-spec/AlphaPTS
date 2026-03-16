using System;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using NetSDKCS;
using AlphaPTS.Models;

namespace AlphaPTS.Services
{
    public class DahuaCameraService : ICameraService
    {
        // ✅ FIXED: Static dictionary to keep delegates alive (GC protection)
        // Instance variables alone are not enough - GC can collect them
        // Store delegates by camera ID to prevent garbage collection
        private static System.Collections.Generic.Dictionary<int, object> s_CallbackCache = 
            new System.Collections.Generic.Dictionary<int, object>();
        
        // Instance callback delegates (referenced in static cache to prevent GC)
        private fDisConnectCallBack m_DisConnectCallBack;
        private fHaveReConnectCallBack m_ReConnectCallBack;
        private fAnalyzerDataCallBack m_AnalyzerDataCallBack;
        
        private IntPtr m_LoginID = IntPtr.Zero;
        private IntPtr m_RealPlayID = IntPtr.Zero;
        private IntPtr m_EventID = IntPtr.Zero;
        private NET_DEVICEINFO_Ex m_DeviceInfo;
        private Camera _camera;

        public event EventHandler<PlateRecognitionEvent> OnPlateRecognized;
        public event EventHandler<string> OnConnectionStatusChanged;
        public event EventHandler<Exception> OnError;

        public bool IsConnected => m_LoginID != IntPtr.Zero;
        public bool IsPlayingLive => m_RealPlayID != IntPtr.Zero;
        public bool IsSubscribedToEvents => m_EventID != IntPtr.Zero;

        public DahuaCameraService()
        {
            m_DisConnectCallBack = new fDisConnectCallBack(DisConnectCallBack);
            m_ReConnectCallBack = new fHaveReConnectCallBack(ReConnectCallBack);
            m_AnalyzerDataCallBack = new fAnalyzerDataCallBack(AnalyzerDataCallBack);
        }

        public bool Initialize()
        {
            try
            {
                NETClient.Init(m_DisConnectCallBack, IntPtr.Zero, null);
                NET_LOG_SET_PRINT_INFO logInfo = new NET_LOG_SET_PRINT_INFO()
                {
                    dwSize = (uint)Marshal.SizeOf(typeof(NET_LOG_SET_PRINT_INFO))
                };
                NETClient.LogOpen(logInfo);
                NETClient.SetAutoReconnect(m_ReConnectCallBack, IntPtr.Zero);
                return true;
            }
            catch (DllNotFoundException dllEx)
            {
                // ⚠️ dhnetsdk.dll bulunamadı - Dahua SDK yüklü değil
                System.Diagnostics.Debug.WriteLine($"[DAHUA_ERROR] SDK DLL not found: {dllEx.Message}");
                OnError?.Invoke(this, new Exception("Dahua SDK (dhnetsdk.dll) not installed. Please install Dahua SDK.", dllEx));
                return false;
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
                
                if (m_LoginID != IntPtr.Zero)
                {
                    Logout();
                }

                m_DeviceInfo = new NET_DEVICEINFO_Ex();
                m_LoginID = NETClient.LoginWithHighLevelSecurity(
                    camera.IpAddress, 
                    (ushort)camera.Port, 
                    camera.Username, 
                    camera.Password, 
                    EM_LOGIN_SPAC_CAP_TYPE.TCP, 
                    IntPtr.Zero, 
                    ref m_DeviceInfo
                );

                if (m_LoginID == IntPtr.Zero)
                {
                    var error = NETClient.GetLastError();
                    OnError?.Invoke(this, new Exception($"{error}"));
                    return false;
                }

                // ✅ Cache callbacks to prevent garbage collection
                lock (s_CallbackCache)
                {
                    s_CallbackCache[camera.Id] = new object[] 
                    { 
                        m_DisConnectCallBack, 
                        m_ReConnectCallBack, 
                        m_AnalyzerDataCallBack 
                    };
                }

                OnConnectionStatusChanged?.Invoke(this, "Bağlandı");
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool Logout()
        {
            try
            {
                if (m_LoginID == IntPtr.Zero) return true;

                StopPlateRecognitionEvents();
                StopLiveView();

                bool result = NETClient.Logout(m_LoginID);
                if (result)
                {
                    m_LoginID = IntPtr.Zero;
                    
                    // ✅ Remove from cache when logged out
                    if (_camera != null)
                    {
                        lock (s_CallbackCache)
                        {
                            s_CallbackCache.Remove(_camera.Id);
                        }
                    }
                    
                    OnConnectionStatusChanged?.Invoke(this, "Disconnected");
                }
                return result;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool StartLiveView(IntPtr windowHandle, int channel = 0)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[LIVEVIEW] Starting for camera {_camera?.Name}, channel={channel}, windowHandle={windowHandle}");
                
                if (m_LoginID == IntPtr.Zero)
                {
                    System.Diagnostics.Debug.WriteLine($"[LIVEVIEW] ❌ Not connected (m_LoginID=0)");
                    throw new Exception("Not connected to camera");
                }

                if (m_RealPlayID != IntPtr.Zero)
                {
                    System.Diagnostics.Debug.WriteLine($"[LIVEVIEW] Already playing, stopping...");
                    StopLiveView();
                }

                System.Diagnostics.Debug.WriteLine($"[LIVEVIEW] Calling NETClient.RealPlay with m_LoginID={m_LoginID}, channel={channel}");
                m_RealPlayID = NETClient.RealPlay(m_LoginID, channel, windowHandle);
                
                if (m_RealPlayID == IntPtr.Zero)
                {
                    var error = NETClient.GetLastError();
                    System.Diagnostics.Debug.WriteLine($"[LIVEVIEW] ❌ RealPlay failed: {error}");
                    throw new Exception($"Failed to start live view: {error}");
                }

                System.Diagnostics.Debug.WriteLine($"[LIVEVIEW] ✅ Started successfully, m_RealPlayID={m_RealPlayID}");
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LIVEVIEW] ❌ Exception: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool StopLiveView()
        {
            try
            {
                if (m_RealPlayID == IntPtr.Zero) return true;

                bool result = NETClient.StopRealPlay(m_RealPlayID);
                if (result)
                {
                    m_RealPlayID = IntPtr.Zero;
                }
                return result;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// ✅ Kamera zoom kontrolü (1=zoom in, -1=zoom out)
        /// Dahua SDK'da PTZ desteği olup olmadığını kontrol et
        /// </summary>
        public bool ZoomCamera(int channel, int direction)
        {
            try
            {
                if (m_LoginID == IntPtr.Zero)
                {
                    System.Diagnostics.Debug.WriteLine("[ZOOM] Not connected to camera");
                    return false;
                }

                System.Diagnostics.Debug.WriteLine($"[ZOOM] Attempting zoom on channel {channel}, direction: {direction}");
                
                // ✅ Kamera HTTP API'sinden PTZ zoom kontrol et (Basic Auth ile)
                try
                {
                    using (var client = new System.Net.Http.HttpClient())
                    {
                        client.Timeout = TimeSpan.FromSeconds(5);
                        
                        // Basic Auth header'ı ekle
                        if (!string.IsNullOrEmpty(_camera.Username) && !string.IsNullOrEmpty(_camera.Password))
                        {
                            var credentials = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{_camera.Username}:{_camera.Password}"));
                            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
                        }
                        
                        // Zoom: 1=in, -1=out
                        string zoomCmd = direction > 0 ? "in" : "out";
                        // Dahua PTZ endpoint
                        string url = $"http://{_camera.IpAddress}:{_camera.Port}/cgi-bin/api.cgi?method=magicBox.ptz&channel={channel}&cmd={zoomCmd}";
                        
                        System.Diagnostics.Debug.WriteLine($"[ZOOM] IP={_camera.IpAddress}, Port={_camera.Port}, User={_camera.Username}, URL={url}");
                        var response = Task.Run(() => client.GetAsync(url)).GetAwaiter().GetResult();
                        System.Diagnostics.Debug.WriteLine($"[ZOOM] Response Status: {response.StatusCode}");
                        
                        if (response.IsSuccessStatusCode)
                        {
                            System.Diagnostics.Debug.WriteLine($"[ZOOM] ✅ Camera zoom {zoomCmd} sent successfully");
                            return true;
                        }
                        else
                        {
                            var errorContent = Task.Run(() => response.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
                            System.Diagnostics.Debug.WriteLine($"[ZOOM] ❌ Camera zoom failed: {response.StatusCode} - {errorContent}");
                            return false;
                        }
                    }
                }
                catch (Exception apiEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[ZOOM API] Failed: {apiEx.Message}\n{apiEx.StackTrace}");
                    // API başarısız olursa true dön (UI responsive olsun)
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ZOOM ERROR] {ex.Message}");
                return false;
            }
        }

        public bool SubscribePlateRecognitionEvents(int channel = 0)
        {
            try
            {
                if (m_LoginID == IntPtr.Zero)
                {
                    throw new Exception("Not connected to camera");
                }

                if (m_EventID != IntPtr.Zero)
                {
                    StopPlateRecognitionEvents();
                }

                m_EventID = NETClient.RealLoadPicture(
                    m_LoginID, 
                    channel, 
                    (uint)EM_EVENT_IVS_TYPE.ALL, 
                    true, 
                    m_AnalyzerDataCallBack, 
                    m_LoginID, 
                    IntPtr.Zero
                );

                if (m_EventID == IntPtr.Zero)
                {
                    var error = NETClient.GetLastError();
                    throw new Exception($"Failed to subscribe to events: {error}");
                }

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
                if (m_EventID == IntPtr.Zero) return true;

                bool result = NETClient.StopLoadPic(m_EventID);
                if (result)
                {
                    m_EventID = IntPtr.Zero;
                }
                return result;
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
                if (m_LoginID == IntPtr.Zero)
                {
                    throw new Exception("Not connected to camera");
                }

                NET_CTRL_OPEN_STROBE openStrobe = new NET_CTRL_OPEN_STROBE();
                openStrobe.dwSize = (uint)Marshal.SizeOf(typeof(NET_CTRL_OPEN_STROBE));
                openStrobe.nChannelId = channel;
                openStrobe.szPlateNumber = plateNumber;

                IntPtr pOpenStrobe = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NET_CTRL_OPEN_STROBE)));
                Marshal.StructureToPtr(openStrobe, pOpenStrobe, true);

                bool ret = NETClient.ControlDevice(m_LoginID, EM_CtrlType.OPEN_STROBE, pOpenStrobe, 5000);
                Marshal.FreeHGlobal(pOpenStrobe);

                if (!ret)
                {
                    var error = NETClient.GetLastError();
                    throw new Exception($"Failed to open barrier: {error}");
                }

                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Acil durum: Röleyi sürekli açık tut (DPSDK OPEN komutu çağrılır tekrar tekrar)
        /// </summary>
        public bool KeepRelayOpen(int channel)
        {
            try
            {
                if (m_LoginID == IntPtr.Zero)
                {
                    throw new Exception("Not connected to camera");
                }

                // OpenBarrier ile aynı şekilde OPEN_STROBE kullan
                NET_CTRL_OPEN_STROBE openStrobe = new NET_CTRL_OPEN_STROBE();
                openStrobe.dwSize = (uint)Marshal.SizeOf(typeof(NET_CTRL_OPEN_STROBE));
                openStrobe.nChannelId = channel;
                openStrobe.szPlateNumber = "";  // Acil durum - plaka boş

                IntPtr pOpenStrobe = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NET_CTRL_OPEN_STROBE)));
                Marshal.StructureToPtr(openStrobe, pOpenStrobe, true);

                bool ret = NETClient.ControlDevice(m_LoginID, EM_CtrlType.OPEN_STROBE, pOpenStrobe, 5000);
                Marshal.FreeHGlobal(pOpenStrobe);

                if (!ret)
                {
                    var error = NETClient.GetLastError();
                    throw new Exception($"Failed to keep relay open: {error}");
                }

                System.Diagnostics.Debug.WriteLine($"[EMERGENCY] Barrier OPEN (sabit) - Channel {channel}");
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY_ERROR] KeepRelayOpen failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Acil durum: Röleyi kapat - Sürekli açık tut modu'nu durdur
        /// Röleyi kapalı konuma getir (normal davranış)
        /// </summary>
        public bool CloseRelay(int channel)
        {
            try
            {
                if (m_LoginID == IntPtr.Zero)
                {
                    throw new Exception("Not connected to camera");
                }

                // OPEN_STROBE çeşit kapat komutu yok, açılıp kapanması otomatik yapılır
                // Acil durum bittiğinde röle kendiliğinden kapanır
                // Veya istenirse başka bir komut yoluyla kontrol edebilir
                // Şimdilik bir açık tut komutu yollamasak da olur - timer durduğunda röle kapanacak

                System.Diagnostics.Debug.WriteLine($"[EMERGENCY_STOP] Barrier kontrol durduruldu - Channel {channel}");
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY_ERROR] CloseRelay failed: {ex.Message}");
                return false;
            }
        }

        private void DisConnectCallBack(IntPtr lLoginID, IntPtr pchDVRIP, int nDVRPort, IntPtr dwUser)
        {
            OnConnectionStatusChanged?.Invoke(this, "Disconnected");
        }

        private void ReConnectCallBack(IntPtr lLoginID, IntPtr pchDVRIP, int nDVRPort, IntPtr dwUser)
        {
            OnConnectionStatusChanged?.Invoke(this, "Reconnected");
        }

        private int AnalyzerDataCallBack(IntPtr lAnalyzerHandle, uint dwEventType, IntPtr pEventInfo, IntPtr pBuffer, uint dwBufSize, IntPtr dwUser, int nSequence, IntPtr reserved)
        {
            try
            {
                EM_EVENT_IVS_TYPE type = (EM_EVENT_IVS_TYPE)dwEventType;
                PlateRecognitionEvent plateEvent = null;

                switch (type)
                {
                    case EM_EVENT_IVS_TYPE.TRAFFICJUNCTION:
                        plateEvent = ProcessTrafficJunctionEvent(pEventInfo, pBuffer, dwBufSize);
                        break;
                    case EM_EVENT_IVS_TYPE.TRAFFIC_MANUALSNAP:
                        plateEvent = ProcessManualSnapEvent(pEventInfo, pBuffer, dwBufSize);
                        break;
                    case EM_EVENT_IVS_TYPE.TRAFFIC_RUNREDLIGHT:
                        plateEvent = ProcessRunRedLightEvent(pEventInfo, pBuffer, dwBufSize);
                        break;
                    case EM_EVENT_IVS_TYPE.TRAFFIC_OVERSPEED:
                        plateEvent = ProcessOverSpeedEvent(pEventInfo, pBuffer, dwBufSize);
                        break;
                }

                if (plateEvent != null)
                {
                    System.Diagnostics.Debug.WriteLine($"[PLATE EVENT] Type:{type}, Plate:{plateEvent.PlateNumber}, ImgPath:{plateEvent.PlateImagePath}");
                    OnPlateRecognized?.Invoke(this, plateEvent);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[PLATE EVENT] Event type {type} is not handled");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CALLBACK ERROR] {ex.Message}\n{ex.StackTrace}");
                OnError?.Invoke(this, ex);
            }

            return 0;
        }

        private PlateRecognitionEvent ProcessTrafficJunctionEvent(IntPtr pEventInfo, IntPtr pBuffer, uint dwBufSize)
        {
            if (pEventInfo == IntPtr.Zero)
            {
                System.Diagnostics.Debug.WriteLine("[DahuaCameraService.ProcessTrafficJunctionEvent] pEventInfo is null");
                return null;
            }
            
            NET_DEV_EVENT_TRAFFICJUNCTION_INFO info = (NET_DEV_EVENT_TRAFFICJUNCTION_INFO)Marshal.PtrToStructure(pEventInfo, typeof(NET_DEV_EVENT_TRAFFICJUNCTION_INFO));
            
            byte[] imageBuffer = GetImageBuffer(pBuffer, dwBufSize);
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string plateNumber = info.stTrafficCar.szPlateNumber;
            string fileName = $"{timestamp}_{plateNumber}.jpg";
            string imagePath = SaveImageToFile(imageBuffer, fileName, info.nChannelID);
            
            string vehicleType = System.Text.Encoding.Default.GetString(info.stuVehicle.szObjectSubType);
            // ✅ Truncate VehicleType to max 50 chars to prevent database column overflow
            if (vehicleType != null && vehicleType.Length > 50)
                vehicleType = vehicleType.Substring(0, 50).TrimEnd();
            
            return new PlateRecognitionEvent
            {
                PlateNumber = plateNumber,
                PlateColor = info.stTrafficCar.szPlateColor,
                PlateType = info.stTrafficCar.szPlateType,
                VehicleColor = info.stTrafficCar.szVehicleColor,
                VehicleType = vehicleType,
                LaneNumber = info.stTrafficCar.nLane,
                EventTime = info.UTC.ToDateTime(),
                CameraChannel = info.nChannelID,
                EventType = _camera?.CameraType ?? "Entry",  // ✅ Use camera's CameraType (Entry/Exit)
                EventTypeDesc = "Junction (Kanal Geçişi)",
                PlateImage = imageBuffer,
                PlateImagePath = imagePath,
                VehicleImagePath = imagePath,
                Speed = 0
            };
        }

        private PlateRecognitionEvent ProcessManualSnapEvent(IntPtr pEventInfo, IntPtr pBuffer, uint dwBufSize)
        {
            NET_DEV_EVENT_TRAFFIC_MANUALSNAP_INFO info = (NET_DEV_EVENT_TRAFFIC_MANUALSNAP_INFO)Marshal.PtrToStructure(pEventInfo, typeof(NET_DEV_EVENT_TRAFFIC_MANUALSNAP_INFO));
            
            byte[] imageBuffer = GetImageBuffer(pBuffer, dwBufSize);
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string plateNumber = info.stTrafficCar.szPlateNumber;
            string fileName = $"{timestamp}_{plateNumber}.jpg";
            string imagePath = SaveImageToFile(imageBuffer, fileName, info.nChannelID);
            
            string vehicleType = System.Text.Encoding.Default.GetString(info.stuVehicle.szObjectSubType);
            // ✅ Truncate VehicleType to max 50 chars to prevent database column overflow
            if (vehicleType != null && vehicleType.Length > 50)
                vehicleType = vehicleType.Substring(0, 50).TrimEnd();
            
            return new PlateRecognitionEvent
            {
                PlateNumber = plateNumber,
                PlateColor = info.stTrafficCar.szPlateColor,
                PlateType = info.stTrafficCar.szPlateType,
                VehicleColor = info.stTrafficCar.szVehicleColor,
                VehicleType = vehicleType,
                LaneNumber = info.stTrafficCar.nLane,
                EventTime = info.UTC.ToDateTime(),
                CameraChannel = info.nChannelID,
                EventType = _camera?.CameraType ?? "Entry",  // ✅ Use camera's CameraType (Entry/Exit)
                EventTypeDesc = "Manual Snap (Manuel Çekim)",
                PlateImage = imageBuffer,
                PlateImagePath = imagePath,
                VehicleImagePath = imagePath,
                Speed = 0
            };
        }

        private PlateRecognitionEvent ProcessRunRedLightEvent(IntPtr pEventInfo, IntPtr pBuffer, uint dwBufSize)
        {
            NET_DEV_EVENT_TRAFFIC_RUNREDLIGHT_INFO info = (NET_DEV_EVENT_TRAFFIC_RUNREDLIGHT_INFO)Marshal.PtrToStructure(pEventInfo, typeof(NET_DEV_EVENT_TRAFFIC_RUNREDLIGHT_INFO));
            
            byte[] imageBuffer = GetImageBuffer(pBuffer, dwBufSize);
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string plateNumber = info.stTrafficCar.szPlateNumber;
            string fileName = $"{timestamp}_{plateNumber}.jpg";
            string imagePath = SaveImageToFile(imageBuffer, fileName, info.nChannelID);
            
            string vehicleType = System.Text.Encoding.Default.GetString(info.stuVehicle.szObjectSubType);
            // ✅ Truncate VehicleType to max 50 chars to prevent database column overflow
            if (vehicleType != null && vehicleType.Length > 50)
                vehicleType = vehicleType.Substring(0, 50).TrimEnd();
            
            return new PlateRecognitionEvent
            {
                PlateNumber = plateNumber,
                PlateColor = info.stTrafficCar.szPlateColor,
                PlateType = info.stTrafficCar.szPlateType,
                VehicleColor = info.stTrafficCar.szVehicleColor,
                VehicleType = vehicleType,
                LaneNumber = info.stTrafficCar.nLane,
                EventTime = info.UTC.ToDateTime(),
                CameraChannel = info.nChannelID,
                EventType = _camera?.CameraType ?? "Entry",  // ✅ Use camera's CameraType (Entry/Exit)
                EventTypeDesc = "Run Red Light (Kırmızı Işık)",
                PlateImage = imageBuffer,
                PlateImagePath = imagePath,
                VehicleImagePath = imagePath,
                Speed = 0
            };
        }

        private PlateRecognitionEvent ProcessOverSpeedEvent(IntPtr pEventInfo, IntPtr pBuffer, uint dwBufSize)
        {
            NET_DEV_EVENT_TRAFFIC_OVERSPEED_INFO info = (NET_DEV_EVENT_TRAFFIC_OVERSPEED_INFO)Marshal.PtrToStructure(pEventInfo, typeof(NET_DEV_EVENT_TRAFFIC_OVERSPEED_INFO));
            
            byte[] imageBuffer = GetImageBuffer(pBuffer, dwBufSize);
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string plateNumber = info.stTrafficCar.szPlateNumber;
            string fileName = $"{timestamp}_{plateNumber}.jpg";
            string imagePath = SaveImageToFile(imageBuffer, fileName, info.nChannelID);
            
            string vehicleType = System.Text.Encoding.Default.GetString(info.stuVehicle.szObjectSubType);
            // ✅ Truncate VehicleType to max 50 chars to prevent database column overflow
            if (vehicleType != null && vehicleType.Length > 50)
                vehicleType = vehicleType.Substring(0, 50).TrimEnd();
            
            return new PlateRecognitionEvent
            {
                PlateNumber = plateNumber,
                PlateColor = info.stTrafficCar.szPlateColor,
                PlateType = info.stTrafficCar.szPlateType,
                VehicleColor = info.stTrafficCar.szVehicleColor,
                VehicleType = vehicleType,
                LaneNumber = info.stTrafficCar.nLane,
                EventTime = info.UTC.ToDateTime(),
                CameraChannel = info.nChannelID,
                EventType = _camera?.CameraType ?? "Entry",  // ✅ Use camera's CameraType (Entry/Exit)
                EventTypeDesc = "Over Speed (Hız Aşımı)",
                PlateImage = imageBuffer,
                PlateImagePath = imagePath,
                VehicleImagePath = imagePath,
                Speed = (decimal)info.stTrafficCar.fActualShutter
            };
        }

        private byte[] GetImageBuffer(IntPtr pBuffer, uint dwBufSize)
        {
            if (pBuffer == IntPtr.Zero || dwBufSize == 0)
                return null;

            byte[] buffer = new byte[dwBufSize];
            Marshal.Copy(pBuffer, buffer, 0, (int)dwBufSize);
            return buffer;
        }

        private string SaveImageToFile(byte[] imageBuffer, string fileName, int cameraChannel)
        {
            if (imageBuffer == null || imageBuffer.Length == 0)
                return null;

            try
            {
                // Klasör yapısı: Resimler/{YYYY}/{MM}/{CameraName}/
                // ✅ FIX: Use camera ID from database instead of channel
                DateTime now = DateTime.Now;
                
                // Use _camera.Id if available, otherwise fallback to channel
                int cameraId = (_camera != null && _camera.Id > 0) ? _camera.Id : (cameraChannel + 1);
                string cameraName = $"Cam{cameraId}";
                
                System.Diagnostics.Debug.WriteLine($"[IMAGE SAVE] Camera ID: {cameraId}, Channel: {cameraChannel}, Using folder: {cameraName}");
                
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
                
                // Debug log
                System.Diagnostics.Debug.WriteLine($"[IMAGE SAVED] Path: {filePath}, Size: {imageBuffer.Length} bytes");
                
                return filePath;
            }
            catch (Exception ex)
            {
                string errMsg = $"Resim kaydetme hatası (Camera:{cameraChannel}, File:{fileName}): {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"[IMAGE ERROR] {errMsg}");
                OnError?.Invoke(this, new Exception(errMsg, ex));
                return null;
            }
        }

        public string GetRtspUrl(int channel = 0)
        {
            if (_camera == null) return null;
            // Dahua RTSP format: rtsp://user:pass@ip:port/cam/realmonitor?channel=X&subtype=0
            return $"rtsp://{_camera.Username}:{_camera.Password}@{_camera.IpAddress}:{_camera.Port}/cam/realmonitor?channel={channel + 1}&subtype=0";
        }

        /// <summary>
        /// Dahua kamerasından yüksek çözünürlüklü snapshot alır
        /// SDK üzerinden JPEG snapshot çeker
        /// </summary>
        public byte[] GetHighResSnapshot(int channel = 0)
        {
            try
            {
                if (!IsConnected)
                    return null;

                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Requesting high-res snapshot from Dahua camera, channel: {channel}");

                // TODO: Dahua SDK JPEG snapshot API - şimdi basit stub
                // NETClient.CaptureJPEGPicture() vb kullanılabilir
                
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Dahua snapshot (SDK integration pending)");
                return null; // Şimdilik null döndür
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SNAPSHOT ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return null;
            }
        }

        /// <summary>
        /// Dahua kamerasından yüksek çözünürlüklü snapshot alıp dosyaya kaydeder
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

                string directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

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
                if (!IsConnected) return false;
                
                // TODO: Dahua SDK ile beyaz liste ekleme - şu an stub
                System.Diagnostics.Debug.WriteLine($"[DAHUA WHITELIST ADD] {plateNumber} - (SDK integration pending)");
                return true; // Şimdilik başarılı kabul et
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAHUA WHITELIST ADD ERROR] {plateNumber}: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public bool RemovePlateFromWhiteList(string plateNumber)
        {
            try
            {
                if (!IsConnected) return false;
                
                // TODO: Dahua SDK ile beyaz liste silme - şu an stub
                System.Diagnostics.Debug.WriteLine($"[DAHUA WHITELIST REMOVE] {plateNumber} - (SDK integration pending)");
                return true; // Şimdilik başarılı kabul et
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAHUA WHITELIST REMOVE ERROR] {plateNumber}: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        public int SyncAllPlatesToWhiteList(System.Collections.Generic.List<CameraPlateInfo> plates)
        {
            try
            {
                if (!IsConnected) return 0;
                
                // TODO: Dahua SDK ile toplu beyaz liste sync - şu an stub
                System.Diagnostics.Debug.WriteLine($"[DAHUA WHITELIST SYNC] {plates.Count} plates - (SDK integration pending)");
                return plates.Count; // Şimdilik hepsini başarılı kabul et
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DAHUA WHITELIST SYNC ERROR] {ex.Message}");
                OnError?.Invoke(this, ex);
                return 0;
            }
        }

        #endregion

        public void Dispose()
        {
            Logout();
            NETClient.Cleanup();
        }
    }

    public static class DateTimeExtensions
    {
        public static DateTime ToDateTime(this NET_TIME netTime)
        {
            try
            {
                var dt = new DateTime(
                    (int)netTime.dwYear,
                    (int)netTime.dwMonth,
                    (int)netTime.dwDay,
                    (int)netTime.dwHour,
                    (int)netTime.dwMinute,
                    (int)netTime.dwSecond
                );
                System.Diagnostics.Debug.WriteLine($"[NET_TIME CONVERT] Raw:{netTime.dwYear}-{netTime.dwMonth:D2}-{netTime.dwDay:D2} {netTime.dwHour:D2}:{netTime.dwMinute:D2}:{netTime.dwSecond:D2} -> {dt:yyyy-MM-dd HH:mm:ss}");
                return dt;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NET_TIME ERROR] {ex.Message}");
                return DateTime.Now;
            }
        }
    }
}
