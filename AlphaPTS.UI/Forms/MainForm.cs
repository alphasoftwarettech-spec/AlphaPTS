using System;
using System.Drawing;
using System.Windows.Forms;
using AlphaPTS.Services;
using AlphaPTS.Models;
using AlphaPTS.Data;

namespace AlphaPTS.UI.Forms
{
    public partial class MainForm : Form
    {
        private DahuaCameraService _cameraService;
        private AccessControlService _accessControlService;
        private PlateRepository _plateRepository;
        private AccessLogRepository _logRepository;
        private QuotaRepository _quotaRepository;
        private DatabaseHelper _db;

        private PictureBox videoPanel;
        private ListView plateEventList;
        private ListView recentLogsList;
        private Label statusLabel;
        private Button btnConnect;
        private Button btnStartVideo;
        private Button btnSubscribeEvents;
        private Button btnManagePlates;
        private Button btnViewLogs;
        private TextBox txtCameraIP;
        private TextBox txtUsername;
        private TextBox txtPassword;
        private NumericUpDown numPort;
        private GroupBox statsGroupBox;
        private Label lblTotalToday;
        private Label lblAuthorizedToday;
        private Label lblRejectedToday;

        public MainForm()
        {
            InitializeComponent();
            InitializeServices();
            SetupEventHandlers();
        }

        private void InitializeComponent()
        {
            this.Text = "AlphaPTS - Plaka Tanıma Sistemi";
            this.Size = new Size(1400, 900);
            this.StartPosition = FormStartPosition.CenterScreen;

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(10)
            };

            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 120F));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var controlPanel = CreateControlPanel();
            mainPanel.Controls.Add(controlPanel, 0, 0);
            mainPanel.SetColumnSpan(controlPanel, 2);

            videoPanel = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                BorderStyle = BorderStyle.Fixed3D,
                SizeMode = PictureBoxSizeMode.StretchImage
            };
            mainPanel.Controls.Add(videoPanel, 0, 1);

            var rightPanel = CreateRightPanel();
            mainPanel.Controls.Add(rightPanel, 1, 1);

            statusLabel = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                BackColor = Color.LightGray,
                Padding = new Padding(5),
                Text = "Hazır"
            };

            this.Controls.Add(mainPanel);
            this.Controls.Add(statusLabel);
        }

        private GroupBox CreateControlPanel()
        {
            var panel = new GroupBox
            {
                Text = "Kamera Kontrol",
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            layout.Controls.Add(new Label { Text = "IP:", AutoSize = true, Margin = new Padding(5, 7, 5, 5) });
            txtCameraIP = new TextBox { Width = 120, Text = "192.168.1.108" };
            layout.Controls.Add(txtCameraIP);

            layout.Controls.Add(new Label { Text = "Port:", AutoSize = true, Margin = new Padding(5, 7, 5, 5) });
            numPort = new NumericUpDown { Width = 70, Maximum = 65535, Value = 37777 };
            layout.Controls.Add(numPort);

            layout.Controls.Add(new Label { Text = "Kullanıcı:", AutoSize = true, Margin = new Padding(5, 7, 5, 5) });
            txtUsername = new TextBox { Width = 100, Text = "admin" };
            layout.Controls.Add(txtUsername);

            layout.Controls.Add(new Label { Text = "Şifre:", AutoSize = true, Margin = new Padding(5, 7, 5, 5) });
            txtPassword = new TextBox { Width = 100, Text = "admin123", UseSystemPasswordChar = true };
            layout.Controls.Add(txtPassword);

            btnConnect = new Button { Text = "Bağlan", Width = 100, Height = 30 };
            btnConnect.Click += BtnConnect_Click;
            layout.Controls.Add(btnConnect);

            btnStartVideo = new Button { Text = "Video Başlat", Width = 100, Height = 30, Enabled = false };
            btnStartVideo.Click += BtnStartVideo_Click;
            layout.Controls.Add(btnStartVideo);

            btnSubscribeEvents = new Button { Text = "Plaka Okuma Başlat", Width = 130, Height = 30, Enabled = false };
            btnSubscribeEvents.Click += BtnSubscribeEvents_Click;
            layout.Controls.Add(btnSubscribeEvents);

            btnManagePlates = new Button { Text = "Plaka Yönetimi", Width = 120, Height = 30 };
            btnManagePlates.Click += BtnManagePlates_Click;
            layout.Controls.Add(btnManagePlates);

            btnViewLogs = new Button { Text = "Logları Görüntüle", Width = 120, Height = 30 };
            btnViewLogs.Click += BtnViewLogs_Click;
            layout.Controls.Add(btnViewLogs);

            panel.Controls.Add(layout);
            return panel;
        }

        private TableLayoutPanel CreateRightPanel()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1
            };

            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 150F));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            statsGroupBox = CreateStatsPanel();
            panel.Controls.Add(statsGroupBox, 0, 0);

            var eventsGroup = new GroupBox { Text = "Plaka Tanıma Olayları", Dock = DockStyle.Fill };
            plateEventList = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true
            };
            plateEventList.Columns.Add("Zaman", 80);
            plateEventList.Columns.Add("Plaka", 90);
            plateEventList.Columns.Add("Renk", 60);
            plateEventList.Columns.Add("Durum", 100);
            eventsGroup.Controls.Add(plateEventList);
            panel.Controls.Add(eventsGroup, 0, 1);

            var logsGroup = new GroupBox { Text = "Son Erişim Logları", Dock = DockStyle.Fill };
            recentLogsList = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true
            };
            recentLogsList.Columns.Add("Zaman", 80);
            recentLogsList.Columns.Add("Plaka", 90);
            recentLogsList.Columns.Add("Durum", 80);
            recentLogsList.Columns.Add("Sebep", 150);
            logsGroup.Controls.Add(recentLogsList);
            panel.Controls.Add(logsGroup, 0, 2);

            return panel;
        }

        private GroupBox CreateStatsPanel()
        {
            var group = new GroupBox { Text = "Bugünkü İstatistikler", Dock = DockStyle.Fill };
            var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10) };

            lblTotalToday = new Label { Text = "Toplam: 0", Font = new Font("Arial", 10, FontStyle.Bold), AutoSize = true };
            lblAuthorizedToday = new Label { Text = "✅ İzinli: 0", ForeColor = Color.Green, AutoSize = true };
            lblRejectedToday = new Label { Text = "❌ Reddedilen: 0", ForeColor = Color.Red, AutoSize = true };

            layout.Controls.Add(lblTotalToday);
            layout.Controls.Add(lblAuthorizedToday);
            layout.Controls.Add(lblRejectedToday);

            group.Controls.Add(layout);
            return group;
        }

        private void InitializeServices()
        {
            _db = new DatabaseHelper();
            _plateRepository = new PlateRepository(_db);
            _logRepository = new AccessLogRepository(_db);
            _quotaRepository = new QuotaRepository(_db);

            _cameraService = new DahuaCameraService();
            _cameraService.Initialize();

            _accessControlService = new AccessControlService(
                _plateRepository,
                _logRepository,
                _quotaRepository,
                _cameraService
            );
        }

        private void SetupEventHandlers()
        {
            _cameraService.OnPlateRecognized += CameraService_OnPlateRecognized;
            _cameraService.OnConnectionStatusChanged += CameraService_OnConnectionStatusChanged;
            _cameraService.OnError += CameraService_OnError;

            _accessControlService.OnAccessDecisionMade += AccessControlService_OnAccessDecisionMade;
            _accessControlService.OnAccessLogged += AccessControlService_OnAccessLogged;

            this.FormClosing += MainForm_FormClosing;
            LoadTodayStatistics();
        }

        private void BtnConnect_Click(object sender, EventArgs e)
        {
            if (!_cameraService.IsConnected)
            {
                var camera = new Camera
                {
                    IpAddress = txtCameraIP.Text,
                    Port = (int)numPort.Value,
                    Username = txtUsername.Text,
                    Password = txtPassword.Text,
                    Channel = 0
                };

                if (_cameraService.Login(camera))
                {
                    btnConnect.Text = "Bağlantıyı Kes";
                    btnStartVideo.Enabled = true;
                    btnSubscribeEvents.Enabled = true;
                    UpdateStatus("Kameraya bağlanıldı");
                }
                else
                {
                    MessageBox.Show("Kameraya bağlanılamadı!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                _cameraService.Logout();
                btnConnect.Text = "Bağlan";
                btnStartVideo.Enabled = false;
                btnSubscribeEvents.Enabled = false;
                btnStartVideo.Text = "Video Başlat";
                btnSubscribeEvents.Text = "Plaka Okuma Başlat";
                UpdateStatus("Bağlantı kesildi");
            }
        }

        private void BtnStartVideo_Click(object sender, EventArgs e)
        {
            if (!_cameraService.IsPlayingLive)
            {
                if (_cameraService.StartLiveView(videoPanel.Handle, 0))
                {
                    btnStartVideo.Text = "Video Durdur";
                    UpdateStatus("Canlı video başlatıldı");
                }
            }
            else
            {
                _cameraService.StopLiveView();
                btnStartVideo.Text = "Video Başlat";
                videoPanel.Image = null;
                UpdateStatus("Canlı video durduruldu");
            }
        }

        private void BtnSubscribeEvents_Click(object sender, EventArgs e)
        {
            if (!_cameraService.IsSubscribedToEvents)
            {
                if (_cameraService.SubscribePlateRecognitionEvents(0))
                {
                    btnSubscribeEvents.Text = "Plaka Okuma Durdur";
                    UpdateStatus("Plaka okuma başlatıldı");
                }
            }
            else
            {
                _cameraService.StopPlateRecognitionEvents();
                btnSubscribeEvents.Text = "Plaka Okuma Başlat";
                UpdateStatus("Plaka okuma durduruldu");
            }
        }

        private void BtnManagePlates_Click(object sender, EventArgs e)
        {
            var form = new PlateManagementForm(_plateRepository, _quotaRepository);
            form.ShowDialog();
        }

        private void BtnViewLogs_Click(object sender, EventArgs e)
        {
            var form = new LogViewerForm(_logRepository);
            form.ShowDialog();
        }

        private void CameraService_OnPlateRecognized(object sender, PlateRecognitionEvent e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => CameraService_OnPlateRecognized(sender, e)));
                return;
            }

            var item = new ListViewItem(e.EventTime.ToString("HH:mm:ss"));
            item.SubItems.Add(e.PlateNumber);
            item.SubItems.Add(e.VehicleColor);
            item.SubItems.Add("İşleniyor...");
            plateEventList.Items.Insert(0, item);

            if (plateEventList.Items.Count > 50)
                plateEventList.Items.RemoveAt(plateEventList.Items.Count - 1);

            var decision = _accessControlService.ProcessPlateRecognition(e);
        }

        private void AccessControlService_OnAccessDecisionMade(object sender, AccessDecision e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => AccessControlService_OnAccessDecisionMade(sender, e)));
                return;
            }

            if (plateEventList.Items.Count > 0)
            {
                var item = plateEventList.Items[0];
                item.SubItems[3].Text = e.IsAuthorized ? "✅ İzinli" : "❌ Reddedildi";
                item.BackColor = e.IsAuthorized ? Color.LightGreen : Color.LightCoral;
            }

            UpdateStatus($"Plaka işlendi: {e.Reason} ({e.ProcessingTimeMs}ms)");
        }

        private void AccessControlService_OnAccessLogged(object sender, AccessLog e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => AccessControlService_OnAccessLogged(sender, e)));
                return;
            }

            var item = new ListViewItem(e.EventTime.ToString("HH:mm:ss"));
            item.SubItems.Add(e.PlateNumber);
            item.SubItems.Add(e.IsAuthorized ? "İzinli" : "Reddedildi");
            item.SubItems.Add(e.RejectionReason ?? "Bariyer açıldı");
            item.BackColor = e.IsAuthorized ? Color.LightGreen : Color.LightCoral;
            recentLogsList.Items.Insert(0, item);

            if (recentLogsList.Items.Count > 50)
                recentLogsList.Items.RemoveAt(recentLogsList.Items.Count - 1);

            LoadTodayStatistics();
        }

        private void CameraService_OnConnectionStatusChanged(object sender, string e)
        {
            UpdateStatus($"Bağlantı durumu: {e}");
        }

        private void CameraService_OnError(object sender, Exception e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => CameraService_OnError(sender, e)));
                return;
            }

            MessageBox.Show($"Hata: {e.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdateStatus($"Hata: {e.Message}");
        }

        private void LoadTodayStatistics()
        {
            var today = DateTime.Today;
            var stats = _accessControlService.GetStatistics(today, DateTime.Now);

            if (InvokeRequired)
            {
                Invoke(new Action(() =>
                {
                    lblTotalToday.Text = $"Toplam: {(stats.ContainsKey("Total") ? stats["Total"] : 0)}";
                    lblAuthorizedToday.Text = $"✅ İzinli: {(stats.ContainsKey("Authorized") ? stats["Authorized"] : 0)}";
                    lblRejectedToday.Text = $"❌ Reddedilen: {(stats.ContainsKey("Rejected") ? stats["Rejected"] : 0)}";
                }));
            }
            else
            {
                lblTotalToday.Text = $"Toplam: {(stats.ContainsKey("Total") ? stats["Total"] : 0)}";
                lblAuthorizedToday.Text = $"✅ İzinli: {(stats.ContainsKey("Authorized") ? stats["Authorized"] : 0)}";
                lblRejectedToday.Text = $"❌ Reddedilen: {(stats.ContainsKey("Rejected") ? stats["Rejected"] : 0)}";
            }
        }

        private void UpdateStatus(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateStatus(message)));
                return;
            }

            statusLabel.Text = $"{DateTime.Now:HH:mm:ss} - {message}";
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _cameraService?.Dispose();
        }
    }
}
