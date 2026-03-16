using System;
using System.Windows.Forms;
using System.Threading.Tasks;
using AlphaPTS.Services;
using AlphaPTS.Models;

namespace AlphaPTS.UI.Forms
{
    public partial class RssCameraIntegrationForm : Form
    {
        private RssCameraIntegrationManager _integrationManager;
        private Camera _currentCamera;
        private bool _isConnected;

        public RssCameraIntegrationForm()
        {
            InitializeComponent();
            _integrationManager = new RssCameraIntegrationManager();
            SetupEventHandlers();
        }

        private void SetupEventHandlers()
        {
            _integrationManager.OnStatusChanged += (s, status) =>
            {
                this.Invoke(() => lblStatus.Text = status);
            };

            _integrationManager.OnLog += (s, log) =>
            {
                this.Invoke(() => 
                {
                    rtbLog.AppendText(log + Environment.NewLine);
                    rtbLog.ScrollToCaret();
                });
            };

            _integrationManager.OnPlateDetected += (s, plateEvent) =>
            {
                this.Invoke(() =>
                {
                    lvPlates.Items.Insert(0, new ListViewItem(new[]
                    {
                        plateEvent.Timestamp.ToString("HH:mm:ss"),
                        plateEvent.PlateNumber,
                        $"{plateEvent.Confidence:P0}",
                        plateEvent.VehicleType ?? "-",
                        plateEvent.VehicleColor ?? "-"
                    }));
                });
            };

            _integrationManager.OnTriggerExecuted += (s, result) =>
            {
                this.Invoke(() =>
                {
                    var message = $"{result.PlateNumber} - {result.Status}";
                    if (result.VehicleInfo != null)
                        message += $" - {result.VehicleInfo.Name}";
                    
                    lblTriggerResult.Text = message;
                    lblTriggerResult.BackColor = result.TriggerExecuted 
                        ? System.Drawing.Color.LightGreen 
                        : System.Drawing.Color.LightCoral;
                });
            };

            _integrationManager.OnError += (s, ex) =>
            {
                this.Invoke(() =>
                {
                    MessageBox.Show($"Hata: {ex.Message}", "RssCamera Entegrasyonu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
            };
        }

        // UI Componentsları
        private Label lblStatus;
        private Label lblCameraName;
        private TextBox txtCameraName;
        private Label lblIpAddress;
        private TextBox txtIpAddress;
        private Label lblPort;
        private NumericUpDown nudPort;
        private Label lblUsername;
        private TextBox txtUsername;
        private Label lblPassword;
        private TextBox txtPassword;
        private Label lblBrand;
        private ComboBox cmbBrand;
        private Label lblChannel;
        private NumericUpDown nudChannel;
        private Button btnConnect;
        private Button btnDisconnect;
        private Button btnTest;
        private Label lblConnectionStatus;
        private Label lblTriggerResult;
        private ListView lvPlates;
        private RichTextBox rtbLog;
        private Button btnClear;

        private void InitializeComponent()
        {
            this.Text = "RssCamera Entegrasyonu";
            this.Size = new System.Drawing.Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;

            var panelTop = new Panel { Dock = DockStyle.Top, Height = 200, BorderStyle = BorderStyle.FixedSingle };
            var panelMiddle = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
            
            // Top Panel - Kamera Ayarları
            SetupTopPanel(panelTop);
            
            // Middle Panel - Plates + Log
            SetupMiddlePanel(panelMiddle);
            
            this.Controls.Add(panelMiddle);
            this.Controls.Add(panelTop);
        }

        private void SetupTopPanel(Panel panel)
        {
            var y = 10;
            const int labelWidth = 100;
            const int inputWidth = 150;
            const int lineHeight = 25;

            // Status
            lblStatus = new Label { Text = "Durum: Bağlı değil", Left = 10, Top = y, Width = 400, Height = lineHeight };
            panel.Controls.Add(lblStatus);
            y += lineHeight + 5;

            // Kamera Adı
            panel.Controls.Add(new Label { Text = "Adı:", Left = 10, Top = y, Width = labelWidth, Height = lineHeight });
            txtCameraName = new TextBox { Left = labelWidth + 10, Top = y, Width = inputWidth, Height = lineHeight };
            panel.Controls.Add(txtCameraName);

            panel.Controls.Add(new Label { Text = "IP:", Left = 400, Top = y, Width = 40, Height = lineHeight });
            txtIpAddress = new TextBox { Left = 440, Top = y, Width = inputWidth, Height = lineHeight };
            panel.Controls.Add(txtIpAddress);

            panel.Controls.Add(new Label { Text = "Port:", Left = 700, Top = y, Width = 40, Height = lineHeight });
            nudPort = new NumericUpDown { Left = 740, Top = y, Width = 60, Height = lineHeight, Value = 554 };
            panel.Controls.Add(nudPort);

            y += lineHeight + 5;

            // Username
            panel.Controls.Add(new Label { Text = "Kullanıcı:", Left = 10, Top = y, Width = labelWidth, Height = lineHeight });
            txtUsername = new TextBox { Left = labelWidth + 10, Top = y, Width = inputWidth, Height = lineHeight };
            panel.Controls.Add(txtUsername);

            panel.Controls.Add(new Label { Text = "Şifre:", Left = 400, Top = y, Width = 40, Height = lineHeight });
            txtPassword = new TextBox { Left = 440, Top = y, Width = inputWidth, Height = lineHeight, PasswordChar = '*' };
            panel.Controls.Add(txtPassword);

            panel.Controls.Add(new Label { Text = "Marka:", Left = 700, Top = y, Width = 40, Height = lineHeight });
            cmbBrand = new ComboBox { Left = 740, Top = y, Width = inputWidth, Height = lineHeight, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbBrand.Items.AddRange(new[] { "RssCamera", "Dahua", "Diğer" });
            cmbBrand.SelectedIndex = 0;
            panel.Controls.Add(cmbBrand);

            y += lineHeight + 5;

            // Channel
            panel.Controls.Add(new Label { Text = "Kanal:", Left = 10, Top = y, Width = labelWidth, Height = lineHeight });
            nudChannel = new NumericUpDown { Left = labelWidth + 10, Top = y, Width = 60, Height = lineHeight, Value = 1, Minimum = 1, Maximum = 16 };
            panel.Controls.Add(nudChannel);

            // Buttons
            btnTest = new Button { Text = "Test", Left = 400, Top = y, Width = 80, Height = lineHeight };
            btnTest.Click += BtnTest_Click;
            panel.Controls.Add(btnTest);

            btnConnect = new Button { Text = "Bağlan", Left = 490, Top = y, Width = 80, Height = lineHeight };
            btnConnect.Click += BtnConnect_Click;
            panel.Controls.Add(btnConnect);

            btnDisconnect = new Button { Text = "Kapat", Left = 580, Top = y, Width = 80, Height = lineHeight };
            btnDisconnect.Click += BtnDisconnect_Click;
            panel.Controls.Add(btnDisconnect);

            // Trigger Result
            y += lineHeight + 5;
            lblTriggerResult = new Label { Text = "Tetik: Beklemede", Left = 10, Top = y, Width = 400, Height = lineHeight, BackColor = System.Drawing.Color.LightGray, AutoSize = true };
            panel.Controls.Add(lblTriggerResult);
        }

        private void SetupMiddlePanel(Panel panel)
        {
            // Left side - Plates
            var panelLeft = new Panel { Dock = DockStyle.Left, Width = 500, BorderStyle = BorderStyle.FixedSingle };
            
            var label = new Label { Text = "Tespit Edilen Plakalar", Dock = DockStyle.Top, Height = 20 };
            panelLeft.Controls.Add(label);
            
            lvPlates = new ListView 
            { 
                Dock = DockStyle.Fill, 
                View = View.Details,
                FullRowSelect = true,
                GridLines = true
            };
            lvPlates.Columns.AddRange(new[]
            {
                new ColumnHeader { Text = "Zaman", Width = 80 },
                new ColumnHeader { Text = "Plaka", Width = 80 },
                new ColumnHeader { Text = "Güven", Width = 70 },
                new ColumnHeader { Text = "Tür", Width = 80 },
                new ColumnHeader { Text = "Renk", Width = 80 }
            });
            panelLeft.Controls.Add(lvPlates);
            
            // Right side - Log
            var panelRight = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
            
            var labelLog = new Label { Text = "Log", Dock = DockStyle.Top, Height = 20 };
            panelRight.Controls.Add(labelLog);
            
            rtbLog = new RichTextBox { Dock = DockStyle.Fill };
            panelRight.Controls.Add(rtbLog);
            
            btnClear = new Button { Text = "Temizle", Dock = DockStyle.Bottom, Height = 30 };
            btnClear.Click += (s, e) => rtbLog.Clear();
            panelRight.Controls.Add(btnClear);
            
            panel.Controls.Add(panelRight);
            panel.Controls.Add(panelLeft);
        }

        private async void BtnTest_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ValidateInputs())
                    return;

                var camera = GetCameraFromInputs();
                btnTest.Enabled = false;
                lblStatus.Text = "Test yapılıyor...";

                var result = await _integrationManager.TestCameraAsync(camera);

                var message = $"HTTP: {(result.HttpConnectionSuccess ? "✓" : "✗")}\n" +
                             $"RTSP: {(result.RtspConnectionSuccess ? "✓" : "✗")}\n" +
                             $"Snapshot: {(result.SnapshotSuccess ? "✓" : "✗")}";

                MessageBox.Show(message, "Test Sonucu");
                lblStatus.Text = result.IsSuccessful ? "Test: Başarılı" : "Test: Başarısız";
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Parametre Hatası: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem Hatası: {ex.Message}");
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show($"Ağ/Dosya Hatası: {ex.Message}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}");
            }
            finally
            {
                btnTest.Enabled = true;
            }
        }

        private async void BtnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ValidateInputs())
                    return;

                var camera = GetCameraFromInputs();
                _currentCamera = camera;
                btnConnect.Enabled = false;

                var success = await _integrationManager.InitializeAsync(camera);
                if (success)
                {
                    _isConnected = true;
                    btnConnect.Text = "Bağlı";
                    btnConnect.Enabled = false;
                    btnDisconnect.Enabled = true;
                }
                else
                {
                    MessageBox.Show("Bağlantı başarısız", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    btnConnect.Enabled = true;
                }
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem Hatası: {ex.Message}");
                btnConnect.Enabled = true;
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show($"Ağ/Dosya Hatası: {ex.Message}");
                btnConnect.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}");
                btnConnect.Enabled = true;
            }
        }

        private void BtnDisconnect_Click(object sender, EventArgs e)
        {
            _integrationManager.Stop();
            _isConnected = false;
            btnConnect.Text = "Bağlan";
            btnConnect.Enabled = true;
            btnDisconnect.Enabled = false;
        }

        private bool ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(txtCameraName.Text) ||
                string.IsNullOrWhiteSpace(txtIpAddress.Text) ||
                string.IsNullOrWhiteSpace(txtUsername.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                MessageBox.Show("Tüm alanları doldurunuz", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private Camera GetCameraFromInputs()
        {
            return new Camera
            {
                Id = 1,
                Name = txtCameraName.Text,
                IpAddress = txtIpAddress.Text,
                Port = (int)nudPort.Value,
                Channel = (int)nudChannel.Value,
                Username = txtUsername.Text,
                Password = txtPassword.Text,
                Brand = cmbBrand.SelectedItem?.ToString() ?? "RssCamera",
                IsActive = true
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _integrationManager?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
