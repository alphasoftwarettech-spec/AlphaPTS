using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Data.Repositories;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;
using AlphaPTS.Models;
using AlphaPTS.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class CameraSettingsForm : Form
    {
        private readonly ICameraRepository _cameraRepository;
        private readonly SystemLogHelper _logHelper;
        private int _currentUserId = 1; // TODO: Get from session
        private string _currentUsername = "Admin"; // TODO: Get from session

        private ListView cameraListView;
        private TextBox txtName;
        private TextBox txtIP;
        private NumericUpDown numPort;
        private TextBox txtUsername;
        private TextBox txtPassword;
        private NumericUpDown numChannel;
        private TextBox txtLocation;
        private ComboBox cmbCameraType;
        private ComboBox cmbBrand;
        private CheckBox chkActive;
        private Button btnAdd;
        private Button btnUpdate;
        private Button btnDelete;
        private Button btnTest;
        private Button btnClear;
        private Camera selectedCamera;

        // ✨ HOTKEY FIELD'I
        private ComboBox cmbHotKey;

        public CameraSettingsForm(ICameraRepository cameraRepository, DatabaseHelper db = null)
        {
            _cameraRepository = cameraRepository;
            
            // Initialize logging
            var database = db ?? new DatabaseHelper();
            var logRepository = new SystemLogRepository(database);
            var logService = new SystemLogService(logRepository);
            _logHelper = new SystemLogHelper(logService);
            
            InitializeComponent();
            this.FormClosing += CameraSettingsForm_FormClosing;
            LoadCameras();
        }

        private void CameraSettingsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // ✅ Dialog result set et (MainFormV2'de LoadCameras() çağrılması için)
            this.DialogResult = DialogResult.OK;
            
            // NOT: MainFormV2.BtnCameraSettings_Click'te LoadCameras() zaten çağrılacak
            // Double call'dan kaçınmak için burada çağırmıyoruz
        }

        private void InitializeComponent()
        {
            this.Text = "Kamera Ayarları";
            this.Size = new Size(1100, 600); // Genişletildi
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(245, 245, 245);
            this.FormBorderStyle = FormBorderStyle.FixedSingle; // Sabit boyut
            this.MaximizeBox = false; // Büyütme butonu gizli

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10)
            };

            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); // %60 -> %50
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F)); // %40 -> %50 (Forma daha fazla yer)

            var listGroup = new GroupBox
            {
                Text = "📹 Kayıtlı Kameralar",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(33, 37, 41),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = Color.White
            };

            cameraListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                BackColor = Color.White,
                ForeColor = Color.Black
            };

            cameraListView.Columns.Add("ID", 0);
            cameraListView.Columns.Add("Kamera Adı", 150);
            cameraListView.Columns.Add("IP Adresi", 120);
            cameraListView.Columns.Add("Port", 60);
            cameraListView.Columns.Add("Kanal", 50);
            cameraListView.Columns.Add("Tip", 80);
            cameraListView.Columns.Add("Konum", 120);
            cameraListView.Columns.Add("F Tuşu", 60);
            cameraListView.Columns.Add("Durum", 80);
            cameraListView.Columns[0].Width = 0;
            cameraListView.SelectedIndexChanged += CameraListView_SelectedIndexChanged;

            listGroup.Controls.Add(cameraListView);
            mainLayout.Controls.Add(listGroup, 0, 0);

            var formPanel = CreateFormPanel();
            mainLayout.Controls.Add(formPanel, 1, 0);

            this.Controls.Add(mainLayout);
        }

        private GroupBox CreateFormPanel()
        {
            var panel = new GroupBox
            {
                Text = "⚙️ Kamera Bilgileri",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(33, 37, 41),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = Color.White,
                Padding = new Padding(10)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 12,  // ✨ 11 base + 1 hotkey
                AutoSize = true
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            int row = 0;

            AddFormRow(layout, "Kamera Adı:", ref txtName, row++);
            txtName = new TextBox { Dock = DockStyle.Fill, BackColor = Color.White, ForeColor = Color.Black, BorderStyle = BorderStyle.FixedSingle };
            layout.Controls.Add(txtName, 1, row - 1);

            AddFormRow(layout, "IP Adresi:", ref txtIP, row++);
            txtIP = new TextBox { Dock = DockStyle.Fill, BackColor = Color.White, ForeColor = Color.Black, BorderStyle = BorderStyle.FixedSingle };
            layout.Controls.Add(txtIP, 1, row - 1);

            layout.Controls.Add(CreateLabel("Port:"), 0, row);
            numPort = new NumericUpDown { Dock = DockStyle.Fill, Maximum = 65535, Value = 37777, BackColor = Color.White, ForeColor = Color.Black };
            layout.Controls.Add(numPort, 1, row++);

            AddFormRow(layout, "Kullanıcı:", ref txtUsername, row++);
            txtUsername = new TextBox { Dock = DockStyle.Fill, Text = "admin", BackColor = Color.White, ForeColor = Color.Black, BorderStyle = BorderStyle.FixedSingle };
            layout.Controls.Add(txtUsername, 1, row - 1);

            AddFormRow(layout, "Şifre:", ref txtPassword, row++);
            txtPassword = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true, BackColor = Color.White, ForeColor = Color.Black, BorderStyle = BorderStyle.FixedSingle };
            layout.Controls.Add(txtPassword, 1, row - 1);

            layout.Controls.Add(CreateLabel("Kanal:"), 0, row);
            numChannel = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0, Maximum = 32, Value = 0, BackColor = Color.White, ForeColor = Color.Black };
            layout.Controls.Add(numChannel, 1, row++);

            AddFormRow(layout, "Konum:", ref txtLocation, row++);
            txtLocation = new TextBox { Dock = DockStyle.Fill, BackColor = Color.White, ForeColor = Color.Black, BorderStyle = BorderStyle.FixedSingle };
            layout.Controls.Add(txtLocation, 1, row - 1);

            layout.Controls.Add(CreateLabel("Kamera Tipi:"), 0, row);
            cmbCameraType = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.White,
                ForeColor = Color.Black
            };
            cmbCameraType.Items.AddRange(new[] { "🔽 Entry (Giriş)", "🔼 Exit (Çıkış)" });
            cmbCameraType.SelectedIndex = 0;
            layout.Controls.Add(cmbCameraType, 1, row++);

            layout.Controls.Add(CreateLabel("Marka:"), 0, row);
            cmbBrand = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.White,
                ForeColor = Color.Black
            };
            cmbBrand.Items.AddRange(new[] { "Dahua", "RssCamera" });
            cmbBrand.SelectedIndex = 0;
            cmbBrand.SelectedIndexChanged += CmbBrand_SelectedIndexChanged;
            layout.Controls.Add(cmbBrand, 1, row++);

            chkActive = new CheckBox
            {
                Text = "Aktif",
                Checked = true,
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(33, 37, 41)
            };
            layout.Controls.Add(chkActive, 1, row++);

            // ✨ HOTKEY ATAMASI
            layout.Controls.Add(CreateLabel("Manuel Tetik Tuşu:"), 0, row);
            cmbHotKey = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.White,
                ForeColor = Color.Black
            };
            cmbHotKey.Items.Add("(Atanmadı)");
            for (int i = 1; i <= 12; i++)
            {
                cmbHotKey.Items.Add($"F{i}");
            }
            cmbHotKey.SelectedIndex = 0;
            layout.Controls.Add(cmbHotKey, 1, row++);

            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            btnAdd = CreateButton("➕ Ekle", Color.FromArgb(76, 175, 80));
            btnAdd.Click += BtnAdd_Click;
            buttonPanel.Controls.Add(btnAdd);

            btnUpdate = CreateButton("✏️ Güncelle", Color.FromArgb(33, 150, 243));
            btnUpdate.Click += BtnUpdate_Click;
            btnUpdate.Enabled = false;
            buttonPanel.Controls.Add(btnUpdate);

            btnDelete = CreateButton("🗑️ Sil", Color.FromArgb(244, 67, 54));
            btnDelete.Click += BtnDelete_Click;
            btnDelete.Enabled = false;
            buttonPanel.Controls.Add(btnDelete);

            btnTest = CreateButton("🔌 Test", Color.FromArgb(255, 152, 0));
            btnTest.Click += BtnTest_Click;
            buttonPanel.Controls.Add(btnTest);

            btnClear = CreateButton("📝 Temizle", Color.FromArgb(96, 125, 139)); // Yeni Kamera -> Temizle
            btnClear.Click += BtnClear_Click;
            buttonPanel.Controls.Add(btnClear);

            layout.Controls.Add(buttonPanel, 1, row++);

            panel.Controls.Add(layout);
            return panel;
        }

        private void AddFormRow(TableLayoutPanel layout, string labelText, ref TextBox textBox, int row)
        {
            layout.Controls.Add(CreateLabel(labelText), 0, row);
        }

        private Label CreateLabel(string text)
        {
            return new Label
            {
                Text = text,
                Margin = new Padding(5, 7, 5, 5),
                AutoSize = true,
                ForeColor = Color.FromArgb(33, 37, 41),
                Font = new Font("Segoe UI", 9)
            };
        }

        private Button CreateButton(string text, Color backColor)
        {
            var btn = new Button
            {
                Text = text,
                Width = 95,
                Height = 38,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(3)
            };

            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.BorderColor = backColor;

            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var path = GetRoundedRectangle(btn.ClientRectangle, 20))
                using (var brush = new SolidBrush(btn.BackColor))
                {
                    e.Graphics.FillPath(brush, path);

                    var textSize = e.Graphics.MeasureString(btn.Text, btn.Font);
                    var x = (btn.Width - textSize.Width) / 2;
                    var y = (btn.Height - textSize.Height) / 2;

                    using (var textBrush = new SolidBrush(btn.ForeColor))
                    {
                        e.Graphics.DrawString(btn.Text, btn.Font, textBrush, x, y);
                    }
                }
            };

            btn.Region = new System.Drawing.Region(GetRoundedRectangle(btn.ClientRectangle, 20));

            return btn;
        }

        private System.Drawing.Drawing2D.GraphicsPath GetRoundedRectangle(Rectangle bounds, int radius)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            int diameter = radius * 2;

            var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));

            path.AddArc(arc, 180, 90);

            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);

            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);

            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);

            path.CloseFigure();
            return path;
        }

        private void CmbBrand_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Marka seçildiğinde varsayılan port ayarla
            if (cmbBrand.SelectedIndex == 0) // Dahua
            {
                numPort.Value = 37777;
            }
            else if (cmbBrand.SelectedIndex == 1) // RssCamera
            {
                numPort.Value = 554;
            }
        }

        private void LoadCameras()
        {
            cameraListView.Items.Clear();
            var cameras = _cameraRepository.GetAll();

            System.Diagnostics.Debug.WriteLine($"[CameraSettingsForm] LoadCameras: GetAll() {cameras.Count} kamera döndü");

            foreach (var cam in cameras)
            {
                var item = new ListViewItem(cam.Id.ToString());
                item.SubItems.Add(cam.Name);
                item.SubItems.Add(cam.IpAddress);
                item.SubItems.Add(cam.Port.ToString());
                item.SubItems.Add(cam.Channel.ToString());
                item.SubItems.Add(cam.CameraType ?? "Entry"); // Tip eklendi
                item.SubItems.Add(cam.Location ?? "");
                item.SubItems.Add(string.IsNullOrEmpty(cam.HotKey) ? "-" : cam.HotKey); // F tuşu
                item.SubItems.Add(cam.IsActive ? "✅ Aktif" : "❌ Pasif");
                item.Tag = cam;
                item.BackColor = cam.IsActive ? Color.White : Color.FromArgb(255, 235, 235);
                item.ForeColor = Color.Black;
                cameraListView.Items.Add(item);
            }

            System.Diagnostics.Debug.WriteLine($"[CameraSettingsForm] LoadCameras: ListView'e {cameraListView.Items.Count} item eklendi");
        }

        private void CameraListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cameraListView.SelectedItems.Count == 0)
            {
                btnUpdate.Enabled = false;
                btnDelete.Enabled = false;
                selectedCamera = null;
                return;
            }

            selectedCamera = cameraListView.SelectedItems[0].Tag as Camera;
            if (selectedCamera == null) return;

            txtName.Text = selectedCamera.Name;
            txtIP.Text = selectedCamera.IpAddress;
            numPort.Value = selectedCamera.Port;
            txtUsername.Text = selectedCamera.Username;
            txtPassword.Text = selectedCamera.Password;
            numChannel.Value = selectedCamera.Channel;
            // Kamera tipini ayarla
            if (string.Equals(selectedCamera.CameraType, "Exit", StringComparison.OrdinalIgnoreCase))
                cmbCameraType.SelectedIndex = 1;
            else
                cmbCameraType.SelectedIndex = 0;

            txtLocation.Text = selectedCamera.Location; // Konum atamasını geri ekleyelim
            chkActive.Checked = selectedCamera.IsActive;

            // Brand seçimini ayarla
            if (string.Equals(selectedCamera.Brand, "RssCamera", StringComparison.OrdinalIgnoreCase))
                cmbBrand.SelectedIndex = 1;
            else
                cmbBrand.SelectedIndex = 0;

            // ✨ HOTKEY DOLDUR
            if (string.IsNullOrEmpty(selectedCamera.HotKey))
            {
                cmbHotKey.SelectedIndex = 0; // "(Atanmadı)"
            }
            else
            {
                int index = cmbHotKey.Items.IndexOf(selectedCamera.HotKey);
                cmbHotKey.SelectedIndex = index >= 0 ? index : 0;
            }

            btnAdd.Enabled = false;
            btnUpdate.Enabled = true;
            btnDelete.Enabled = true;
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtIP.Text))
            {
                MessageBox.Show("Kamera adı ve IP adresi zorunludur!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var camera = new Camera
                {
                    Name = txtName.Text.Trim(),
                    IpAddress = txtIP.Text.Trim(),
                    Port = (int)numPort.Value,
                    Username = txtUsername.Text.Trim(),
                    Password = txtPassword.Text.Trim(),
                    Channel = (int)numChannel.Value,
                    Location = txtLocation.Text.Trim(),
                    CameraType = cmbCameraType.SelectedIndex == 0 ? "Entry" : "Exit",
                    Direction = cmbCameraType.SelectedIndex == 0 ? "Entry" : "Exit",
                    Brand = cmbBrand.SelectedIndex == 0 ? "Dahua" : "RssCamera",
                    IsActive = chkActive.Checked,
                    CreatedDate = DateTime.Now,
                    // ✨ HOTKEY
                    HotKey = cmbHotKey.SelectedIndex == 0 ? "" : cmbHotKey.SelectedItem.ToString()
                };

                _cameraRepository.Add(camera);
                
                // 📝 LOG: Kamera eklendi
                _logHelper.LogCameraConnected(
                    cameraId: camera.Id,
                    cameraName: camera.Name
                );

                MessageBox.Show("Kamera başarıyla eklendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadCameras();
                BtnClear_Click(null, null);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Geçersiz parametre: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (selectedCamera == null) return;

            try
            {
                selectedCamera.Name = txtName.Text.Trim();
                selectedCamera.IpAddress = txtIP.Text.Trim();
                selectedCamera.Port = (int)numPort.Value;
                selectedCamera.Username = txtUsername.Text.Trim();
                selectedCamera.Password = txtPassword.Text.Trim();
                selectedCamera.Channel = (int)numChannel.Value;
                selectedCamera.Location = txtLocation.Text.Trim();
                selectedCamera.CameraType = cmbCameraType.SelectedIndex == 0 ? "Entry" : "Exit";
                selectedCamera.Direction = selectedCamera.CameraType;
                selectedCamera.Brand = cmbBrand.SelectedIndex == 0 ? "Dahua" : "RssCamera";
                selectedCamera.IsActive = chkActive.Checked;

                // ✨ HOTKEY
                selectedCamera.HotKey = cmbHotKey.SelectedIndex == 0 ? "" : cmbHotKey.SelectedItem.ToString();

                _cameraRepository.Update(selectedCamera);

                MessageBox.Show("Kamera başarıyla güncellendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadCameras();
                BtnClear_Click(null, null);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Geçersiz parametre: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (cameraListView.SelectedItems.Count == 0)
            {
                MessageBox.Show("Lütfen silmek için bir kamera seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selectedCamera == null)
            {
                MessageBox.Show("Kamera verileri yüklenemedi!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var result = MessageBox.Show(
                $"{selectedCamera.Name} kamerasını silmek istediğinizden emin misiniz?",
                "Silme Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                try
                {
                    System.Diagnostics.Debug.WriteLine($"[CameraSettingsForm] Delete: Yes seçildi, CameraId={selectedCamera.Id}");

                    _cameraRepository.Delete(selectedCamera.Id);
                    
                    // 📝 LOG: Kamera silindi
                    _logHelper.LogCameraDeleted(
                        userId: _currentUserId,
                        username: _currentUsername,
                        cameraId: selectedCamera.Id,
                        cameraName: selectedCamera.Name
                    );

                    System.Diagnostics.Debug.WriteLine($"[CameraSettingsForm] Delete başarılı");

                    MessageBox.Show("Kamera başarıyla silindi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadCameras();
                    BtnClear_Click(null, null);
                }
                catch (InvalidOperationException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[CameraSettingsForm] InvalidOperation: {ex.Message}");
                    MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (UnauthorizedAccessException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[CameraSettingsForm] Unauthorized: {ex.Message}");
                    MessageBox.Show($"Yetki hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[CameraSettingsForm] HATA: {ex.Message}");
                    MessageBox.Show($"Silme hatası: {ex.Message}\n\nDetay: {ex.InnerException?.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void BtnTest_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtIP.Text))
            {
                MessageBox.Show("IP adresi giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnTest.Enabled = false;
            btnTest.Text = "🔌 Test Ediliyor...";

            try
            {
                string ip = txtIP.Text.Trim();
                int port = (int)numPort.Value;
                string username = txtUsername.Text.Trim();
                string password = txtPassword.Text.Trim();
                string brand = cmbBrand.Text;

                bool connected = false;
                var rtspUrls = new List<string>();

                if (brand == "RssCamera")
                {
                    connected = await TestRssCameraCameraAsync(ip, port, username, password, rtspUrls);
                }
                else
                {
                    connected = TestDahuaCamera(ip, port, username, password, rtspUrls);
                }

                if (connected)
                {
                    string urlList = string.Join("\n\n", rtspUrls.Select((url, i) => $"{i + 1}. {url}"));
                    MessageBox.Show(
                        $"✅ {brand} Kamerası Bağlandı!\n\n" +
                        $"IP: {ip}\n" +
                        $"Port: {port}\n\n" +
                        $"📺 RTSP URL Formatları:\n\n" +
                        $"{urlList}",
                        "Test Başarılı",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(
                        $"❌ {brand} Kamerasına Bağlanılamadı!\n\n" +
                        $"Lütfen IP, Port, Kullanıcı adı ve Şifreyi kontrol edin.",
                        "Bağlantı Hatası",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            catch (System.Net.Sockets.SocketException ex)
            {
                MessageBox.Show(
                    $"❌ Bağlantı Hatası!\n\n{ex.Message}",
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(
                    $"❌ İşlem Hatası!\n\n{ex.Message}",
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"❌ Hata!\n\n{ex.Message}",
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                btnTest.Enabled = true;
                btnTest.Text = "🔌 Test";
            }
        }

        private async Task<bool> TestRssCameraCameraAsync(string ip, int port, string username, string password, List<string> rtspUrls)
        {
            try
            {
                // RssCamera için RTSP port 554'e TCP bağlantı testi yap
                using (var tcp = new System.Net.Sockets.TcpClient())
                {
                    var connectTask = tcp.ConnectAsync(ip, 554);
                    if (await System.Threading.Tasks.Task.WhenAny(connectTask, System.Threading.Tasks.Task.Delay(3000)) == connectTask)
                    {
                        if (tcp.Connected)
                        {
                            // RssCamera RTSP formatları - kullanıcı/şifre ile
                            rtspUrls.Add($"rtsp://{username}:{password}@{ip}:554/rtsp/streaming?channel=1");
                            rtspUrls.Add($"rtsp://{username}:{password}@{ip}:554/rtsp/streaming?channel=0");
                            return true;
                        }
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private bool TestDahuaCamera(string ip, int port, string username, string password, List<string> rtspUrls)
        {
            try
            {
                var tcp = new System.Net.Sockets.TcpClient();
                var result = tcp.BeginConnect(ip, port, null, null);

                if (result.AsyncWaitHandle.WaitOne(3000, false) && tcp.Connected)
                {
                    tcp.Close();

                    // Dahua RTSP formatları
                    rtspUrls.Add($"rtsp://{username}:{password}@{ip}:{port}/cam/realmonitor?channel=1&subtype=0");
                    rtspUrls.Add($"rtsp://{username}:{password}@{ip}:{port}/cam/realmonitor?channel=1");
                    rtspUrls.Add($"rtsp://{username}:{password}@{ip}:{port}/ch01/0");
                    rtspUrls.Add($"rtsp://{username}:{password}@{ip}:{port}/stream/profile0");
                    rtspUrls.Add($"rtsp://{username}:{password}@{ip}:{port}/main");
                    rtspUrls.Add($"rtsp://{username}:{password}@{ip}:{port}/stream0");

                    return true;
                }

                tcp.Close();
                return false;
            }
            catch
            {
                return false;
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            txtName.Clear();
            txtIP.Clear();
            numPort.Value = 37777;
            txtUsername.Text = "admin";
            txtPassword.Clear();
            numChannel.Value = 0;
            txtLocation.Clear();
            cmbCameraType.SelectedIndex = 0;
            chkActive.Checked = true;

            // ✨ HOTKEY TEMİZLE
            cmbHotKey.SelectedIndex = 0; // "(Atanmadı)"

            cameraListView.SelectedItems.Clear();
            btnAdd.Enabled = true;
            btnUpdate.Enabled = false;
            btnDelete.Enabled = false;
            selectedCamera = null;
        }
    }
}
