using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Core.Infrastructure.Events;
using AlphaPTS.Models;
using AlphaPTS.Services;
using AlphaPTS.Data;

namespace AlphaPTS.UI.Services
{
    /// <summary>
    /// Manages camera streaming, connections, and live view
    /// Extracted from MainFormV2 for better separation of concerns
    /// </summary>
    public class CameraStreamingService : IDisposable
    {
        private readonly ILogger _logger;
        private readonly IEventBus _eventBus;
        private readonly CameraRepository _cameraRepository;
        private readonly MultiCameraManager _multiCameraManager;
        
        private readonly Dictionary<int, RTSPStreamViewer> _rtspViewers = new Dictionary<int, RTSPStreamViewer>();
        private readonly Dictionary<int, PictureBox> _cameraPictureBoxes = new Dictionary<int, PictureBox>();
        private readonly HashSet<int> _loadedCameraIds = new HashSet<int>();
        
        public event EventHandler<CameraStatusChangedEvent> OnCameraStatusChanged;
        public event EventHandler<StreamStatusChangedEvent> OnStreamStatusChanged;
        
        public CameraStreamingService(
            CameraRepository cameraRepository,
            MultiCameraManager multiCameraManager,
            ILogger logger = null,
            IEventBus eventBus = null)
        {
            _cameraRepository = cameraRepository ?? throw new ArgumentNullException(nameof(cameraRepository));
            _multiCameraManager = multiCameraManager ?? throw new ArgumentNullException(nameof(multiCameraManager));
            _logger = logger;
            _eventBus = eventBus;
        }
        
        /// <summary>
        /// Register a PictureBox for a camera
        /// </summary>
        public void RegisterCameraPictureBox(int cameraId, PictureBox pictureBox)
        {
            _cameraPictureBoxes[cameraId] = pictureBox;
            _logger?.Debug($"[STREAMING] Registered PictureBox for camera {cameraId}");
        }
        
        /// <summary>
        /// Get the maximum number of cameras allowed by license
        /// </summary>
        public int GetLicensedCameraCount()
        {
            var license = AlphaPTS.License.LicenseManager.CheckLicenseFromRegistry();
            return license?.maxCameras ?? 0;
        }
        
        /// <summary>
        /// Get active cameras from database (limited by license)
        /// </summary>
        public List<Camera> GetActiveCameras()
        {
            var licensedCount = GetLicensedCameraCount();
            if (licensedCount == 0)
            {
                _logger?.Warning("[STREAMING] No valid license found");
                return new List<Camera>();
            }
            
            var allCameras = _cameraRepository.GetActive();
            var result = new List<Camera>();
            
            for (int i = 0; i < Math.Min(allCameras.Count, licensedCount); i++)
            {
                result.Add(allCameras[i]);
            }
            
            _logger?.Info($"[STREAMING] License allows {licensedCount} cameras. Loaded {result.Count}");
            return result;
        }
        
        /// <summary>
        /// Connect to a camera and start streaming
        /// </summary>
        public bool ConnectCamera(Camera camera)
        {
            if (camera == null) return false;
            
            _logger?.Debug($"[STREAMING] Connecting camera {camera.Id} ({camera.Name})...");
            
            bool connected = _multiCameraManager.ConnectCamera(camera);
            
            if (connected)
            {
                _loadedCameraIds.Add(camera.Id);
                
                var statusEvent = new CameraStatusChangedEvent(camera.Id, CameraConnectionStatus.Connected)
                {
                    CameraName = camera.Name
                };
                
                OnCameraStatusChanged?.Invoke(this, statusEvent);
                _eventBus?.Publish(statusEvent);
                
                _logger?.Info($"[STREAMING] ✅ Camera {camera.Id} connected");
            }
            else
            {
                var statusEvent = new CameraStatusChangedEvent(camera.Id, CameraConnectionStatus.Error)
                {
                    CameraName = camera.Name,
                    StatusMessage = "Connection failed"
                };
                
                OnCameraStatusChanged?.Invoke(this, statusEvent);
                _eventBus?.Publish(statusEvent);
                
                _logger?.Error($"[STREAMING] ❌ Camera {camera.Id} connection failed");
            }
            
            return connected;
        }
        
        /// <summary>
        /// ✅ IMPROVED: Start RssCamera stream (iyileştirilmiş RTSP)
        /// SDK Callback altyapısı hazırlandı
        /// </summary>
        public bool StartRssCameraStream(Camera camera)
        {
            if (camera == null || !_cameraPictureBoxes.ContainsKey(camera.Id))
            {
                _logger?.Warning($"[STREAMING] Cannot start stream - camera or PictureBox not found");
                return false;
            }
            
            return StartRssCameraStreamRTSP(camera);
        }

        /// <summary>
        /// ✅ RTSP Fallback (mevcut çalışan method)
        /// </summary>
        private bool StartRssCameraStreamRTSP(Camera camera)
        {
            try
            {
                int channel = camera.Channel == 0 ? 1 : camera.Channel;
                string rtspUrl = $"rtsp://{camera.Username}:{camera.Password}@{camera.IpAddress}:554/rtsp/streaming?channel={channel}";
                
                _logger?.Debug($"[STREAMING] Starting RTSP: {camera.Name} @ {camera.IpAddress}");
                
                var pictureBox = _cameraPictureBoxes[camera.Id];
                var viewer = new RTSPStreamViewer(pictureBox);
                
                viewer.OnError += (s, ex) => 
                {
                    _logger?.Error($"[STREAMING] Stream error for camera {camera.Id}", ex);
                    
                    var statusEvent = new StreamStatusChangedEvent
                    {
                        CameraId = camera.Id,
                        IsStreaming = false,
                        ErrorMessage = ex.Message
                    };
                    OnStreamStatusChanged?.Invoke(this, statusEvent);
                };
                
                viewer.OnLog += (s, msg) => _logger?.Debug(msg);
                
                viewer.StartStream(rtspUrl);
                _rtspViewers[camera.Id] = viewer;
                
                var streamEvent = new StreamStatusChangedEvent
                {
                    CameraId = camera.Id,
                    IsStreaming = true,
                    StreamUrl = rtspUrl
                };
                OnStreamStatusChanged?.Invoke(this, streamEvent);
                
                _logger?.Info($"[STREAMING] ✅ RTSP stream started for camera {camera.Id}");
                return true;
            }
            catch (Exception ex)
            {
                _logger?.Error($"[STREAMING] RTSP fallback failed for camera {camera.Id}", ex);
                return false;
            }
        }
        
        /// <summary>
        /// Start live view for Dahua camera
        /// </summary>
        public bool StartDahuaLiveView(Camera camera)
        {
            if (camera == null || !_cameraPictureBoxes.ContainsKey(camera.Id))
                return false;
            
            var pictureBox = _cameraPictureBoxes[camera.Id];
            bool result = _multiCameraManager.StartCameraLiveView(camera.Id, pictureBox.Handle);
            
            _logger?.Debug($"[STREAMING] Dahua LiveView for camera {camera.Id}: {(result ? "✅" : "❌")}");
            return result;
        }
        
        /// <summary>
        /// Subscribe to plate events for a camera
        /// </summary>
        public bool SubscribePlateEvents(int cameraId)
        {
            bool result = _multiCameraManager.SubscribeCameraPlateEvents(cameraId);
            _logger?.Debug($"[STREAMING] Plate events subscription for camera {cameraId}: {(result ? "✅" : "❌")}");
            return result;
        }
        
        /// <summary>
        /// Connect all cameras and start streaming
        /// </summary>
        public void ConnectAllCameras(List<Camera> cameras)
        {
            foreach (var camera in cameras)
            {
                if (ConnectCamera(camera))
                {
                    if (_cameraPictureBoxes.ContainsKey(camera.Id))
                    {
                        if (camera.Brand?.Equals("RssCamera", StringComparison.OrdinalIgnoreCase) == true)
                        {
                            StartRssCameraStream(camera);
                        }
                        else
                        {
                            StartDahuaLiveView(camera);
                        }
                    }
                    
                    SubscribePlateEvents(camera.Id);
                }
            }
        }
        
        /// <summary>
        /// Stop all streams and disconnect cameras
        /// </summary>
        public void StopAllStreams()
        {
            foreach (var viewer in _rtspViewers.Values)
            {
                try
                {
                    viewer.Dispose();
                }
                catch (ObjectDisposedException ex)
                {
                    _logger?.Error($"[STREAMING] ObjectDisposed error disposing viewer", ex);
                }
                catch (InvalidOperationException ex)
                {
                    _logger?.Error($"[STREAMING] InvalidOperation error disposing viewer", ex);
                }
                catch (Exception ex)
                {
                    _logger?.Error($"[STREAMING] Unexpected error disposing viewer", ex);
                }
            }
            _rtspViewers.Clear();
            _loadedCameraIds.Clear();
            
            _logger?.Info("[STREAMING] All streams stopped");
        }
        
        /// <summary>
        /// Check if any cameras need to be added or removed
        /// </summary>
        public (List<Camera> added, List<int> removed) GetCameraChanges()
        {
            var cameras = GetActiveCameras();
            var newCameraIds = new HashSet<int>();
            
            foreach (var camera in cameras)
            {
                newCameraIds.Add(camera.Id);
            }
            
            var addedCameras = new List<Camera>();
            var removedCameraIds = new List<int>();
            
            foreach (var camera in cameras)
            {
                if (!_loadedCameraIds.Contains(camera.Id))
                {
                    addedCameras.Add(camera);
                }
            }
            
            foreach (var loadedId in _loadedCameraIds)
            {
                if (!newCameraIds.Contains(loadedId))
                {
                    removedCameraIds.Add(loadedId);
                }
            }
            
            return (addedCameras, removedCameraIds);
        }
        
        /// <summary>
        /// Get loaded camera IDs
        /// </summary>
        public HashSet<int> GetLoadedCameraIds() => new HashSet<int>(_loadedCameraIds);
        
        public void Dispose()
        {
            StopAllStreams();
            _cameraPictureBoxes.Clear();
        }
    }
}
