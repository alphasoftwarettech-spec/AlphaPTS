using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Globalization;
using System.Data.SqlClient;
using System.Threading.Tasks;
using AlphaPTS.Services;
using AlphaPTS.Models;
using AlphaPTS.Data;
using AlphaPTS.UI.Services;
using AlphaPTS.License;
using AlphaPTS.Core.Interfaces;
using AlphaPTS.Core.Infrastructure;
using AlphaPTS.Core.Infrastructure.Events;
using static AlphaPTS.Services.PermissionKeys;


namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2 : Form
    {

        private MultiCameraManager _multiCameraManager;
        private CameraRepository _cameraRepository;
        private PlateRepository _plateRepository;
        private AccessLogRepository _logRepository;
        private QuotaRepository _quotaRepository;
        private UnknownVehicleRepository _unknownVehicleRepository;
        private DatabaseHelper _db;
        private CameraHotkeyManager _hotkeyManager;
        private User _currentUser;
        private AuthorizationService _authService;
        
        // ✅ Refactored Services (Phase 2)
        private ILogger _logger;
        private IEventBus _eventBus;
        private CameraStreamingService _cameraStreamingService;
        private PlateEventService _plateEventService;
        private UIStateManager _uiStateManager;
        
        // Mükerrer plaka deduplikasyonu
        private Dictionary<string, DateTime> _lastPlateTimestamps = new Dictionary<string, DateTime>();
        private readonly object _plateCacheLock = new object();

        private TableLayoutPanel cameraGridPanel;
        private Dictionary<int, Panel> cameraPanels = new Dictionary<int, Panel>();
         private Dictionary<int, PictureBox> cameraPictureBoxes = new Dictionary<int, PictureBox>();
         private Dictionary<int, PictureBox> cameraVehicleImageBoxes = new Dictionary<int, PictureBox>();
         private Dictionary<int, Label> cameraPlateLabels = new Dictionary<int, Label>();
         private Dictionary<int, Label> cameraHeaderLabels = new Dictionary<int, Label>();  // ✅ Kamera başlık labelları
         private Dictionary<int, RTSPStreamViewer> _rtspViewers = new Dictionary<int, RTSPStreamViewer>();
        private ListView plateEventList;
        private Label statusLabel;
        private Label lblUserCaption;
        private Label lblUserValue;
        private Label lblRoleCaption;
        private Label lblRoleValue;
        private Label lblDateValue;
        private Label lblTimeValue;
        private Timer _dateTimer;
        private Button btnCameraSettings;
        private Button btnManagePlates;
        private Button btnViewLogs;

        private Button btnSettings;
        private Label lblTotalToday;
        private Label lblAuthorizedToday;
        private Label lblRejectedToday;
        private Label lblUnknownVehiclesToday;
        private Label lblNoPermissionToday;
        private Label lblSystemBlockedToday;
        private Label lblExcessPassesToday;
        
        // Lisans Uyarısı - Sol üst köşe
        private Label lblLicenseWarning;
        
        // Acil Durum
        private Panel emergencyPanel;
        private Button btnEmergencyToggle;
        private Button btnEmergency;
        private bool isEmergencyPanelVisible = false;
        private bool isEmergencyModeActive = false;
        private System.Windows.Forms.Timer emergencyTimer;

        // Kapasite Yönetimi
        private Label lblCapacityStatus;
        private Label lblCapacityNumbers;
        private Panel capacityPanel;
        private int _parkingCapacity = 300; // Varsayılan kapasite
        private int _currentVehicleCount = 0;
        private System.Windows.Forms.Timer capacityUpdateTimer;

        // ✅ İstatistik cache - performans optimizasyonu
        private DateTime _lastStatisticsUpdate = DateTime.MinValue;
        private const int STATISTICS_CACHE_SECONDS = 5; // 5 saniyede bir güncelle
        private bool _statisticsUpdatePending = false;

        // ✅ Kapasite grubu cache - timer her çalıştığında DB hit önleme
        private bool _capacityGroupEnabledCache = false;
        private DateTime _capacityGroupCacheTime = DateTime.MinValue;
        private const int CAPACITY_GROUP_CACHE_SECONDS = 30; // 30 saniyede bir kontrol

        public MainFormV2()
        {
            try
            {
                // Sanal makine check - VM ise kapanmalı
                if (AlphaPTS.License.HardwareIdentifier.IsVirtualMachine)
                {
                    MessageBox.Show(
                        "❌ Sanal makinede çalıştırma desteklenmiyor!\n\n" +
                        "Lisans yalnızca fiziksel bilgisayarlarda geçerlidir.\n\n" +
                        "Sistem kapatılacaktır.",
                        "Sanal Makine Algılandı",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Stop
                    );
                    // Lisansı revoke et
                    try
                    {
                        AlphaPTS.License.LicenseManager.DeleteLicenseFromRegistry();
                    }
                    catch { }
                    
                    this.Visible = false;
                    System.Environment.Exit(1);
                    return;
                }
                
                // Ayarları yükle
                AppSettings.Instance.LoadFromDatabase();
                
                InitializeComponent();
                NormalizeMenuTexts();
                ApplyMenuIcons();
                
                // Lisans kontrolü Form Load'da yapılacak (async)
                this.Load += MainFormV2_Load;
                
                // Lisans heartbeat başlat (arka planda 24 saatte 1 kez API kontrol)
                try
                {
                    var heartbeat = AlphaPTS.License.LicenseHeartbeat.Current;
                    
                    // Heartbeat event'lerini dinle
                    heartbeat.HeartbeatComplete += (s, e) =>
                    {
                        try
                        {
                            // Form kapalıysa event'i ignore et
                            if (this.IsDisposed || !this.IsHandleCreated)
                                return;

                            // Lisans iptal edildiğinde
                              if (e.IsRevoked)
                              {
                                  _logger?.Warning("[HEARTBEAT_EVENT] License revoked by admin");
                                  
                                  // Registry'den lisansı sil
                                  try
                                  {
                                      AlphaPTS.License.LicenseManager.DeleteLicenseFromRegistry();
                                  }
                                  catch (UnauthorizedAccessException) { }
                                  catch (System.Security.SecurityException) { }
                                  
                                  // UI'da uyarı göster (form disposed değilse)
                                  if (!this.IsDisposed && this.IsHandleCreated)
                                  {
                                      try
                                      {
                                          this.Invoke((Action)(() =>
                                          {
                                              try
                                              {
                                                  MessageBox.Show(
                                                      "Lisanınız yönetici tarafından iptal edilmiştir.\n\nSistem kapatılacaktır.",
                                                      "⚠️ Lisans İptali",
                                                      MessageBoxButtons.OK,
                                                      MessageBoxIcon.Warning
                                                  );
                                              }
                                              catch (ObjectDisposedException) { }
                                              catch (InvalidOperationException) { }
                                              
                                              try
                                              {
                                                  // Kameraları durdur ve programı kapat
                                                  heartbeat.Stop();
                                                  this.Close();
                                              }
                                              catch (ObjectDisposedException) { }
                                              catch (InvalidOperationException) { }
                                          }));
                                      }
                                      catch (ObjectDisposedException) { }
                                      catch (InvalidOperationException) { }
                                  }
                              }
                             // Lisans süresinin dolması
                             else if (e.IsExpired)
                             {
                                 _logger?.Warning("[HEARTBEAT_EVENT] License expired");
                                 
                                 if (!this.IsDisposed && this.IsHandleCreated)
                                 {
                                     try
                                     {
                                         this.Invoke((Action)(() =>
                                         {
                                             try
                                             {
                                                 MessageBox.Show(
                                                     "Lisans süresi dolmuştur.\n\nYeni bir lisans gerekli.",
                                                     "⚠️ Lisans Süresi Doldı",
                                                     MessageBoxButtons.OK,
                                                     MessageBoxIcon.Warning
                                                 );
                                             }
                                             catch (ObjectDisposedException) { }
                                             catch (InvalidOperationException) { }
                                             
                                             try
                                             {
                                                 heartbeat.Stop();
                                                 this.Close();
                                             }
                                             catch (ObjectDisposedException) { }
                                             catch (InvalidOperationException) { }
                                         }));
                                     }
                                     catch (ObjectDisposedException) { }
                                     catch (InvalidOperationException) { }
                                 }
                             }
                        }
                        catch (ObjectDisposedException ex)
                        {
                            _logger?.Error($"[HEARTBEAT_EVENT_ERROR] ObjectDisposed: {ex.Message}");
                        }
                        catch (InvalidOperationException ex)
                        {
                            _logger?.Error($"[HEARTBEAT_EVENT_ERROR] InvalidOperation: {ex.Message}");
                        }
                        catch (Exception ex)
                        {
                            _logger?.Error($"[HEARTBEAT_EVENT_ERROR] {ex.Message}");
                        }
                    };
                    
                    heartbeat.Start();
                }
                catch (InvalidOperationException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[HEARTBEAT_INIT_ERROR] InvalidOperation: {ex.Message}");
                }
                catch (NullReferenceException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[HEARTBEAT_INIT_ERROR] NullReference: {ex.Message}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[HEARTBEAT_INIT_ERROR] {ex.Message}");
                }
                
                _logger?.Info("[STARTUP] Initializing services...");
                InitializeServices();
                _logger?.Info("[STARTUP] Setting up event handlers...");
                SetupEventHandlers();
                _logger?.Info("[STARTUP] Loading cameras...");
                LoadCameras();  // ✅ Synchronous - kameralar hemen yüklenir
                _logger?.Info("[STARTUP] Checking license warning...");
                CheckAndShowLicenseWarning();
                _logger?.Info("[STARTUP] Initialization complete!");
                InitDateTimeTimer();
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[STARTUP_ERROR] Invalid operation during initialization: {ex.Message}");
                MessageBox.Show($"Başlangıç hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Configuration.ConfigurationErrorsException ex)
            {
                _logger?.Error($"[STARTUP_ERROR] Configuration error: {ex.Message}");
                MessageBox.Show($"Yapılandırma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                _logger?.Error($"[STARTUP_ERROR] {ex.Message}\n{ex.StackTrace}");
                MessageBox.Show($"Başlangıç hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // CheckLicenseStatus, VerifyLicenseOnlineAtStartup moved to MainFormV2.License.cs

        private void InitializeComponent()
        {
            this.Text = "AlphaPTS - Plaka Tanıma Sistemi";
            this.Size = new Size(1600, 1000);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Color.FromArgb(245, 245, 245);
            this.KeyPreview = true;
            this.KeyDown += MainFormV2_KeyDown;

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(10)
            };

            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));      // Menü
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));    // Kamera + İstatistik (yükseklik)
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));    // Alt Panel

            var topPanel = CreateTopPanel();
            mainLayout.Controls.Add(topPanel, 0, 0);

            var contentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            // ✅ ListView'ı biraz sola açtık: 70% kameralar, 30% Okunan Plakalar
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F));  // Kameralar (70%)
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));  // Okunan Plakalar (30%)

            cameraGridPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(230, 230, 230),
                Padding = new Padding(5),
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
                AutoSize = false,  // ✅ Auto-layout kapalı
                AutoSizeMode = AutoSizeMode.GrowAndShrink  // ✅ Custom layout kontrolü
            };

            var rightPanel = CreateRightPanel();
            
            contentLayout.Controls.Add(cameraGridPanel, 0, 0);
            contentLayout.Controls.Add(rightPanel, 1, 0);

            mainLayout.Controls.Add(contentLayout, 0, 1);

            var bottomPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.FromArgb(245, 245, 245),
                Margin = new Padding(0)
            };
            bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            bottomPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            statusLabel = new Label
            {
                Dock = DockStyle.Fill,
                Visible = false
            };

            var userPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(4, 5, 0, 5),
                Margin = new Padding(0),
                AutoSize = false
            };

            var userIcon = new PictureBox
            {
                Width = 32,
                Height = 32,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = LoadIcon("Kullanıcı.png"),
                Margin = new Padding(0, 0, 5, 0)
            };

            lblUserCaption = new Label
            {
                Text = "Kullanıcı:",
                ForeColor = Color.RoyalBlue,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 0, 5, 0)
            };

            lblUserValue = new Label
            {
                ForeColor = Color.DarkRed,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 0, 15, 0),
                Text = "(Giriş yok)"
            };

            var roleIcon = new PictureBox
            {
                Width = 32,
                Height = 32,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = LoadIcon("Yetki.png"),
                Margin = new Padding(0, 0, 5, 0)
            };

            lblRoleCaption = new Label
            {
                Text = "Yetki:",
                ForeColor = Color.RoyalBlue,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 0, 5, 0)
            };

            lblRoleValue = new Label
            {
                ForeColor = Color.DarkRed,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Text = "-"
            };

            userPanel.Controls.Add(userIcon);
            userPanel.Controls.Add(lblUserCaption);
            userPanel.Controls.Add(lblUserValue);
            userPanel.Controls.Add(roleIcon);
            userPanel.Controls.Add(lblRoleCaption);
            userPanel.Controls.Add(lblRoleValue);

            var dateWrapper = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 15, 0),
                BackColor = Color.Transparent
            };

            var datePanel = new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 10, 0, 0),
                Margin = new Padding(0),
                Dock = DockStyle.Right
            };

            lblDateValue = new Label
            {
                ForeColor = Color.RoyalBlue,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(0, 0, 15, 0)
            };

            lblTimeValue = new Label
            {
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(0, 0, 0, 0)
            };

            datePanel.Controls.Add(lblDateValue);
            datePanel.Controls.Add(lblTimeValue);

            bottomPanel.Controls.Add(userPanel, 0, 0);
            var spacer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };
            bottomPanel.Controls.Add(spacer, 1, 0);

            dateWrapper.Controls.Add(datePanel);

            bottomPanel.Controls.Add(dateWrapper, 2, 0);

            mainLayout.Controls.Add(bottomPanel, 0, 2);

            this.Controls.Add(mainLayout);
        }

        // CreateTopPanel, CreateButton, CreateRightPanel moved to MainFormV2.Layout.cs

        // CreateRightPanel, CreateEmergencyPanel, CreateCapacityPanel moved to MainFormV2.Layout.cs
        // LoadParkingCapacity, CapacityUpdateTimer_Tick, UpdateCapacityDisplay, UpdateCapacityUI, GetCurrentVehicleCount, IsParkingFull, RefreshCapacity moved to MainFormV2.Capacity.cs
        // CreateStatsPanel moved to MainFormV2.Layout.cs

        private void InitializeServices()
        {
            _db = new DatabaseHelper();
            
            // ✅ CameraRepository oluştur (License validator olmadan)
            _cameraRepository = new CameraRepository(_db);
            
            // TODO: License validator ekleme sonrası enable et (AlphaPTS.Core DLL rebuild sonrası)
            // var licenseInitializer = new LicenseInitializer();
            // LicenseValidator licenseValidator = null;
            // if (licenseInitializer.Initialize())
            // {
            //     var licenseData = licenseInitializer.GetCurrentLicense();
            //     if (licenseData != null)
            //     {
            //         licenseValidator = new LicenseValidator(licenseData, _cameraRepository);
            //     }
            // }
            
            _plateRepository = new PlateRepository(_db);
            _logRepository = new AccessLogRepository(_db);
            _quotaRepository = new QuotaRepository(_db);
            _unknownVehicleRepository = new UnknownVehicleRepository(_db.ConnectionString);

            // ✅ AuthorizationService'i initialize et
            var userRepository = new UserRepository(_db);
            _authService = new AuthorizationService(userRepository);

            _multiCameraManager = new MultiCameraManager(
                _cameraRepository,
                _logRepository,
                _plateRepository,
                _quotaRepository,
                _unknownVehicleRepository
            );

            if (AppSettings.Instance.KeyboardShortcutsEnabled)
            {
                _hotkeyManager = new CameraHotkeyManager();
                _hotkeyManager.OnCameraTrigger += HotkeyManager_OnCameraTrigger;
                _hotkeyManager.OnF1Pressed += HotkeyManager_OnF1Pressed;  // ✨ F1 Manuel Tetik
            }
            
            // ✅ Phase 2: Initialize refactored services
            InitializeRefactoredServices();
        }
        
        /// <summary>
        /// Initialize the new refactored services (Phase 2)
        /// </summary>
        private void InitializeRefactoredServices()
        {
            try
            {
                // Logger and EventBus
                _logger = new FileLogger("MainFormV2");
                _eventBus = new EventBus();
                
                // Camera Streaming Service
                _cameraStreamingService = new CameraStreamingService(
                    _cameraRepository,
                    _multiCameraManager,
                    _logger,
                    _eventBus
                );
                
                // Plate Event Service
                _plateEventService = new PlateEventService(
                    _plateRepository,
                    _logger,
                    _eventBus
                );
                
                // UI State Manager
                _uiStateManager = new UIStateManager(this, _logger);
            }
            catch (ArgumentNullException ex)
            {
                _logger?.Error($"Refactored services initialization failed - null argument: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"Refactored services initialization failed - invalid operation: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"Refactored services initialization failed: {ex.Message}");
            }
        }

        private void SetupEventHandlers()
        {
            _multiCameraManager.OnCameraStatusChanged += MultiCameraManager_OnCameraStatusChanged;
            _multiCameraManager.OnPlateRecognized += MultiCameraManager_OnPlateRecognized;
            _multiCameraManager.OnAccessDecision += MultiCameraManager_OnAccessDecision;
            _multiCameraManager.OnUnknownVehicleDetected += MultiCameraManager_OnUnknownVehicleDetected;
            _multiCameraManager.OnEmergencyModeChanged += MultiCameraManager_OnEmergencyModeChanged;

            // ✅ Yön filtreleme - ListView'e eklenen plakalarla cache'i senkronize et
            if (_plateEventService != null)
            {
                _plateEventService.OnPlateAddedToListView += (s, e) =>
                {
                    if (plateEventList != null && !plateEventList.IsDisposed && plateEventList.Items.Count > 0)
                    {
                        var items = new List<ListViewItem>();
                        foreach (ListViewItem item in plateEventList.Items)
                        {
                            items.Add(item);
                        }
                        UpdatePlatesCache(items);
                    }
                };
            }

             this.FormClosing += MainFormV2_FormClosing;
            LoadTodayStatistics();
        }
        
        /// <summary>
        /// Form yüklendikten sonra lisans kontrolü yap (async - UI donmaz)
        /// </summary>
        private async void MainFormV2_Load(object sender, EventArgs e)
        {
            try
            {
                // Form görünür olduktan sonra lisans kontrolü yap
                await Task.Run(() => CheckLicenseStatus());
            }
            catch (Exception ex)
            {
                _logger?.Error($"[FORM_LOAD] License check error: {ex.Message}");
            }
        }

        // InitDateTimeTimer, UpdateDateTimeLabel, UpdateUserInfoLabel moved to MainFormV2.DateTime.cs
        // BuildCameraGrid, CalculatePanelHeight, CalculatePanelWidth, CalculateGridLayout moved to MainFormV2.Camera.cs
        // CreateCameraPanel moved to MainFormV2.Layout.cs
        // ConnectAllCameras, StartRssCameraRtspStream, ShowNoCameraMessage, MultiCameraManager_OnCameraStatusChanged moved to MainFormV2.Camera.cs
        // MultiCameraManager_OnPlateRecognized, MultiCameraManager_OnAccessDecision, MultiCameraManager_OnUnknownVehicleDetected, MultiCameraManager_OnEmergencyModeChanged moved to MainFormV2.EventHandlers.cs

        // Statistics methods moved to MainFormV2.Statistics.cs

        private void UpdateStatus(string message)
        {
            // ✅ Phase 2: UIStateManager kullan
            if (_uiStateManager != null)
            {
                _uiStateManager.UpdateStatus(statusLabel, message);
            }
            else
            {
                // Fallback
                if (InvokeRequired)
                {
                    Invoke(new Action(() => UpdateStatus(message)));
                    return;
                }
                statusLabel.Text = $"{DateTime.Now:HH:mm:ss} - {message}";
            }
        }

        // HotkeyManager_OnF1Pressed, HotkeyManager_OnCameraTrigger moved to MainFormV2.Hotkeys.cs
        // PlatesList_MouseClick, MnuEditPlate_Click, MnuOpenBarrier_Click, MnuAddToWhitelist_Click, MnuAddGuestVehicle_Click, OpenBarrierForCamera, BtnUsersMenu_Click2, GetTransitionGroupForPlate moved to MainFormV2.ContextMenu.cs
        // MainFormV2_FormClosing, BackgroundCleanup moved to MainFormV2.FormLifecycle.cs
        
        // LoadVehicleImageAsync moved to MainFormV2.EventHandlers.cs

        /// <summary>
        /// Kapasite kontrolü aktif olan bir grup var mı kontrol et
        /// </summary>
        private bool IsAnyCapacityGroupEnabled()
        {
            try
            {
                string connStr = System.Configuration.ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
                if (string.IsNullOrEmpty(connStr)) return false;

                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    // Check if KapasiteAktifMi column exists
                    string checkColumnQuery = @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS 
                        WHERE TABLE_NAME = 'CapacityGroups' AND COLUMN_NAME IN ('KapasiteAktifMi', 'IsCapacityEnabled')";
                    
                    using (var cmd = new SqlCommand(checkColumnQuery, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        if (result == null || Convert.ToInt32(result) == 0)
                            return false;
                    }

                    // Check if any capacity group is enabled
                    string query = @"SELECT COUNT(*) FROM CapacityGroups 
                        WHERE IsActive = 1 AND (KapasiteAktifMi = 1 OR IsCapacityEnabled = 1)";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        return result != null && Convert.ToInt32(result) > 0;
                    }
                }
            }
            catch (SqlException ex)
            {
                _logger?.Error($"[CAPACITY CHECK] SQL error: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                _logger?.Error($"[CAPACITY CHECK] Error: {ex.Message}");
                return false;
            }
        }
        // CreateLicenseFile, GetDeviceUniqueId, GetMacAddress, VerifyLicenseOnlineAtStartup moved to MainFormV2.License.cs
        // PlayAlarmSound, ShowBlacklistAlert moved to MainFormV2.EventHandlers.cs

        /// <summary>
        /// Forma giriş için oturum kontrol - giriş yapılmamışsa OperatorLoginForm göster
        /// </summary>
        private bool CheckUserLogin(string formName)
        {
            var db = new DatabaseHelper();
            
            // Giriş formu göster
            var loginForm = new OperatorLoginForm(db, null);
            
            if (loginForm.ShowDialog() == DialogResult.OK && loginForm.LoggedInUser != null)
            {
                // ✅ Giriş başarılı
                return true;
            }
            
            // ❌ Giriş iptal edildi
            MessageBox.Show($"{formName} erişimi için giriş yapmanız gerekiyor.", 
                "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        // OpenFullscreenCamera, FullscreenExitKeyHandler, CloseFullscreenCamera moved to MainFormV2.Camera.cs
        // OpenVehicleImageViewer moved to MainFormV2.EventHandlers.cs
        // UpdateSignalIndicator and FindSignalIndicator moved to MainFormV2.Camera.cs
        // PlatesList_DrawColumnHeader, PlatesList_DrawSubItem moved to MainFormV2.Layout.cs

        /// <summary>
        /// Lisans uyarısını kontrol et ve göster (1 ay kala)
        /// </summary>
        private void CheckAndShowLicenseWarning()
        {
            try
            {
                // License label varsa oluştur
                if (lblLicenseWarning == null)
                {
                    lblLicenseWarning = new Label
                    {
                        Name = "lblLicenseWarning",
                        AutoSize = false,
                        Height = 40,
                        BackColor = Color.FromArgb(255, 200, 0), // Sarı uyarı rengi
                        ForeColor = Color.Black,
                        Font = new Font("Arial", 10, FontStyle.Bold),
                        TextAlign = ContentAlignment.MiddleCenter,
                        Visible = false,
                        Dock = DockStyle.Top
                    };
                    this.Controls.Add(lblLicenseWarning);
                    this.Controls.SetChildIndex(lblLicenseWarning, 0);
                }

                var license = AlphaPTS.License.LicenseManager.CheckLicenseFromRegistry();
                if (license == null)
                    return;

                if (!DateTime.TryParse(license.supportEndDate, out DateTime supportEnd))
                    return;

                var now = DateTime.Now;
                var daysRemaining = (supportEnd - now).TotalDays;

                // 30 gün kaldıysa uyarı göster
                if (daysRemaining > 0 && daysRemaining <= 30)
                {
                    int daysInt = (int)Math.Ceiling(daysRemaining);
                    string warningText = daysInt == 1
                        ? "⚠️ Destek Süreniz 1 Gün Kaldı - Yenileme Yapınız"
                        : $"⚠️ Destek Süreniz Bitmesine {daysInt} Gün Kaldı - Yenileme Yapınız";

                    lblLicenseWarning.Text = warningText;
                    lblLicenseWarning.Visible = true;
                    lblLicenseWarning.BringToFront();
                    
                    _logger?.Warning($"[LICENSE_WARNING] {warningText}");
                }
                else if (daysRemaining <= 0)
                {
                    lblLicenseWarning.Text = "❌ Destek Süresi Doldu - Lisans Yenilenmelidir";
                    lblLicenseWarning.BackColor = Color.FromArgb(255, 100, 100); // Kırmızı
                    lblLicenseWarning.Visible = true;
                    lblLicenseWarning.BringToFront();
                    
                    _logger?.Error("[LICENSE_ERROR] Support period expired");
                }
                else
                {
                    lblLicenseWarning.Visible = false;
                }
            }
            catch (Exception ex)
            {
                _logger?.Error($"[LICENSE_WARNING_ERROR] {ex.Message}");
            }
        }

    }

    // ✅ DoubleBuffered ListView - flickering önleme
    public class DoubleBufferedListView : ListView
    {
        public DoubleBufferedListView()
        {
            this.DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
    }
}

