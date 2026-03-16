using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Data.SqlClient;
using AlphaPTS.Models;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2 : Form
    {
        #region UI Builder Methods

        private Panel CreateTopPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10),
                WrapContents = false,
                AutoScroll = true
            };

            var btnUsers = CreateButton(" Kullanıcı İşlemleri");
            layout.Controls.Add(btnUsers);
            btnUsers.Click += BtnUsersMenu_Click2;

            btnCameraSettings = CreateButton(" Kameralar");
            btnCameraSettings.Click += BtnCameraSettings_Click;
            layout.Controls.Add(btnCameraSettings);

            btnManagePlates = CreateButton("Abone İşlemleri");
            btnManagePlates.Click += BtnManagePlates_Click;
            layout.Controls.Add(btnManagePlates);

            var btnGuests = CreateButton("Misafir Araç");
            btnGuests.Click += BtnGuests_Click;
            layout.Controls.Add(btnGuests);

            // Tanımlamalar Menüsü
            var btnDefinitions = CreateButton(" Tanımlamalar");
            btnDefinitions.Click += BtnDefinitions_Click;
            layout.Controls.Add(btnDefinitions);

            var btnReports = CreateButton(" Raporlar");
            btnReports.Click += BtnReports_Click;
            layout.Controls.Add(btnReports);

            btnViewLogs = CreateButton(" Sistem Logu");
            btnViewLogs.Click += BtnViewLogs_Click;
            layout.Controls.Add(btnViewLogs);

            btnSettings = CreateButton(" Ayarlar");
            btnSettings.Click += BtnSettings_Click;
            layout.Controls.Add(btnSettings);

            panel.Controls.Add(layout);
            return panel;
        }

        private Button CreateButton(string text, Color backColor = default)
        {
            var btn = new Button
            {
                Text = text,
                Width = 170,
                Height = 45,
                BackColor = Color.FromArgb(245, 245, 245),
                ForeColor = Color.FromArgb(33, 37, 41),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(3)
            };

            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);

            return btn;
        }

        private Panel CreateRightPanel()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 4, // Resim paneli kaldırıldı
                ColumnCount = 1,
                BackColor = Color.FromArgb(245, 245, 245)
            };

            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 180F));  // ✅ 150→180 (3 satırı göstermek için)
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F)); // Acil Durum toggle satırı
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F)); // Kapasite paneli - AKTİF

            var statsGroup = CreateStatsPanel();
            panel.Controls.Add(statsGroup, 0, 0);

            var platesGroup = new GroupBox
            {
                Text = "🚗 Okunan Plakalar",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(33, 37, 41),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),  // ✅ 11 → 12
                BackColor = Color.White
            };

            var platesList = new DoubleBufferedListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                BackColor = Color.White,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),  // ✅ 12 → 13
                MultiSelect = false,
                AllowColumnReorder = false,
                OwnerDraw = true  // ✅ Custom drawing aktif
            };

            // ✅ Seçili item'ın vurgusunu göster
            platesList.ItemSelectionChanged += (s, e) =>
            {
                if (e.Item != null && e.IsSelected)
                {
                    e.Item.BackColor = Color.LightBlue;
                    e.Item.ForeColor = Color.Black;
                }
                else if (e.Item != null && !e.IsSelected)
                {
                    // Seçim kaldırıldığında orijinal rengi koru
                    // (renk zaten DrawSubItem'da ayarlanıyor)
                }
            };

            platesList.Columns.Add("Plaka", 140, HorizontalAlignment.Left);  // ✅ 100 → 140
            platesList.Columns.Add("Adı Soyadı", 120, HorizontalAlignment.Left);
            platesList.Columns.Add("Yön", 100, HorizontalAlignment.Center);
            platesList.Columns.Add("Saat", -2, HorizontalAlignment.Center);  // ✅ -2 = kalan alanı doldur

            platesList.MouseClick += PlatesList_MouseClick;
            platesList.ColumnClick += PlatesList_ColumnClick;  // ✅ Yön filtreleme - GİRİŞ/ÇIKIŞ/HEPSI döngüsü
            platesList.ColumnWidthChanging += PlatesList_ColumnWidthChanging;  // ✅ Sütun genişliği kilitle
            platesList.DrawColumnHeader += PlatesList_DrawColumnHeader;  // ✅ Header çiz
            platesList.DrawSubItem += PlatesList_DrawSubItem;  // ✅ SubItem custom drawing

            // Sağ tık menüsü ekle
            var platesContextMenu = new ContextMenuStrip();
            platesContextMenu.Font = new Font("Segoe UI", 10, FontStyle.Bold);

            var mnuEditPlate = new ToolStripMenuItem("✏️ Plakayı Düzenle");
            mnuEditPlate.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            mnuEditPlate.Click += MnuEditPlate_Click;
            platesContextMenu.Items.Add(mnuEditPlate);

            var mnuOpenBarrier = new ToolStripMenuItem("🚧 Kapı Aç");
            mnuOpenBarrier.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            mnuOpenBarrier.Click += MnuOpenBarrier_Click;
            platesContextMenu.Items.Add(mnuOpenBarrier);

            platesContextMenu.Items.Add(new ToolStripSeparator());

            var mnuAddToWhitelist = new ToolStripMenuItem("✅ Abone Olarak Kaydet");
            mnuAddToWhitelist.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            mnuAddToWhitelist.Click += MnuAddToWhitelist_Click;
            platesContextMenu.Items.Add(mnuAddToWhitelist);

            var mnuAddGuestVehicle = new ToolStripMenuItem("🚗 Misafir Araç Kaydet");
            mnuAddGuestVehicle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            mnuAddGuestVehicle.Click += MnuAddGuestVehicle_Click;
            platesContextMenu.Items.Add(mnuAddGuestVehicle);

            platesList.ContextMenuStrip = platesContextMenu;

            platesGroup.Controls.Add(platesList);
            panel.Controls.Add(platesGroup, 0, 1);
            this.plateEventList = platesList;

            // ✅ Phase 2: PlateEventService'e ListView kaydet
            _plateEventService?.RegisterPlateEventList(platesList);

            // Acil Durum Paneli
            var emergencyContainer = CreateEmergencyPanel();
            panel.Controls.Add(emergencyContainer, 0, 2);

            // KAPASİTE PANELİ - AKTİF
            var capacityPanel = CreateCapacityPanel();
            panel.Controls.Add(capacityPanel, 0, 3);

            return panel;
        }

        private Panel CreateEmergencyPanel()
        {
            // Ana konteyner
            var container = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 245, 245),
                Padding = new Padding(5, 0, 5, 5)
            };

            // Toggle butonu (ok işareti) - her zaman görünür
            btnEmergencyToggle = new Button
            {
                Text = "🚪 ACİL DURUM",
                Dock = DockStyle.Left,
                Width = 145,
                Height = 40,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = Color.FromArgb(52, 73, 94),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnEmergencyToggle.FlatAppearance.BorderSize = 0;
            btnEmergencyToggle.Click += BtnEmergencyToggle_Click;
            container.Controls.Add(btnEmergencyToggle);

            // Acil Durum butonu - başlangıçta gizli
            btnEmergency = new Button
            {
                Text = "🚨 BAŞLAT",
                Dock = DockStyle.Fill,
                Height = 40,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.FromArgb(192, 57, 43),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnEmergency.FlatAppearance.BorderSize = 0;
            btnEmergency.Click += BtnEmergency_Click;
            container.Controls.Add(btnEmergency);

            emergencyPanel = container;
            return container;
        }

        private Panel CreateCapacityPanel()
        {
            capacityPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(44, 62, 80),
                Padding = new Padding(10, 5, 10, 5),
                Visible = false // Başlangıçta gizli
            };

            // Sol: Durum etiketi (DOLU/BOŞ VAR)
            lblCapacityStatus = new Label
            {
                Text = "✅ BOŞ ALAN VAR",
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 180,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(46, 204, 113),
                TextAlign = ContentAlignment.MiddleLeft
            };
            capacityPanel.Controls.Add(lblCapacityStatus);

            // Sağ: Sayısal bilgi
            lblCapacityNumbers = new Label
            {
                Text = "İçerde: 0 / 300  |  Boş: 300",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleRight
            };
            capacityPanel.Controls.Add(lblCapacityNumbers);

            // Kapasite ayarını yükle
            LoadParkingCapacity();

            // Timer başlat - her 5 saniyede güncelle
            capacityUpdateTimer = new System.Windows.Forms.Timer();
            capacityUpdateTimer.Interval = 5000;
            capacityUpdateTimer.Tick += CapacityUpdateTimer_Tick;
            capacityUpdateTimer.Start();

            // İlk güncelleme
            UpdateCapacityDisplay();

            return capacityPanel;
        }

        private GroupBox CreateStatsPanel()
        {
            var group = new GroupBox
            {
                Text = "İstatistikler",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(33, 37, 41),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),  // ✅ 10 → 12
                BackColor = Color.White
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(15),
                AutoSize = false
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));  // 48 → 55 (Adı Soyadı genişlet)
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));  // 52 → 45 (Saat az kıs)
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 33F));  // ✅ AutoSize → Percent
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 33F));  // ✅ AutoSize → Percent
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 34F));  // ✅ AutoSize → Percent

            lblAuthorizedToday = new Label
            {
                Text = "✅ Abone Geçiş: 0",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),  // ✅ 12 → 11
                ForeColor = Color.FromArgb(39, 174, 96),
                AutoSize = true
            };

            lblExcessPassesToday = new Label
            {
                Text = "⚠️ Fazla Geçiş Alarm: 0",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),  // ✅ 12 → 11
                ForeColor = Color.FromArgb(241, 196, 15),
                AutoSize = true
            };

            lblNoPermissionToday = new Label
            {
                Text = "🚫 Geçiş Yetkisi yok: 0",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),  // ✅ 12 → 11
                ForeColor = Color.FromArgb(192, 57, 43),
                AutoSize = true
            };

            lblUnknownVehiclesToday = new Label
            {
                Text = "🚨 Tanımsız Araçlar: 0",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),  // ✅ 12 → 11
                ForeColor = Color.FromArgb(230, 126, 34),
                AutoSize = true
            };

            lblRejectedToday = new Label
            {
                Text = "❌ Kara Liste: 0",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),  // ✅ 12 → 11
                ForeColor = Color.FromArgb(231, 76, 60),
                AutoSize = true
            };

            lblTotalToday = new Label
            {
                Text = "🚗 Toplam Araç: 0",  // "Sayısı" kaldırıldı
                Font = new Font("Segoe UI", 11, FontStyle.Bold),  // ✅ 12 → 11
                ForeColor = Color.FromArgb(33, 37, 41),
                AutoSize = true  // Diğerleri gibi
            };

            // Sol sütun: 1. Abone Geçiş, 2. Tanımsız, 3. Geçiş Yetkisi yok
            layout.Controls.Add(lblAuthorizedToday, 0, 0);
            layout.Controls.Add(lblUnknownVehiclesToday, 0, 1);
            layout.Controls.Add(lblNoPermissionToday, 0, 2);

            // Sağ sütun: 1. Fazla Geçiş Alarm, 2. Kara Liste, 3. Toplam Araç Sayısı
            layout.Controls.Add(lblExcessPassesToday, 1, 0);
            layout.Controls.Add(lblRejectedToday, 1, 1);
            layout.Controls.Add(lblTotalToday, 1, 2);

            group.Controls.Add(layout);
            return group;
        }

        private Panel CreateCameraPanel(Camera camera)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = Padding.Empty,
                BackColor = Color.White
            };

            // ✅ Ana layout: 3 satır (Başlık + Stream/Vehicle + Status Bar)
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                BackColor = Color.White,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));   // Satır 0: Kamera Başlığı
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));   // Satır 1: Stream + Vehicle (dinamik)
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));   // ✅ Satır 2: Status Bar (yükseltildi 62→72)

            // ===== BAŞLIK: Kamera Adı =====
            var cameraHeaderPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,  // ✅ Beyaz zemin
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            var cameraNameLabel = new Label
            {
                Text = $"📹 {camera.Name}",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(0, 100, 0),  // ✅ Koyu yeşil
                Font = new Font("Segoe UI", 12, FontStyle.Bold),  // ✅ 10 → 12pt
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                Padding = new Padding(8, 0, 0, 0),  // Sol padding
                AutoSize = false,
                Tag = "cameraName"
            };

            cameraHeaderPanel.Controls.Add(cameraNameLabel);
             
             // ✅ Başlık labelini dictionary'ye ekle (güncellemeler için)
             cameraHeaderLabels[camera.Id] = cameraNameLabel;

             // ===== ÜSTSATIR: Stream + Vehicle =====
            var streamVehicleLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 2,
                BackColor = Color.White,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            // ✅ SPLIT LAYOUT: 50% Stream + 50% Araç Resmi (eşit oranlar)
            streamVehicleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); // Stream (canlı video)
            streamVehicleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); // Vehicle Resim (sadece resim)

            // Stream Panel
            var streamPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            var pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                SizeMode = PictureBoxSizeMode.StretchImage,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Tag = camera.Id
            };

            pictureBox.DoubleClick += (s, e) => OpenFullscreenCamera(camera.Id, camera.Name, camera.IpAddress, pictureBox);

            // ✅ SDK kameraları için zoom kontrol (mouse wheel)
            if (!camera.Brand?.Equals("RssCamera", StringComparison.OrdinalIgnoreCase) == true)
            {
                pictureBox.MouseEnter += (s, e) => pictureBox.Focus();
                pictureBox.MouseWheel += (s, e) =>
                {
                    if (_multiCameraManager != null)
                    {
                        int zoomDirection = e.Delta > 0 ? 1 : -1;
                        bool result = _multiCameraManager.ZoomCamera(camera.Id, zoomDirection);
                    }
                };
            }

            streamPanel.Controls.Add(pictureBox);

            // ✅ Vehicle Panel - SADECE RESİM (Zaman damgası resme yazılacak)
            var vehicleLayout = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BorderStyle = BorderStyle.FixedSingle
            };

            var vehicleImageBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.LightGray,  // Araç beklerken gri arka plan
                SizeMode = PictureBoxSizeMode.StretchImage,  // ✅ Tam çerçeveye sığ
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Tag = camera.Id
            };

            // ✅ Araç resmine zoom modu (double-click) ekle - Fullscreen viewer aç
            vehicleImageBox.DoubleClick += (s, e) => OpenVehicleImageViewer(camera.Id, camera.Name, vehicleImageBox);

            vehicleLayout.Controls.Add(vehicleImageBox);

            // streamVehicleLayout'a stream + vehicle ekle
            streamVehicleLayout.Controls.Add(streamPanel, 0, 0);
            streamVehicleLayout.Controls.Add(vehicleLayout, 1, 0);

            // ===== SATIR 1: STATUS BAR (2 SATIR) =====
            var statusBarPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,  // ✅ Saf beyaz (yeşil bar kaldırıldı)
                Margin = Padding.Empty,
                Padding = new Padding(2, 1, 2, 1),  // ✅ Padding azaltıldı (3,1 → 2,1)
                BorderStyle = BorderStyle.FixedSingle
            };

            var statusBarLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 5,  // ✅ 5 SÜTUN: Icon | Veri | Statü | Icon | Gap
                BackColor = Color.White,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            // Satır stilleri: 2 eşit satır
            statusBarLayout.RowStyles.Clear();
            statusBarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            statusBarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            // ✅ Sütun genişlikleri (5 sütun)
            statusBarLayout.ColumnStyles.Clear();
            statusBarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));   // Sütun 0: İcon1/icon2
            statusBarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));  // Sütun 1: Plaka/Saat
            statusBarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));   // Sütun 2: Adm1/msj icon
            statusBarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));  // Sütun 3: Statü Mesajı (130 → 140) - GEÇİŞ ONAYLANDI YAZISI ALTTA KALMASIN
            statusBarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));   // Sütun 4: Boş alan



            // ===== SÜTUN 4 (SATIR 0): ABONE BILGISI (ABONE ADI/TANÎMSIZ) =====
            var statusDutyLabel = new Label
            {
                Text = "",  // ✅ BAŞLANGIÇTA BOŞ - Plaka gelince doldurulacak
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(139, 0, 0),  // ✅ Koyu Kırmızı (DarkRed)
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                Padding = new Padding(5, 0, 0, 0),
                AutoSize = false,
                Tag = "statusDuty"
            };

            // ===== SÜTUN 0: PLAKA ICON (ÇOK KÜÇÜK) =====
            var statusPlateIconBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(1, 4, 3, 4),  // ✅ Sola çek (1px left, 3px right)
                Padding = Padding.Empty,
                Tag = "statusPlateIcon"
            };
            
            try
            {
                // ✅ İcon1.png'yi plaka satırında kullan
                var iconPath = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "Resources", "Icons", "İcon1.png");
                if (System.IO.File.Exists(iconPath))
                {
                    var img = Image.FromFile(iconPath);
                    var bitmap = new Bitmap(img);
                    // Arka planı transparent yap
                    bitmap.MakeTransparent(Color.FromArgb(255, 255, 255));   // Beyaz
                    bitmap.MakeTransparent(Color.FromArgb(192, 192, 192));   // Gri
                    statusPlateIconBox.Image = bitmap;
                }
            }
            catch { }

            // ===== SÜTUN 1 (SATIR 0): PLAKA NUMARASI =====
            var statusPlateLabel = new Label
            {
                Text = "---",
                Dock = DockStyle.Fill,
                ForeColor = Color.Red,  // ✅ Plaka kırmızı
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,  // ✅ Sola yasla (plaka yazılsın)
                Margin = Padding.Empty,
                Padding = new Padding(5, 0, 0, 0),  // Sol padding
                AutoSize = false,
                Tag = "statusPlateNumber"
            };

            // ===== SÜTUN 2 (SATIR 0): ARAÇ STATÜSÜ MESAJI (TANIMSIZ / ABONE ADI) =====
            var vehicleStatusLabel = new Label
            {
                Text = "",  // ✅ Başlangıçta boş (plaka geldiğinde doldurulacak)
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(0, 100, 0),  // ✅ Koyu yeşil
                Font = new Font("Segoe UI", 12, FontStyle.Bold),  // ✅ 9pt → 12pt (3pt daha büyük)
                TextAlign = ContentAlignment.MiddleLeft,  // ✅ Sola yasla (İCONUN SAĞINA)
                Margin = Padding.Empty,
                Padding = new Padding(3, 0, 2, 0),  // Padding azalt
                AutoSize = false,
                Tag = "vehicleStatus"
            };

            // ===== SÜTUN 1 (SATIR 1): SAAT =====
            var statusTimeLabel = new Label
            {
                Text = "",  // ✅ Başlangıçta boş (plaka geldiğinde doldurulacak)
                Dock = DockStyle.Fill,
                ForeColor = Color.Blue,  // ✅ Saat mavi
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,  // ✅ Sola yasla (saat yazılsın)
                Margin = Padding.Empty,
                Padding = new Padding(5, 0, 0, 0),  // Sol padding
                AutoSize = false,
                Tag = "statusTime"
            };

            // ===== SÜTUN 3 (SATIR 1): GEÇİŞ STATÜSÜ MESAJI (ONAYLANDI / TANIMSIZA AÇ) =====
            var transitStatusLabel = new Label
            {
                Text = "",  // ✅ Başlangıçta boş (plaka geldiğinde doldurulacak)
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(0, 100, 0),  // ✅ Koyu yeşil
                Font = new Font("Segoe UI", 12, FontStyle.Bold),  // ✅ 9pt → 12pt (3pt daha büyük)
                TextAlign = ContentAlignment.MiddleLeft,  // ✅ Sola yasla (İCONUN SAĞINA)
                Margin = Padding.Empty,
                Padding = new Padding(3, 0, 2, 0),  // Padding azalt
                AutoSize = false,
                Tag = "transitStatus"
            };

            // ===== SÜTUN 0 (SATIR 1): TAKVIM ICONU (SAAT - ÇOK KÜÇÜK) =====
            var calendarIconBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(1, 4, 3, 4),  // ✅ Sola çek (1px left, 3px right)
                Padding = Padding.Empty,
                Tag = "calendarIcon"
            };
            
            try
            {
                // ✅ icon2.png kullan (saat)
                var iconPath = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "Resources", "Icons", "icon2.png");
                if (System.IO.File.Exists(iconPath))
                {
                    var img = Image.FromFile(iconPath);
                    var bitmap = new Bitmap(img);
                    // Arka planı transparent yap
                    bitmap.MakeTransparent(Color.FromArgb(255, 255, 255));
                    bitmap.MakeTransparent(Color.FromArgb(192, 192, 192));
                    calendarIconBox.Image = bitmap;
                }
            }
            catch { }

            // ===== SÜTUN 3 (SATIR 0): DURUM ICONU (SAĞ TARAF) =====
            var statusDutyIconBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(0, 4, 4, 4),  // Sola al (left 0px, right 4px)
                Padding = Padding.Empty,
                Tag = "statusDutyIcon"
            };
            
            try
            {
                // ✅ Adm1.png kullan (durum iconu - sağ taraf)
                var iconPath = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "Resources", "Icons", "Adm1.png");
                if (System.IO.File.Exists(iconPath))
                {
                    var img = Image.FromFile(iconPath);
                    var bitmap = new Bitmap(img);
                    bitmap.MakeTransparent(Color.FromArgb(255, 255, 255));
                    bitmap.MakeTransparent(Color.FromArgb(192, 192, 192));
                    statusDutyIconBox.Image = bitmap;
                }
            }
            catch { }

            // ===== SÜTUN 3 (SATIR 1): SENARYO ICONU (SAĞ TARAF) =====
            var scenarioIconBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(0, 4, 4, 4),  // Sola al (left 0px, right 4px)
                Padding = Padding.Empty,
                Tag = "scenarioIcon"
            };
            
            try
            {
                // ✅ msj.png kullan (senaryo iconu - sağ taraf)
                var iconPath = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "Resources", "Icons", "msj.png");
                if (System.IO.File.Exists(iconPath))
                {
                    var img = Image.FromFile(iconPath);
                    var bitmap = new Bitmap(img);
                    bitmap.MakeTransparent(Color.FromArgb(255, 255, 255));
                    bitmap.MakeTransparent(Color.FromArgb(192, 192, 192));
                    scenarioIconBox.Image = bitmap;
                }
            }
            catch { }





            // ===== SÜTUN 4 (SATIR 1): SENARYO LABEL (KOYU YEŞİL + BOLD) =====
            var scenarioLabel = new Label
            {
                Text = "",  // ✅ BAŞLANGIÇTA BOŞ - Plaka gelince doldurulacak
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(0, 100, 0),  // ✅ Koyu Yeşil (DarkGreen)
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                Padding = new Padding(5, 0, 0, 0),
                AutoSize = false,
                Tag = "scenario"
            };



            // ✅ LAYOUT: 5 SÜTUN (İKON | VERİ | İKON | STATÜ | GAP)
            // SATIR 0: [İcon1] [PLAKA NO] [Adm1] [Tanımsız!] [boş]
            statusBarLayout.Controls.Add(statusPlateIconBox, 0, 0);       // Sütun 0: İcon1
            statusBarLayout.Controls.Add(statusPlateLabel, 1, 0);         // Sütun 1: Plaka numarası
            statusBarLayout.Controls.Add(statusDutyIconBox, 2, 0);        // Sütun 2: Adm1 icon (ORTAYA TAŞINDI)
            statusBarLayout.Controls.Add(vehicleStatusLabel, 3, 0);       // Sütun 3: Araç Statüsü (İCONUN SAĞINA)
            // Sütun 4: Boşluk
            
            // SATIR 1: [icon2] [SAATİ] [msj] [Geçiş Onaylandı!] [boş]
            statusBarLayout.Controls.Add(calendarIconBox, 0, 1);          // Sütun 0: icon2
            statusBarLayout.Controls.Add(statusTimeLabel, 1, 1);          // Sütun 1: Saat
            statusBarLayout.Controls.Add(scenarioIconBox, 2, 1);          // Sütun 2: msj icon (ORTAYA TAŞINDI)
            statusBarLayout.Controls.Add(transitStatusLabel, 3, 1);       // Sütun 3: Geçiş Statüsü (İCONUN SAĞINA)
            // Sütun 4: Boşluk

            statusBarPanel.Controls.Add(statusBarLayout);

            // ===== ANA PANELE EKLE =====
            mainLayout.Controls.Add(cameraHeaderPanel, 0, 0);    // Satır 0: Kamera Başlığı
            mainLayout.Controls.Add(streamVehicleLayout, 0, 1);  // Satır 1: Video + Araç Resmi
            mainLayout.Controls.Add(statusBarPanel, 0, 2);       // Satır 2: Status Bar

            panel.Controls.Add(mainLayout);

            // Referansları kaydet
            cameraPictureBoxes[camera.Id] = pictureBox;
            cameraVehicleImageBoxes[camera.Id] = vehicleImageBox;  // ✅ Araç resim paneli
            cameraPlateLabels[camera.Id] = statusPlateLabel;       // ✅ Status bar plaka

            // ✅ Servislere UI kontrolleri kaydet
            _cameraStreamingService?.RegisterCameraPictureBox(camera.Id, pictureBox);
            _plateEventService?.RegisterVehicleImageBox(camera.Id, vehicleImageBox);    // ✅ Araç resmi
            _plateEventService?.RegisterCameraPlateLabel(camera.Id, statusPlateLabel);  // ✅ Status bar plaka

            // ✅ UI Referansları
            var infoDictionary = new Dictionary<string, Control>
            {
                { "cameraName", cameraNameLabel },              // ✅ Kamera adı başlığı
                { "vehicleImageBox", vehicleImageBox },         // ✅ Araç resim (zaman damgası serviste yazılacak)
                { "statusPlateIcon", statusPlateIconBox },      // ✅ İcon1.png (plaka iconu)
                { "statusPlateNumber", statusPlateLabel },      // ✅ Plaka numarası (KIRMIZI)
                { "vehicleStatus", vehicleStatusLabel },        // ✅ Araç Statüsü (Tanımsız!)
                { "statusDutyIcon", statusDutyIconBox },        // ✅ Adm1.png (durum iconu - sağ taraf)
                { "calendarIcon", calendarIconBox },            // ✅ icon2.png (saat iconu)
                { "statusTime", statusTimeLabel },              // ✅ Saat (MAVİ)
                { "transitStatus", transitStatusLabel },        // ✅ Geçiş Statüsü (Ücresiz Geçişten Faydalandı!)
                { "scenarioIcon", scenarioIconBox }             // ✅ msj.png (senaryo iconu - sağ taraf)
            };
            panel.Tag = infoDictionary;

            return panel;
        }

        #endregion

        #region ListView Custom Drawing

        /// <summary>
        /// ✅ ListView Header Drawing
        /// </summary>
        private void PlatesList_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            try
            {
                e.DrawDefault = true;  // ✅ Default header çiz
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Debug($"[DRAW_HEADER] ObjectDisposed: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Debug($"[DRAW_HEADER] Error: {ex.Message}");
            }
        }

        /// <summary>
        /// ✅ ListView SubItem Custom Drawing - Yön sütununu renklendir
        /// </summary>
        private void PlatesList_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            try
            {
                // Default çiz
                e.DrawBackground();

                // Yön sütunuysa (index 2) renkli yaz
                Color textColor = Color.Black;
                if (e.ColumnIndex == 2)  // Yön sütunu
                {
                    if (e.SubItem.Text.Contains("▼"))
                        textColor = Color.Green;  // Giriş - yeşil
                    else if (e.SubItem.Text.Contains("▲"))
                        textColor = Color.Red;    // Çıkış - kırmızı
                }

                // Metin çiz
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter;
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.Item.Font, e.Bounds, textColor, flags);
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Debug($"[DRAW_SUBITEM] ObjectDisposed: {ex.Message}");
                e.DrawBackground();
            }
            catch (ArgumentException ex)
            {
                _logger?.Debug($"[DRAW_SUBITEM] Argument error: {ex.Message}");
                e.DrawBackground();
            }
            catch (Exception ex)
            {
                _logger?.Debug($"[DRAW_SUBITEM] Error: {ex.Message}");
                e.DrawBackground();
            }
        }

        /// <summary>
        /// ✅ Sütun Genişliği Kilitle - Manuel resize engelle
        /// </summary>
        private void PlatesList_ColumnWidthChanging(object sender, ColumnWidthChangingEventArgs e)
        {
            e.Cancel = true;
            e.NewWidth = plateEventList.Columns[e.ColumnIndex].Width;
        }

        #endregion
    }
}
