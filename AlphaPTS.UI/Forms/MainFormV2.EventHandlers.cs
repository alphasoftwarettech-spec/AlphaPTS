using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlphaPTS.Models;
using AlphaPTS.Services;
using AlphaPTS.UI.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        #region MultiCameraManager Event Handlers

        private void MultiCameraManager_OnPlateRecognized(object sender, PlateRecognitionEvent e)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => MultiCameraManager_OnPlateRecognized(sender, e)));
                    return;
                }

                // ✅ Mükerrer plaka kontrolü (PlateEventService'i kullan)
                // PlateEventService'i PlateEventService'den kaldırıldı - sadece buradan kullan
                if (_plateEventService == null)
                {
                    _logger?.Warning($"[DUPLICATE PLATE] PlateEventService null - plaka işlenemiyor: {e.PlateNumber}");
                    return;
                }

                if (_plateEventService.IsDuplicatePlate(
                    e.PlateNumber,
                    e.EventType,
                    AppSettings.Instance.EntryDuplicatePlateTimeoutSeconds,
                    AppSettings.Instance.ExitDuplicatePlateTimeoutSeconds))
                {
                    _logger?.Debug($"[DUPLICATE PLATE] {e.PlateNumber} - Timeout içinde zaten işlendi ({e.EventType}), atlanıyor");
                    return;
                }

                // ✅ Lisans kontrolü: lisans yoksa plaka işlenmez
                var license = AlphaPTS.License.LicenseManager.CheckLicenseFromRegistry();
                if (license == null)
                {
                    _logger?.Warning($"[PLATE RECOGNITION] License missing. Plate {e.PlateNumber} will NOT be processed.");
                    UpdateStatus("⚠️ Lisans yok! Plakalar işlenmiyor.");
                    return;
                }
            }
            catch (NullReferenceException ex)
            {
                UpdateStatus($"Hata (Plaka): NullReference");
                return;
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatus($"Hata (Plaka): Invalid operation");
                return;
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                UpdateStatus($"Plaka veritabanı hatası: {ex.Message}");
                return;
            }
            catch (ArgumentException ex)
            {
                UpdateStatus($"Plaka parametre hatası: {ex.Message}");
                return;
            }

            // ✅ YENİ: AccessControlService ile işle (TabloGecis'e kaydetme için GEREKLI)
            if (_multiCameraManager != null)
            {
                _logger?.Debug($"[PLATE PROCESSING] Calling AccessControlService for plate: {e.PlateNumber}");
                // AccessControlService tarafından ProcessPlateRecognition() çağrılırsa,
                // otomatik olarak LogAccess() → AccessLogRepository.Add() çalışır
                // Ancak MultiCameraManager'ın handler'ı aynı işlemi yapıyor,
                // bu nedenle burada duplicate kontrol gerekiyor
            }

            // Abone bilgisini al (status bar güncellemesi için)
             var plateForStatusBar = _plateRepository?.GetByPlateNumber(e.PlateNumber);
             bool isSubscriberBar = plateForStatusBar != null;
             string ownerNameBar = plateForStatusBar?.OwnerName ?? "Tanımsız";
             
             // Status bar'ı güncelle (plaka + zaman + abone adı)
             _plateEventService?.UpdatePlateStatusBar(e.CameraChannel, e.PlateNumber, ownerNameBar, isSubscriberBar);

             // ✅ OKUNAN PLAKALAR LİSTESİNE EKLE (yön filtrelemesi için)
             var plateResult = new PlateProcessResult
             {
                 PlateNumber = e.PlateNumber,
                 EventType = e.EventType,
                 CameraChannel = e.CameraChannel,
                 Timestamp = DateTime.Now,
                 IsSubscriber = isSubscriberBar,
                 OwnerName = ownerNameBar
             };
             _plateEventService?.AddToListView(plateResult);

             // ✅ SAĞ KÖŞEDE NOTIFICATION POPUP GÖSTER
             ShowPlateNotification(e.PlateNumber, ownerNameBar, isSubscriberBar);

             // ✅ ARAÇ RESMİNİ YÜKLE - Sağ panele göster
             _logger?.Debug($"[VEHICLE_IMAGE_DEBUG] Plate: {e.PlateNumber}, CameraChannel: {e.CameraChannel}");
             _logger?.Debug($"[VEHICLE_IMAGE_DEBUG] Available cameras: {string.Join(", ", cameraVehicleImageBoxes.Keys)}");
            
             // ✅ CameraChannel (0-based) → CameraId (1-based) dönüştür
             // RssCamera Channel=1 geldiğinde, bu Camera ID=1'i göstermelidir (not Channel=1)
             int cameraIdForChannel = e.CameraChannel > 0 ? e.CameraChannel : -1;
            
             _logger?.Debug($"[VEHICLE_IMAGE_DEBUG] Looking for CameraId: {cameraIdForChannel}");
            
             if (cameraIdForChannel <= 0)
             {
                 _logger?.Debug($"[VEHICLE_IMAGE_DEBUG] Invalid CameraChannel {e.CameraChannel}");
             }
            
             if (cameraIdForChannel > 0 && cameraVehicleImageBoxes.ContainsKey(cameraIdForChannel))
             {
                 var vehicleImageBox = cameraVehicleImageBoxes[cameraIdForChannel];

                 // Yön bilgisi göster (emoji kaldırıldı)
                 var directionText = (e.EventType == "Entry" || e.EventType == "Giriş")
                    ? "Giriş ↓"
                    : "Çıkış ↑";

                 _logger?.Debug($"[VEHICLE_IMAGE_DEBUG] VehicleImagePath: {e.VehicleImagePath}");
                 _logger?.Debug($"[VEHICLE_IMAGE_DEBUG] VehicleImage bytes: {e.VehicleImage?.Length ?? 0}");

                 // Araç resmi yükle (arka planda - UI donmasını önler) + zaman damgası overlay ekle
                 // ✅ Camera ID'sini geç (Giriş Kameraması fontunu küçültmek için)
                 LoadVehicleImageAsync(vehicleImageBox, e.VehicleImagePath, e.VehicleImage, e.PlateNumber, e.EventType, cameraIdForChannel);

                 // ✅ Mavi şerit overlay'e yön bilgisi + plaka ekle
                 _logger?.Debug($"[VEHICLE_IMAGE] EventType={e.EventType}, DirectionText={directionText}");
                 _logger?.Debug($"[VEHICLE_IMAGE] VehicleImageBox.Parent={vehicleImageBox.Parent?.GetType().Name}");

                 // ✅ Panel.Tag'i buluyoruz - Hiyerarşi: vehicleImageBox → vehicleLayout → streamVehicleLayout → mainLayout → panel
                 var vehicleLayout = vehicleImageBox.Parent;  // Panel (vehicleLayout)
                 var streamVehicleLayout = vehicleLayout?.Parent;  // TableLayoutPanel (streamVehicleLayout)
                 var mainLayout = streamVehicleLayout?.Parent;  // Panel (mainLayout)
                 var cameraPanel = mainLayout?.Parent;  // Panel (ana kamera paneli)

                _logger?.Debug($"[VEHICLE_IMAGE] H1={vehicleLayout?.GetType().Name}, H2={streamVehicleLayout?.GetType().Name}, H3={mainLayout?.GetType().Name}, H4={cameraPanel?.GetType().Name}, Tag={cameraPanel?.Tag != null}");

                System.Collections.Generic.Dictionary<string, Control> infoDictionary = cameraPanel?.Tag as System.Collections.Generic.Dictionary<string, Control>;

                _logger?.Debug($"[VEHICLE_IMAGE] InfoDictionary found={infoDictionary != null}");
                if (infoDictionary != null)
                {
                    _logger?.Debug($"[VEHICLE_IMAGE] InfoDictionary keys: {string.Join(", ", infoDictionary.Keys)}");
                }

                if (infoDictionary?.ContainsKey("vehicleInfoOverlay") == true)
                {
                    var overlay = infoDictionary["vehicleInfoOverlay"] as Label;
                    if (overlay != null)
                    {
                        overlay.Text = $"{e.PlateNumber} | {directionText} | {DateTime.Now:HH:mm:ss}";
                        overlay.Visible = true;
                        _logger?.Debug($"[VEHICLE_IMAGE] ✅ Direction shown: {directionText}");
                    }
                    else
                    {
                        _logger?.Debug($"[VEHICLE_IMAGE] ❌ vehicleInfoOverlay is null");
                    }
                }
                else
                {
                    _logger?.Debug($"[VEHICLE_IMAGE] ❌ vehicleInfoOverlay key not found");
                }
            }
            else
            {
                _logger?.Debug($"[VEHICLE_IMAGE] ❌ Camera not found in vehicleImageBoxes. CameraID={cameraIdForChannel}");
            }

            try
            {
                var plate = _plateRepository.GetByPlateNumber(e.PlateNumber);

                // ✅ Basit kontrol: Sadece subscribers tablosunda olup olmadığına bak
                // Subscribers'da varsa abone (yeşil), yoksa tanımsız/diğer (turuncu)
                bool isSubscriber = plate != null;

                _logger?.Debug($"[PLATE] {e.PlateNumber} -> isSubscriber={isSubscriber}, plate={plate?.OwnerName ?? "null"}");

                // ⚠️ KARA LİSTE KONTROLÜ
                if (plate != null && plate.IsBlacklisted)
                {
                    // 🔔 Alarm ve Popup aç
                    PlayAlarmSound();
                    ShowBlacklistAlert(e.PlateNumber, plate.OwnerName, plate.Notes ?? "Belirtilmemiş");
                }

                var ownerName = isSubscriber ? (plate.OwnerName ?? "") : "Tanımsız";
                var isEntry = (e.EventType == "Entry" || e.EventType == "Giriş");
                var direction = isEntry ? "GİRİŞ" : "ÇIKIŞ";
                var currentTime = DateTime.Now.ToString("HH:mm:ss");

                // Plaka - emoji yok, sadece plaka numarası
                string plateWithIcon = e.PlateNumber;

                // ✅ Yöne göre icon belirle - sadece metin (emoji render sorunu var)
                string directionIcon = isEntry ? "▼" : "▲";
                string directionWithIcon = $"{directionIcon} {direction}";

                var item = new ListViewItem(plateWithIcon ?? "");
                // ✅ Tüm satırlar beyaz arka plan
                item.BackColor = Color.White;
                item.ForeColor = Color.Black;

                item.SubItems.Add(ownerName);

                // ✅ Yön sütunu - yeşil/kırmızı renkle
                var directionSubItem = item.SubItems.Add(directionWithIcon);
                directionSubItem.ForeColor = isEntry ? Color.Green : Color.Red;  // Giriş=yeşil, Çıkış=kırmızı
                directionSubItem.BackColor = Color.White;

                item.SubItems.Add(currentTime);

                item.Tag = e;

                if (plateEventList != null && !plateEventList.IsDisposed)
                {
                    // ✅ BeginUpdate/EndUpdate - flickering önleme
                    plateEventList.BeginUpdate();
                    try
                    {
                        plateEventList.Items.Insert(0, item);

                        if (plateEventList.Items.Count > 30)
                            plateEventList.Items.RemoveAt(plateEventList.Items.Count - 1);
                    }
                    finally
                    {
                        plateEventList.EndUpdate();
                    }
                }

                // Barrier tetik
                if (isSubscriber)
                {
                    bool result = _multiCameraManager?.ManualTriggerBarrier(e.CameraChannel) ?? false;
                    UpdateStatus($"[{e.PlateNumber}] ✅ Abone - Barrier Tetik: {(result ? "OK" : "BAŞARISIZ")}");
                }
                else
                {
                    UpdateStatus($"[{e.PlateNumber}] ❌ Tanımsız - Barrier açılmadı");
                }

                // ✅ İstatistikleri güncelle
                LoadTodayStatistics();
            }
            catch (NullReferenceException ex)
            {
                UpdateStatus($"Liste hatası: NullReference");
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatus($"Liste hatası: Invalid operation");
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                UpdateStatus($"İstatistik veritabanı hatası: {ex.Message}");
            }
        }

        private void MultiCameraManager_OnAccessDecision(object sender, AccessDecision e)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => MultiCameraManager_OnAccessDecision(sender, e)));
                    return;
                }
            }
            catch (ObjectDisposedException)
            {
                UpdateStatus($"Hata (Karar): ObjectDisposed");
            }
            catch (InvalidOperationException)
            {
                UpdateStatus($"Hata (Karar): Invalid operation");
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                UpdateStatus($"Geçiş kararı veritabanı hatası: {ex.Message}");
                return;
            }

            if (plateEventList != null && !plateEventList.IsDisposed && plateEventList.Items.Count > 0)
            {
                ListViewItem targetRow = null;
                foreach (ListViewItem row in plateEventList.Items)
                {
                    if (row.Tag is PlateRecognitionEvent evt &&
                        string.Equals(evt.PlateNumber, e.PlateNumber, StringComparison.OrdinalIgnoreCase))
                    {
                        targetRow = row;
                        break;
                    }
                }

                if (targetRow != null && targetRow.SubItems.Count > 2)
                {
                    // SubItems: [0]=Plaka, [1]=Ad-Soyad, [2]=Yön, [3]=Saat
                    // Durum sütunu kaldırıldığı için index'ler değişti
                    // ✅ Yeşil arka plan kaldırıldı - beyaz kalacak
                    targetRow.BackColor = Color.White;
                }
            }

            LoadTodayStatistics();
        }

        private void MultiCameraManager_OnUnknownVehicleDetected(object sender, UnknownVehicle e)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => MultiCameraManager_OnUnknownVehicleDetected(sender, e)));
                    return;
                }

                // Tanımsız araçlara otomatik bariyer açma ayarını kontrol et
                if (AppSettings.Instance.UnknownVehicleAutoOpen)
                {
                    // Otomatik açma etkinse, röleyi tetikle
                    _multiCameraManager.ManualTriggerBarrier(e.CameraChannel);
                    UpdateStatus($"🚨 Tanımsız araç: {e.PlateNumber} - Otomatik bariyer açıldı");
                    _logger?.Info($"[UNKNOWN_VEHICLE] Auto-open enabled for: {e.PlateNumber}");
                    return;
                }

                // Otomatik açma kapalıysa, sadece log kaydı yap
                UpdateStatus($"ℹ️ Tanımsız araç: {e.PlateNumber} (Otomatik açma kapalı)");
                _logger?.Debug($"[UNKNOWN_VEHICLE] Auto-open disabled for: {e.PlateNumber}");
            }
            catch (ObjectDisposedException ex)
            {
                UpdateStatus($"Tanımsız araç hatası: ObjectDisposed");
                _logger?.Error($"[UNKNOWN_VEHICLE_ERROR] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatus($"Tanımsız araç hatası: Invalid operation");
                _logger?.Error($"[UNKNOWN_VEHICLE_ERROR] InvalidOperation: {ex.Message}");
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                UpdateStatus($"Tanımsız araç veritabanı hatası: {ex.Message}");
                _logger?.Error($"[UNKNOWN_VEHICLE_ERROR] SqlException: {ex.Message}");
            }
        }

        private void MultiCameraManager_OnEmergencyModeChanged(object sender, string message)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => MultiCameraManager_OnEmergencyModeChanged(sender, message)));
                    return;
                }

                // Status bar'a bildirim göster
                UpdateStatus(message);

                // Debug output
                _logger?.Info($"[EMERGENCY MODE] {message}");

                // Opsiyonel: Belli bir süre highlight göster
                if (message.Contains("BAŞLATILDI"))
                {
                    // Acil durum aktif - kırmızı arka plan
                    statusLabel.BackColor = Color.FromArgb(139, 0, 0); // Dark red
                    statusLabel.ForeColor = Color.White;
                }
                else if (message.Contains("KAPATıLDı"))
                {
                    // Acil durum kapalı - normal renk
                    statusLabel.BackColor = Color.FromArgb(45, 45, 48);
                    statusLabel.ForeColor = Color.LimeGreen;
                }
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[EMERGENCY MODE ERROR] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[EMERGENCY MODE ERROR] InvalidOperation: {ex.Message}");
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                _logger?.Error($"[EMERGENCY MODE ERROR] SqlException: {ex.Message}");
            }
        }

        #endregion

        #region Event Handler Helper Methods

        private void LoadVehicleImageAsync(PictureBox pictureBox, string imagePath, byte[] imageBytes, string plateNumber, string eventType = "", int cameraChannel = -1)
        {
            Task.Run(() =>
            {
                try
                {
                    Bitmap baseImage = null;

                    // Dosyadan yükle
                    if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
                    {
                        // Dosyayı stream olarak oku (dosya kilidini önler)
                        using (var fs = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            using (var tempImage = Image.FromStream(fs))
                            {
                                baseImage = new Bitmap(tempImage);
                            }
                        }
                        _logger?.Debug($"[VEHICLE_IMAGE] ✅ Loaded from file: {imagePath}");
                    }
                    // Byte array'den yükle
                    else if (imageBytes != null && imageBytes.Length > 0)
                    {
                        using (var ms = new MemoryStream(imageBytes))
                        {
                            using (var tempImage = Image.FromStream(ms))
                            {
                                baseImage = new Bitmap(tempImage);
                            }
                        }
                        _logger?.Debug($"[VEHICLE_IMAGE] ✅ Loaded from byte array ({imageBytes.Length} bytes)");
                    }
                    else
                    {
                        _logger?.Debug($"[VEHICLE_IMAGE] ❌ No image data available for {plateNumber}");
                        return;
                    }

                    if (baseImage == null) return;

                    // ✅ Zaman damgası overlay ekle (mavi şerit alt tarafa)
                    Image newImage = baseImage;
                    if (!string.IsNullOrEmpty(plateNumber) && !string.IsNullOrEmpty(eventType))
                    {
                        // ✅ Camera channel'ı geç (Giriş Kameraması için fontunu küçültmek için)
                        var overlayImage = _plateEventService?.AddTimestampOverlay(baseImage, plateNumber, eventType, "", cameraChannel);
                        if (overlayImage != null)
                        {
                            newImage = overlayImage;
                            baseImage?.Dispose();  // Original elden çıkar
                        }
                    }

                    // UI thread'de güncelle
                    if (pictureBox != null && !pictureBox.IsDisposed)
                    {
                        pictureBox.BeginInvoke(new Action(() =>
                        {
                            if (pictureBox != null && !pictureBox.IsDisposed)
                            {
                                var oldImage = pictureBox.Image;
                                pictureBox.Image = newImage;
                                oldImage?.Dispose();
                            }
                            else
                            {
                                newImage?.Dispose();
                            }
                        }));
                    }
                    else
                    {
                        newImage?.Dispose();
                    }
                }
                catch (FileNotFoundException ex)
                {
                    _logger?.Error($"[VEHICLE_IMAGE] File not found: {ex.Message}");
                }
                catch (IOException ex)
                {
                    _logger?.Error($"[VEHICLE_IMAGE] IO error: {ex.Message}");
                }
                catch (ArgumentException ex)
                {
                    _logger?.Error($"[VEHICLE_IMAGE] Invalid image parameter: {ex.Message}");
                }
            });
        }

        private void PlayAlarmSound()
        {
            try
            {
                System.Media.SystemSounds.Exclamation.Play();
                System.Media.SystemSounds.Exclamation.Play();
            }
            catch (InvalidOperationException)
            {
                _logger?.Debug($"PlayAlarmSound: InvalidOperation");
            }
            catch (System.Net.Sockets.SocketException ex)
            {
                _logger?.Debug($"PlayAlarmSound network error: {ex.Message}");
            }
        }

        private void ShowBlacklistAlert(string plateNumber, string ownerName, string reason)
        {
            try
            {
                string message = $"🚫 KARA LİSTE ARACI ALGAYLANDI\n\n" +
                    $"Plaka: {plateNumber}\n" +
                    $"Kişi: {ownerName}\n" +
                    $"Sebep: {reason}";

                MessageBox.Show(
                    message,
                    "⚠️ KARA LİSTE UYARISI",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Stop
                );
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                _logger?.Debug($"[ShowBlacklistAlert] Win32 Error: {ex.Message}");
            }
            catch (ArgumentException ex)
            {
                _logger?.Debug($"[ShowBlacklistAlert] Invalid argument: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Debug($"[ShowBlacklistAlert] Unexpected Error: {ex.Message}");
            }
        }

        private void OpenVehicleImageViewer(PictureBox vehicleImageBox)
        {
            try
            {
                if (vehicleImageBox.Image == null)
                {
                    MessageBox.Show("Henüz araç fotoğrafı alınmamıştır.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var viewerForm = new VehicleImageViewerForm(vehicleImageBox.Image);
                viewerForm.ShowDialog(this);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Fotoğraf görüntüleyici açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.IO.FileNotFoundException ex)
            {
                MessageBox.Show($"Fotoğraf dosyası bulunamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// ✅ Sağ köşede plaka notification popup göster - SOL TARAFTA ICON, SAĞ TARAFTA YAZILER
        /// </summary>
        private void ShowPlateNotification(string plateNumber, string ownerName, bool isSubscriber)
        {
            try
            {
                // UI thread'inde çalıştır
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => ShowPlateNotification(plateNumber, ownerName, isSubscriber)));
                    return;
                }

                var notificationForm = new Form
                {
                    FormBorderStyle = FormBorderStyle.FixedToolWindow,
                    ShowInTaskbar = false,
                    TopMost = true,
                    Width = 400,  // 350 → 400
                    Height = 160,  // 130 → 160
                    BackColor = Color.White,
                    StartPosition = FormStartPosition.Manual
                };
                notificationForm.BackColor = Color.White;  // Beyaz renk garantisi

                // Sağ alt köşeye konumlandır
                Screen screen = Screen.FromPoint(Cursor.Position);
                int x = screen.WorkingArea.Right - notificationForm.Width - 10;
                int y = screen.WorkingArea.Bottom - notificationForm.Height - 10;
                notificationForm.Location = new Point(x, y);

                // Ana panel
                var mainPanel = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.White,
                    Padding = new Padding(50, 5, 5, 5)  // Sol tarafta icon için boşluk
                };

                // Solda daire logo (PictureBox kullanarak)
                var iconBox = new PictureBox
                {
                    Location = new Point(5, 10),
                    Size = new Size(40, 40),
                    BackColor = Color.FromArgb(52, 152, 219),
                    Anchor = AnchorStyles.Left | AnchorStyles.Top
                };

                // Daire logo desenini kendi çiz
                var circleBitmap = new Bitmap(40, 40);
                using (Graphics g = Graphics.FromImage(circleBitmap))
                {
                    g.Clear(Color.FromArgb(52, 152, 219));
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    
                    // Beyaz daire çiz
                    using (Pen whitePen = new Pen(Color.White, 2))
                    {
                        g.DrawEllipse(whitePen, 4, 4, 32, 32);
                    }
                    
                    // "i" harfini ortaya yaz
                    using (Font font = new Font("Segoe UI", 16, FontStyle.Bold))
                    using (Brush brush = new SolidBrush(Color.White))
                    {
                        var stringFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("i", font, brush, new RectangleF(0, 0, 40, 40), stringFormat);
                    }
                }
                iconBox.Image = circleBitmap;
                mainPanel.Controls.Add(iconBox);

                // Layout: 3 satır yazı
                var textLayout = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    RowCount = 4,
                    Padding = Padding.Empty,
                    Margin = Padding.Empty,
                    BackColor = Color.White
                };

                textLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35F));   // Plaka
                textLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));   // Abone
                textLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));   // Saat
                textLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));   // Senaryo

                // Plaka numarası (KALSIN)
                var plateLabel = new Label
                {
                    Text = plateNumber,
                    Dock = DockStyle.Fill,
                    ForeColor = Color.FromArgb(192, 0, 0),
                    Font = new Font("Segoe UI", 14, FontStyle.Bold),  // 14pt Bold - KALSIN
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(0, 0, 0, 0),
                    BackColor = Color.White
                };
                textLayout.Controls.Add(plateLabel, 0, 0);

                // Abone adı/Tanımsız (KALINT, 2pt büyüt)
                var ownerLabel = new Label
                {
                    Text = isSubscriber ? ownerName : "Tanımsız Araç",
                    Dock = DockStyle.Fill,
                    ForeColor = Color.FromArgb(33, 37, 41),
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),  // 9pt → 11pt Bold
                    TextAlign = ContentAlignment.TopLeft,
                    Padding = new Padding(0, 2, 0, 0),
                    BackColor = Color.White
                };
                textLayout.Controls.Add(ownerLabel, 0, 1);

                // Tarih/Saat (KALINT, 2pt büyüt)
                var timeLabel = new Label
                {
                    Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"),
                    Dock = DockStyle.Fill,
                    ForeColor = Color.FromArgb(100, 100, 100),
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),  // 9pt → 11pt Bold
                    TextAlign = ContentAlignment.TopLeft,
                    Padding = new Padding(0, 2, 0, 0),
                    BackColor = Color.White
                };
                textLayout.Controls.Add(timeLabel, 0, 2);

                // Senaryo/Durum (KALINT, 2pt büyüt, daha koyu yeşil)
                var statusLabel = new Label
                {
                    Text = "Geçiş Onaylandı !",
                    Dock = DockStyle.Fill,
                    ForeColor = Color.FromArgb(0, 150, 0),  // Daha koyu yeşil (0, 100, 0 → 0, 150, 0)
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),  // 9pt → 11pt Bold
                    TextAlign = ContentAlignment.TopLeft,
                    Padding = new Padding(0, 2, 0, 0),
                    BackColor = Color.White
                };
                textLayout.Controls.Add(statusLabel, 0, 3);

                mainPanel.Controls.Add(textLayout);
                notificationForm.Controls.Add(mainPanel);
                
                // ✅ Form'u göster ve render'ı güncelle
                notificationForm.Show();
                notificationForm.Refresh();  // Hemen render et
                Application.DoEvents();      // Pending mesajları işle

                // 5 saniye sonra kapat
                System.Windows.Forms.Timer closeTimer = new System.Windows.Forms.Timer();
                closeTimer.Interval = 5000;
                closeTimer.Tick += (s, e) =>
                {
                    closeTimer.Stop();
                    closeTimer.Dispose();
                    notificationForm.Close();
                    notificationForm.Dispose();
                };
                closeTimer.Start();
            }
            catch (Exception ex)
            {
                _logger?.Error($"[NOTIFICATION] Error showing plate notification: {ex.Message}", ex);
            }
        }

        #endregion
    }
}
