using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlphaPTS.Models;
using AlphaPTS.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        #region Camera Management - Kamera Yönetimi

        private HashSet<int> _loadedCameraIds = new HashSet<int>();
        
        public void LoadCameras()
        {
            var license = AlphaPTS.License.LicenseManager.CheckLicenseFromRegistry();
            
            if (license == null)
            {
                _logger?.Warning("[STARTUP] No valid license found. Cameras will NOT start.");
                ShowNoCameraMessage("⚠️ Lisans Yok\n\nSistem aktif bir lisansa sahip değil. Lütfen lisans satın alınız.");
                return;
            }
            
            _logger?.Debug($"[STARTUP] Valid license found. MaxCameras={license.maxCameras}");
            
            // ✅ NEW: Get MachineId to filter cameras for this location
            AlphaPTS.License.HardwareIdentifier.Initialize();
            string currentMachineId = AlphaPTS.License.HardwareIdentifier.MachineId;
            _logger?.Debug($"[STARTUP] Current Machine ID (LocationCode): {currentMachineId}");
            
            int licensedCameraCount = license.maxCameras;
            
            // ✅ Load all active cameras
            List<Camera> allCameras;
            try
            {
                allCameras = _cameraRepository.GetActive();
                _logger?.Debug($"[STARTUP] Loaded {allCameras.Count} active cameras");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[STARTUP] Error loading cameras: {ex.Message}");
                allCameras = new List<Camera>();
            }

            if (allCameras.Count == 0)
            {
                ShowNoCameraMessage("📷 Kamera Bulunamadı");
                return;
            }

            var camerasToLoad = allCameras.Take(licensedCameraCount).ToList();
            
            _logger?.Debug(
                $"[CAMERA_LOADER] License allows {licensedCameraCount} cameras. " +
                $"Database has {allCameras.Count} cameras for this location. Loading {camerasToLoad.Count} cameras.");

            BuildCameraGrid(camerasToLoad);
            ConnectAllCameras(camerasToLoad);
            
            _loadedCameraIds = new HashSet<int>(camerasToLoad.Select(c => c.Id));
        }
        
        /// <summary>
         /// ✅ Sadece kamera adlarını güncelle - hızlı ve güvenli
         /// </summary>
         public void UpdateCameraNames()
         {
             try
             {
                 var allCameras = _cameraRepository.GetActive();
                 foreach (var camera in allCameras)
                 {
                     // Kamera paneli varsa, başlık labelini güncelle
                     if (cameraHeaderLabels.ContainsKey(camera.Id))
                     {
                         var label = cameraHeaderLabels[camera.Id];
                         if (label != null && !label.IsDisposed)
                         {
                             if (label.InvokeRequired)
                             {
                                 label.BeginInvoke(new Action(() =>
                                 {
                                     label.Text = $"📹 {camera.Name}";
                                 }));
                             }
                             else
                             {
                                 label.Text = $"📹 {camera.Name}";
                             }
                         }
                     }
                 }
             }
             catch (Exception ex)
             {
                 _logger?.Error($"[CAMERA_NAME_UPDATE] Error: {ex.Message}");
             }
         }

         public void RefreshCamerasSmartAsync()
         {
             Task.Run(() =>
             {
                 try
                 {
                     var license = AlphaPTS.License.LicenseManager.CheckLicenseFromRegistry();
                     if (license == null) return;
                    
                    int licensedCameraCount = license.maxCameras;
                    var allCameras = _cameraRepository.GetActive();
                    var camerasToLoad = allCameras.Take(licensedCameraCount).ToList();
                    var newCameraIds = new HashSet<int>(camerasToLoad.Select(c => c.Id));
                    
                    var addedCameras = camerasToLoad.Where(c => !_loadedCameraIds.Contains(c.Id)).ToList();
                    var removedCameraIds = _loadedCameraIds.Where(id => !newCameraIds.Contains(id)).ToList();
                    
                    if (addedCameras.Count == 0 && removedCameraIds.Count == 0)
                    {
                        _logger?.Debug("[CAMERA_REFRESH] No changes detected, skipping reload.");
                        return;
                    }
                    
                    _logger?.Debug($"[CAMERA_REFRESH] Changes: +{addedCameras.Count} cameras, -{removedCameraIds.Count} cameras");
                    
                    if (this.InvokeRequired)
                    {
                        this.BeginInvoke(new Action(() =>
                        {
                            if (!this.IsDisposed)
                            {
                                LoadCameras();
                            }
                        }));
                    }
                }
                catch (ObjectDisposedException ex)
                {
                    _logger?.Error($"[CAMERA_REFRESH_ERROR] ObjectDisposed: {ex.Message}");
                }
                catch (InvalidOperationException ex)
                {
                    _logger?.Error($"[CAMERA_REFRESH_ERROR] InvalidOperation: {ex.Message}");
                }
                catch (Exception ex)
                {
                    _logger?.Error($"[CAMERA_REFRESH_ERROR] {ex.Message}");
                }
            });
        }

        private void ConnectAllCameras(List<Camera> cameras)
        {
            foreach (var camera in cameras)
            {
                _logger?.Debug($"[CAMERA_CONNECT] Attempting to connect camera {camera.Id} ({camera.Name})...");
                
                if (_multiCameraManager.ConnectCamera(camera))
                {
                    _logger?.Debug($"[CAMERA_CONNECT] ✅ Camera {camera.Id} connected successfully");
                    
                    var pictureBox = cameraPictureBoxes[camera.Id];
                    
                    if (camera.Brand?.Equals("RssCamera", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        StartRssCameraRtspStream(camera, pictureBox);
                    }
                    else
                    {
                        bool liveViewResult = _multiCameraManager.StartCameraLiveView(camera.Id, pictureBox.Handle);
                        _logger?.Debug($"[CAMERA_CONNECT] Live View: {(liveViewResult ? "✅" : "❌")}");
                    }
                    
                    bool subscribeResult = _multiCameraManager.SubscribeCameraPlateEvents(camera.Id);
                    _logger?.Debug($"[CAMERA_CONNECT] Plate Events Subscribe: {(subscribeResult ? "✅" : "❌")}");
                }
                else
                {
                    _logger?.Error($"[CAMERA_CONNECT] ❌ Camera {camera.Id} connection failed!");
                }
            }
        }
        
        private void StartRssCameraRtspStream(Camera camera, PictureBox pictureBox)
        {
            try
            {
                // ✅ Thread-safe RTSP viewer cleanup
                lock (_rtspViewers)
                {
                    if (_rtspViewers.ContainsKey(camera.Id))
                    {
                        try
                        {
                            _logger?.Debug($"[RTSP_REPLACE] Disposing old viewer for camera {camera.Id}");
                            _rtspViewers[camera.Id]?.Dispose();
                            _rtspViewers.Remove(camera.Id);
                        }
                        catch (ObjectDisposedException disposeEx)
                        {
                            _logger?.Error($"[RTSP_DISPOSE_ERROR] Camera {camera.Id} ObjectDisposed: {disposeEx.Message}");
                        }
                        catch (InvalidOperationException disposeEx)
                        {
                            _logger?.Error($"[RTSP_DISPOSE_ERROR] Camera {camera.Id} InvalidOperation: {disposeEx.Message}");
                        }
                        catch (Exception disposeEx)
                        {
                            _logger?.Error($"[RTSP_DISPOSE_ERROR] Camera {camera.Id}: {disposeEx.Message}");
                        }
                    }
                }
                
                int channel = camera.Channel == 0 ? 1 : camera.Channel;
                
                _logger?.Debug($"[RSSCAMERA_RTSP_DEBUG] Camera: {camera.Name} (ID={camera.Id}, Channel={camera.Channel})");
                _logger?.Debug($"[RSSCAMERA_RTSP_DEBUG] IP: {camera.IpAddress}, User: {camera.Username}, Pass: {(string.IsNullOrEmpty(camera.Password) ? "EMPTY" : "SET")}");
                
                string rtspUrl = $"rtsp://{camera.Username}:{camera.Password}@{camera.IpAddress}:554/rtsp/streaming?channel={channel}";
                _logger?.Debug($"[RSSCAMERA] Starting RTSP stream: {rtspUrl}");
                
                var viewer = new RTSPStreamViewer(pictureBox);
                viewer.OnError += (s, ex) => _logger?.Error($"[RSSCAMERA] Stream error: {ex.Message}");
                viewer.OnLog += (s, msg) => _logger?.Debug($"[RSSCAMERA] {msg}");
                
                viewer.StartStream(rtspUrl);
                
                lock (_rtspViewers)
                {
                    _rtspViewers[camera.Id] = viewer;
                }
                
                _logger?.Debug($"[CAMERA_CONNECT] RssCamera RTSP Live View: ✅");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[CAMERA_CONNECT] RssCamera RTSP InvalidOperation: {ex.Message}\n{ex.StackTrace}");
            }
            catch (NullReferenceException ex)
            {
                _logger?.Error($"[CAMERA_CONNECT] RssCamera RTSP NullReference: {ex.Message}\n{ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[CAMERA_CONNECT] RssCamera RTSP Error: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void ShowNoCameraMessage(string message = "")
        {
            if (string.IsNullOrEmpty(message))
                message = "📷 Kayıtlı kamera bulunamadı!\n\n'Kamera Ayarları' butonundan kamera ekleyin.";
            
            var label = new Label
            {
                Text = message,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.White
            };
            cameraGridPanel.Controls.Add(label);
        }

        private void MultiCameraManager_OnCameraStatusChanged(object sender, CameraStatusChangedEventArgs e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => MultiCameraManager_OnCameraStatusChanged(sender, e)));
                return;
            }

            if (cameraPlateLabels.ContainsKey(e.CameraId))
            {
                var label = cameraPlateLabels[e.CameraId];
                
                if (e.Status == "Connected")
                {
                    // ✅ Kamera bağlı ibaresi kaldırıldı - sadece başlangıç saati gösterilecek
                    label.Text = "";
                    label.BackColor = Color.White;  // ✅ Yeşil arka plan kaldırıldı
                    label.ForeColor = Color.Red;    // ✅ Plaka kırmızı
                }
                else if (e.Status.StartsWith("Error") || e.Status.StartsWith("Failed"))
                {
                    label.Text = "";  // ✅ Hata mesajı da gizli
                    label.BackColor = Color.White;  // ✅ Kırmızı arka plan kaldırıldı
                    label.ForeColor = Color.Red;
                }
            }

            UpdateSignalIndicator(e.CameraId, e.Status);
            UpdateStatus($"Kamera {e.CameraId} ({e.CameraName}): {e.Status}");
        }

        private void UpdateSignalIndicator(int cameraId, string status)
        {
            if (!cameraPanels.ContainsKey(cameraId)) return;
            
            var panel = cameraPanels[cameraId];
            
            Panel signalIndicator = null;
            foreach (Control ctrl in panel.Controls)
            {
                signalIndicator = FindControlByTag(ctrl, "signalIndicator") as Panel;
                if (signalIndicator != null) break;
            }
            
            if (signalIndicator != null)
            {
                if (status == "Connected")
                {
                    signalIndicator.BackColor = Color.Lime;
                }
                else if (status.StartsWith("Error") || status.StartsWith("Failed"))
                {
                    signalIndicator.BackColor = Color.Red;
                }
                else
                {
                    signalIndicator.BackColor = Color.Yellow;
                }
                signalIndicator.Invalidate();
            }
        }

        private Control FindControlByTag(Control parent, string tag)
        {
            if (parent.Tag?.ToString() == tag) return parent;
            
            foreach (Control child in parent.Controls)
            {
                var found = FindControlByTag(child, tag);
                if (found != null) return found;
            }
            return null;
        }

        #endregion
        
        #region Camera Grid - Kamera Grid Yönetimi

        private void BuildCameraGrid(List<Camera> cameras)
        {
            cameraGridPanel.Controls.Clear();
            cameraPanels.Clear();
            cameraPictureBoxes.Clear();
            cameraPlateLabels.Clear();

            // ✅ 4 kamera için özel düzen: 2x2
            if (cameras.Count == 4)
            {
                cameraGridPanel.RowCount = 2;
                cameraGridPanel.ColumnCount = 2;
                cameraGridPanel.RowStyles.Clear();
                cameraGridPanel.ColumnStyles.Clear();
                
                // Kolon ve satır: eşit
                for (int i = 0; i < 2; i++)
                {
                    cameraGridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                    cameraGridPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
                }
                
                for (int i = 0; i < 4; i++)
                {
                    int row = i / 2;
                    int col = i % 2;
                    var panel = CreateCameraPanel(cameras[i]);
                    cameraGridPanel.Controls.Add(panel, col, row);
                    cameraPanels[cameras[i].Id] = panel;
                }
            }
            // ✅ 5 kamera için özel düzen: Sol 2 kamera (50/50) + Sağ 3 kamera (33/33/34) - BOŞLUK KAPA
            else if (cameras.Count == 5)
            {
                cameraGridPanel.RowCount = 6;
                cameraGridPanel.ColumnCount = 2;
                cameraGridPanel.RowStyles.Clear();
                cameraGridPanel.ColumnStyles.Clear();
                
                // Kolon genişlikleri: eşit (50/50)
                cameraGridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); // Sol kolon
                cameraGridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); // Sağ kolon
                
                // Satır yükseklikleri: 6 satır (her biri 16.67%)
                // Sol: Kamera 1 (satır 0-2 = 3×16.67% = 50%), Kamera 2 (satır 3-5 = 3×16.67% = 50%)
                // Sağ: Kamera 3 (satır 0-1 = 2×16.67%), Kamera 4 (satır 2-3 = 2×16.67%), Kamera 5 (satır 4-5 = 2×16.67%)
                for (int i = 0; i < 6; i++)
                    cameraGridPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 16.67f));
                
                // Kamera 1: Sol kolon, Satır 0-2 (RowSpan=3 = 50%)
                var cam1Panel = CreateCameraPanel(cameras[0]);
                cameraGridPanel.Controls.Add(cam1Panel, 0, 0);
                cameraGridPanel.SetRowSpan(cam1Panel, 3);
                cameraPanels[cameras[0].Id] = cam1Panel;
                
                // Kamera 2: Sol kolon, Satır 3-5 (RowSpan=3 = 50%)
                var cam2Panel = CreateCameraPanel(cameras[1]);
                cameraGridPanel.Controls.Add(cam2Panel, 0, 3);
                cameraGridPanel.SetRowSpan(cam2Panel, 3);
                cameraPanels[cameras[1].Id] = cam2Panel;
                
                // Kamera 3: Sağ kolon, Satır 0-1 (RowSpan=2 = 33.33%)
                var cam3Panel = CreateCameraPanel(cameras[2]);
                cameraGridPanel.Controls.Add(cam3Panel, 1, 0);
                cameraGridPanel.SetRowSpan(cam3Panel, 2);
                cameraPanels[cameras[2].Id] = cam3Panel;
                
                // Kamera 4: Sağ kolon, Satır 2-3 (RowSpan=2 = 33.33%)
                var cam4Panel = CreateCameraPanel(cameras[3]);
                cameraGridPanel.Controls.Add(cam4Panel, 1, 2);
                cameraGridPanel.SetRowSpan(cam4Panel, 2);
                cameraPanels[cameras[3].Id] = cam4Panel;
                
                // Kamera 5: Sağ kolon, Satır 4-5 (RowSpan=2 = 33.34%)
                var cam5Panel = CreateCameraPanel(cameras[4]);
                cameraGridPanel.Controls.Add(cam5Panel, 1, 4);
                cameraGridPanel.SetRowSpan(cam5Panel, 2);
                cameraPanels[cameras[4].Id] = cam5Panel;
            }
            else
            {
                // Diğer kamera sayıları için standart layout
                var (rows, cols) = CalculateGridLayout(cameras.Count);

                cameraGridPanel.RowCount = rows;
                cameraGridPanel.ColumnCount = cols;
                cameraGridPanel.RowStyles.Clear();
                cameraGridPanel.ColumnStyles.Clear();
                cameraGridPanel.AutoSize = false;

                // ✅ Sütun genişlikleri: eşit
                for (int i = 0; i < cols; i++)
                    cameraGridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / cols));

                // Satır yükseklikleri: eşit
                for (int i = 0; i < rows; i++)
                    cameraGridPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / rows));

                for (int i = 0; i < cameras.Count; i++)
                {
                    int row = i / cols;
                    int col = i % cols;

                    var panel = CreateCameraPanel(cameras[i]);
                    cameraGridPanel.Controls.Add(panel, col, row);
                    cameraPanels[cameras[i].Id] = panel;
                }
            }

            UpdateStatus($"{cameras.Count} kamera yüklendi");
        }

        private int CalculatePanelHeight(int cameraCount)
        {
            // ✅ 1 kamera = 270px, 2 kamera = 135px her biri (toplam 270px aynı)
            // Her satırın toplam yüksekliği 270px olacak
            var (rows, cols) = CalculateGridLayout(cameraCount);
            return 600 / rows;
        }

        private int CalculatePanelWidth(int cameraCount)
        {
            // 1-2 kamera: 770px (stream 577px + vehicle 193px)
            if (cameraCount <= 2) return 600;
            // 3 kamera: 770px (2x2 layout)
            if (cameraCount == 3) return 600;
            // 4+ kamera: 400px (stream 300px + vehicle 100px)
            return 600;
        }

        private (int rows, int cols) CalculateGridLayout(int cameraCount)
        {
            // ✅ DİNAMİK GRID LAYOUT - 10 Kamera Support
            // 1-3 kamera: ALT ALTA (1 kolon)
            // 4 kamera: 2x2
            // 5 kamera: SOL 2x2, SAĞ 3x1 (2 kolon - asimetrik)
            // 6-10 kamera: 2 kolon x max 5 satır
            
            int rowCount, colCount;
            
            if (cameraCount <= 3)
            {
                // 1, 2, 3 kamera: Alt alta (1 kolon)
                rowCount = cameraCount;
                colCount = 1;
            }
            else if (cameraCount == 4)
            {
                // 4 kamera: 2x2
                rowCount = 2;
                colCount = 2;
            }
            else if (cameraCount == 5)
            {
                // ✅ 5 kamera: Sol 2 (2x1), Sağ 3 (3x1) → 2 kolon, 3 satır grid
                // Kamera 1-2 sol kolon, 3-5 sağ kolon
                rowCount = 3;  // Max satır sayısı
                colCount = 2;  // 2 kolon
            }
            else if (cameraCount <= 10)
            {
                // 6-10 kamera: 2 kolon (yan yana) x max 5 satır
                colCount = 2;
                rowCount = (int)Math.Ceiling((double)cameraCount / colCount);  // 6→2x3, 10→2x5
            }
            else
            {
                // 11+ kamera: sqrt algoritması
                rowCount = (int)Math.Ceiling(Math.Sqrt(cameraCount));
                colCount = (int)Math.Ceiling((double)cameraCount / rowCount);
            }
            
            return (rowCount, colCount);
        }

        #endregion
        
        #region Vehicle Image Viewer - Araç Resmi Zoom
        
        /// <summary>
        /// ✅ Open vehicle image in fullscreen viewer with zoom/pan capabilities
        /// </summary>
        private void OpenVehicleImageViewer(int cameraId, string cameraName, PictureBox vehicleImageBox)
        {
            try
            {
                if (vehicleImageBox?.Image == null)
                {
                    MessageBox.Show("Araç resmi bulunamadı", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                
                // Create a copy of the image to avoid disposal issues
                var imageCopy = new Bitmap(vehicleImageBox.Image);
                
                // Open in VehicleImageViewerForm (zoom + pan support)
                var viewer = new VehicleImageViewerForm(imageCopy);
                viewer.ShowDialog(this);
                
                _logger?.Debug($"[VEHICLE_VIEWER] Opened for camera {cameraId} ({cameraName})");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[VEHICLE_VIEWER] InvalidOperation: {ex.Message}");
                MessageBox.Show($"Araç resimi açılamadı: Invalid operation", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentNullException ex)
            {
                _logger?.Error($"[VEHICLE_VIEWER] ArgumentNull: {ex.Message}");
                MessageBox.Show($"Araç resimi açılamadı: Null argument", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                _logger?.Error($"[VEHICLE_VIEWER] Error: {ex.Message}");
                MessageBox.Show($"Araç resimi açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        #endregion
        
        #region Fullscreen Camera - Tam Ekran Kamera
        
        private int _currentFullscreenCameraId = -1;
        
        /// <summary>
        /// ✅ Double-click: Kamera görüntüsünü tam ekran aç
        /// - RTSP: Modal fullscreen form
        /// - SDK: Grid'i gizleyip panel'i maximize et
        /// </summary>
        private void OpenFullscreenCamera(int cameraId, string cameraName, string cameraIp, PictureBox streamPicture)
        {
            try
            {
                var camera = _cameraRepository.GetById(cameraId);
                
                // ✅ HER KAMERANıN (SDK + RTSP) IÇIN: Fullscreen Form
                // Dahua (SDK) → SDK handle redirect
                // RssCamera (RTSP) → Image copy timer
                var fullscreenForm = new FullscreenCameraForm(cameraId, cameraName, cameraIp, streamPicture, _db);
                
                // ✅ Dahua kameraları için MultiCameraManager pass et
                fullscreenForm.SetMultiCameraManager(_multiCameraManager);
                
                fullscreenForm.ShowDialog(this);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Tam ekran açılamadı: Invalid operation", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentNullException ex)
            {
                MessageBox.Show($"Tam ekran açılamadı: Null argument", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Tam ekran açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        /// <summary>
        /// ✅ ESC tuşu: Fullscreen moddan çık
        /// </summary>
        private void FullscreenExitKeyHandler(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && _currentFullscreenCameraId > 0)
            {
                CloseFullscreenCamera(_currentFullscreenCameraId);
                e.Handled = true;
            }
        }
        
        private void CloseFullscreenCamera(int cameraId)
        {
            try
            {
                // Panel'i normal boyuta döndür
                if (cameraPanels.ContainsKey(cameraId))
                {
                    Panel cameraPanel = cameraPanels[cameraId];
                    
                    // Close button'unu kaldır
                    var closeBtn = cameraPanel.Controls.Cast<Control>().FirstOrDefault(c => c is Button && c.Text.Contains("KAPAT"));
                    if (closeBtn != null)
                    {
                        cameraPanel.Controls.Remove(closeBtn);
                        closeBtn.Dispose();
                    }
                    
                    cameraPanel.Dock = DockStyle.Fill;
                    cameraPanel.AutoSize = true;
                }
                
                // Grid'i geri göster
                cameraGridPanel.Visible = true;
                cameraGridPanel.Focus();
                
                // Form rengi normal yap
                this.BackColor = SystemColors.Control;
                
                _currentFullscreenCameraId = -1;
                this.KeyDown -= FullscreenExitKeyHandler;
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[FULLSCREEN_CLOSE] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[FULLSCREEN_CLOSE] InvalidOperation: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[FULLSCREEN_CLOSE] Error: {ex.Message}");
            }
        }
        
        #endregion
    }
}
