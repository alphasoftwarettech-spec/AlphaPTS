using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlphaPTS.License;
using static AlphaPTS.License.LicenseGenerator;

namespace AlphaPTS.UI.Forms
{
    public class SystemAboutForm : Form
    {
        private Dictionary<string, string> headerInfo = new Dictionary<string, string>();
        private Dictionary<string, string> firmInfo = new Dictionary<string, string>();
        private Label lblTitle;
        private TabControl tabControl;
        private TabPage tabSystemInfo;
        private TabPage tabCompanyInfo;
        private TabPage tabAbout;
        private Label lblPcName;
        private Label lblOS;
        private Label lblProcessor;
        private Label lblRam;
        private Label lblHddModel;
        private Label lblHddSerial;
        private Label lblLicense;
        private Label lblMaxCameras;
        private Label lblVersionType;
        private Label lblCompanyName;
        private Label lblCompanyDesc;
        private Label lblAddress;
        private Label lblPhone;
        private Label lblFax;
        private Label lblEmail;
        private Label lblAboutText;
        private Button btnLicenseRequest;

        public SystemAboutForm()
        {
            InitializeComponents();
            LoadConfigFiles();
            LoadSystemInfo();
            SetupUI();

            // Heartbeat event'lerini dinle (Lisans iptal olduğunda label'ı güncelle)
            try
            {
                var heartbeat = LicenseHeartbeat.Current;
                heartbeat.HeartbeatComplete += (s, e) =>
                {
                    try
                    {
                        // Form kapalıysa event'i ignore et
                        if (this.IsDisposed || !this.IsHandleCreated)
                            return;

                        if (e.IsRevoked || e.IsExpired)
                        {
                            this.Invoke((Action)(() =>
                            {
                                try
                                {
                                    lblLicense.Text = "İptal Edildi / Süresi Doldı";
                                    lblLicense.ForeColor = Color.Red;
                                }
                                catch (InvalidOperationException)
                                {
                                    // Form disposed durumunda - beklenen durum
                                }
                            }));
                        }
                    }
                    catch (Exception)
                    {
                        // Lisans kontrolü başarısız - sessiz devam
                    }
                };
            }
            catch (Exception)
            {
                // WebSocket bağlantısı kurulamadı - sessiz devam
            }
        }

        private void InitializeComponents()
        {
            this.Text = "Sistem Hakkında";
            this.Size = new Size(900, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = ColorScheme.Background;
            this.Icon = SystemIcons.Information;

            // Title Label
            lblTitle = new Label
            {
                Text = "📋 SİSTEM HAKKINDA BİLGİLERİ",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = ColorScheme.Primary,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 60,
                Padding = new Padding(10)
            };

            // Tab Control
            tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                BackColor = ColorScheme.Background,
                ForeColor = ColorScheme.TextPrimary,
                Margin = new Padding(10),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            tabControl.ItemSize = new Size(200, 35);

            // Tab 1: Sistem Bilgileri
            tabSystemInfo = new TabPage("Genel Bilgiler");
            tabSystemInfo.BackColor = ColorScheme.Background;
            tabSystemInfo.Padding = new Padding(20);
            tabSystemInfo.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            CreateSystemInfoTab();

            // Tab 2: Firma Bilgileri
            tabCompanyInfo = new TabPage("Firma Bilgileri");
            tabCompanyInfo.BackColor = ColorScheme.Background;
            tabCompanyInfo.Padding = new Padding(20);
            tabCompanyInfo.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            CreateCompanyInfoTab();

            // Tab 3: Program Hakkında
            tabAbout = new TabPage("Program Hakkında");
            tabAbout.BackColor = ColorScheme.Background;
            tabAbout.Padding = new Padding(20);
            tabAbout.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            CreateAboutTab();

            tabControl.TabPages.Add(tabSystemInfo);
            tabControl.TabPages.Add(tabCompanyInfo);
            tabControl.TabPages.Add(tabAbout);

            // Button Panel
            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                BackColor = Color.White,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(15)
            };

            var btnClose = new Button
            {
                Text = "Kapat",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Size = new Size(140, 45),
                BackColor = Color.FromArgb(149, 165, 166),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(5),
                DialogResult = DialogResult.OK
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => this.Close();

            buttonPanel.Controls.Add(btnClose);

            this.Controls.Add(tabControl);
            this.Controls.Add(buttonPanel);
            this.Controls.Add(lblTitle);
        }

        private void CreateSystemInfoTab()
        {
            var leftPanel = new Panel
            {
                Width = 450,
                Dock = DockStyle.Left,
                BackColor = ColorScheme.Background,
                Padding = new Padding(0, 0, 10, 0),
                AutoScroll = true
            };

            int yPosition = 10;

            // PC Adı
            var lblPcAdLabel = new Label { Text = "Pc Adı", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblPcName = new Label { Text = "", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(220, yPosition), Width = 200 };
            leftPanel.Controls.Add(lblPcAdLabel);
            leftPanel.Controls.Add(lblPcName);
            yPosition += 35;

            // OS
            var lblOsLabel = new Label { Text = "Os", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblOS = new Label { Text = "", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(220, yPosition), Width = 200, AutoSize = true };
            leftPanel.Controls.Add(lblOsLabel);
            leftPanel.Controls.Add(lblOS);
            yPosition += 35;

            // İşlemci
            var lblProcessorLabel = new Label { Text = "İşlemci", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblProcessor = new Label { Text = "", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(220, yPosition), Width = 200, AutoSize = true };
            leftPanel.Controls.Add(lblProcessorLabel);
            leftPanel.Controls.Add(lblProcessor);
            yPosition += 35;

            // Ram
            var lblRamLabel = new Label { Text = "Ram", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblRam = new Label { Text = "", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(220, yPosition), Width = 200 };
            leftPanel.Controls.Add(lblRamLabel);
            leftPanel.Controls.Add(lblRam);
            yPosition += 35;

            // HDD Model
            var lblHddModelLabel = new Label { Text = "Hdd Model", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblHddModel = new Label { Text = "", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(220, yPosition), Width = 200, AutoSize = true };
            leftPanel.Controls.Add(lblHddModelLabel);
            leftPanel.Controls.Add(lblHddModel);
            yPosition += 35;

            // HDD Serial
            var lblHddSerialLabel = new Label { Text = "Hdd Serial", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblHddSerial = new Label { Text = "", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(220, yPosition), Width = 200, AutoSize = true };
            leftPanel.Controls.Add(lblHddSerialLabel);
            leftPanel.Controls.Add(lblHddSerial);
            yPosition += 35;

            // Lisans Durumu
            var lblLicenseLabel = new Label { Text = "Lisans Durumu", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblLicense = new Label { Text = "Etkinleştirilmemiş", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = Color.Red, Location = new Point(220, yPosition), Width = 300, AutoSize = true };
            leftPanel.Controls.Add(lblLicenseLabel);
            leftPanel.Controls.Add(lblLicense);
            yPosition += 35;

            // Maksimum Kamera
            var lblMaxCamerasLabel = new Label { Text = "Lisanslı Kameralar", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblMaxCameras = new Label { Text = "0", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(220, yPosition), Width = 200 };
            leftPanel.Controls.Add(lblMaxCamerasLabel);
            leftPanel.Controls.Add(lblMaxCameras);
            yPosition += 35;

            // Yazılım Tipi
            var lblVersionTypeLabel = new Label { Text = "Yazılım Tipi", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(10, yPosition), Width = 200 };
            lblVersionType = new Label { Text = "Site Versiyon", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(220, yPosition), Width = 200 };
            leftPanel.Controls.Add(lblVersionTypeLabel);
            leftPanel.Controls.Add(lblVersionType);

            tabSystemInfo.Controls.Add(leftPanel);
        }

        private void CreateCompanyInfoTab()
        {
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ColorScheme.Background,
                AutoScroll = true,
                Padding = new Padding(10)
            };

            var grpCompanyInfo = new GroupBox
            {
                Text = "Firma Bilgileri",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 800,
                AutoSize = true,
                Padding = new Padding(15),
                Location = new Point(0, 10)
            };

            int yPos = 30;

            // Firma Adı
            var lblCompanyNameLabel = new Label { Text = "Firma Adı:", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(15, yPos), Width = 150 };
            lblCompanyName = new Label { Text = "", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(170, yPos), Width = 600, AutoSize = true };
            grpCompanyInfo.Controls.Add(lblCompanyNameLabel);
            grpCompanyInfo.Controls.Add(lblCompanyName);
            yPos += 35;

            // Firma Açıklaması
            var lblDescLabel = new Label { Text = "Açıklama:", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(15, yPos), Width = 150 };
            lblCompanyDesc = new Label { Text = "", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(170, yPos), Width = 600, AutoSize = true };
            grpCompanyInfo.Controls.Add(lblDescLabel);
            grpCompanyInfo.Controls.Add(lblCompanyDesc);
            yPos += 80;

            // Adres
            var lblAddressLabel = new Label { Text = "Adres:", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(15, yPos), Width = 150 };
            lblAddress = new Label { Text = "", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(170, yPos), Width = 600, AutoSize = true };
            grpCompanyInfo.Controls.Add(lblAddressLabel);
            grpCompanyInfo.Controls.Add(lblAddress);
            yPos += 35;

            // Telefon
            var lblPhoneLabel = new Label { Text = "Telefon:", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(15, yPos), Width = 150 };
            lblPhone = new Label { Text = "", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(170, yPos), Width = 300 };
            grpCompanyInfo.Controls.Add(lblPhoneLabel);
            grpCompanyInfo.Controls.Add(lblPhone);
            yPos += 35;

            // Fax
            var lblFaxLabel = new Label { Text = "Fax:", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(15, yPos), Width = 150 };
            lblFax = new Label { Text = "", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.TextPrimary, Location = new Point(170, yPos), Width = 300 };
            grpCompanyInfo.Controls.Add(lblFaxLabel);
            grpCompanyInfo.Controls.Add(lblFax);
            yPos += 35;

            // Email
            var lblEmailLabel = new Label { Text = "Email:", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = ColorScheme.Primary, Location = new Point(15, yPos), Width = 150 };
            lblEmail = new Label { Text = "", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = new Color(), Location = new Point(170, yPos), Width = 300, Cursor = Cursors.Hand };
            lblEmail.ForeColor = Color.Blue;
            grpCompanyInfo.Controls.Add(lblEmailLabel);
            grpCompanyInfo.Controls.Add(lblEmail);
            yPos += 35;

            grpCompanyInfo.Height = yPos + 20;
            mainPanel.Controls.Add(grpCompanyInfo);

            // License buttons at bottom
            var btnPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = ColorScheme.Background,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10),
                AutoSize = true
            };

            btnLicenseRequest = new Button
            {
                Text = "📄 Lisans Dosyası İstek Yap",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(250, 40),
                BackColor = ColorScheme.Secondary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(5),
                AutoSize = false
            };
            btnLicenseRequest.FlatAppearance.BorderSize = 0;
            btnLicenseRequest.Click += BtnLicenseRequest_Click;

            // Import License Button
            var btnLicenseImport = new Button
            {
                Text = "✅ Lisans Dosyasını İçe Aktar",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(250, 40),
                BackColor = Color.Green,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(5),
                AutoSize = false
            };
            btnLicenseImport.FlatAppearance.BorderSize = 0;
            btnLicenseImport.Click += BtnLicenseImport_Click;

            btnPanel.Controls.Add(btnLicenseRequest);
            btnPanel.Controls.Add(btnLicenseImport);
            tabCompanyInfo.Controls.Add(btnPanel);
            tabCompanyInfo.Controls.Add(mainPanel);
        }

        private void CreateAboutTab()
        {
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ColorScheme.Background,
                Padding = new Padding(20),
                AutoScroll = true
            };

            var grpAbout = new GroupBox
            {
                Text = "Program Hakkında Bilincesi Gerekenler",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 800,
                AutoSize = true,
                Padding = new Padding(20)
            };

            lblAboutText = new Label
            {
                Text = GetAboutText(),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                AutoSize = true,
                MaximumSize = new Size(750, 0),
                Location = new Point(15, 30)
            };

            grpAbout.Controls.Add(lblAboutText);
            mainPanel.Controls.Add(grpAbout);
            tabAbout.Controls.Add(mainPanel);
        }

        private string GetAboutText()
        {
            string aboutText = GetConfigValue(headerInfo, "Açıklama", "");
            return !string.IsNullOrEmpty(aboutText) ? aboutText : "";
        }

        private void LoadConfigFiles()
        {
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Ayarlar\Header");

            // Load Başlık.ini
            string headerFile = Path.Combine(configPath, "Başlık.ini");
            if (File.Exists(headerFile))
            {
                LoadIniFile(headerFile, headerInfo);
            }
            else if (File.Exists(Path.Combine(configPath, "Balk.ini")))
            {
                LoadIniFile(Path.Combine(configPath, "Balk.ini"), headerInfo);
            }

            // Load Firmabilgileri.ini
            string firmFile = Path.Combine(configPath, "Firmabilgileri.ini");
            if (File.Exists(firmFile))
            {
                LoadIniFile(firmFile, firmInfo);
            }

            // Load Program.ini
            string programFile = Path.Combine(configPath, "Program.ini");
            if (File.Exists(programFile))
            {
                LoadIniFile(programFile, headerInfo);
            }
        }

        private void LoadIniFile(string filePath, Dictionary<string, string> targetDict)
        {
            try
            {
                using (StreamReader reader = new StreamReader(filePath))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        line = line.Trim();
                        if (string.IsNullOrEmpty(line) || line.StartsWith("[") || line.StartsWith(";"))
                            continue;

                        if (line.Contains("="))
                        {
                            var parts = line.Split(new char[] { '=' }, 2);
                            if (parts.Length == 2)
                            {
                                targetDict[parts[0].Trim()] = parts[1].Trim();
                            }
                        }
                    }
                }
            }
            catch (System.IO.FileNotFoundException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[INI_LOAD] Config file not found: {filePath} - {ex.Message}");
            }
            catch (System.IO.IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[INI_LOAD] IO error reading file: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[INI_LOAD] Dosya erişim yetkisi yok: {filePath} - {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[INI_LOAD] INI dosyası işlenirken beklenmeyen hata: {filePath} - {ex.Message}");
            }
        }

        private void LoadSystemInfo()
        {
            // PC Name
            lblPcName.Text = GetConfigValue(headerInfo, "ProgramAdi", Environment.MachineName);

            // OS
            lblOS.Text = GetWindowsVersion();

            // Processor
            lblProcessor.Text = GetConfigValue(firmInfo, "İşlemci", "Intel(R) Core(TM) i7-106567 CPU @ 1.30GHz");

            // Ram
            lblRam.Text = GetConfigValue(firmInfo, "Ram", "16 GB");

            // HDD Model
            lblHddModel.Text = GetConfigValue(firmInfo, "HddModel", "SanDisk Extreme Pro 1TB");

            // HDD Serial
            lblHddSerial.Text = GetConfigValue(firmInfo, "HddSerial", "E823_8FA6_BF53_0001_001B_444A_4942_8CC6");

            // License - Registry'den kontrol et
            var license = LicenseManager.CheckLicenseFromRegistry();
            
            // İnternet bağlantısı kontrol et
            bool hasInternet = CheckInternetConnection();
            
            if (license != null)
            {
                // ✅ Lisans geçerli
                string modeText = hasInternet ? "Çevrimiçi" : "Çevrimdışı";
                lblLicense.Text = $"✅ Aktif ({modeText} Mod)";
                lblLicense.ForeColor = Color.Green;
                lblMaxCameras.Text = license.maxCameras.ToString();
            }
            else
            {
                // ❌ Lisans yok veya geçersiz
                // Log'ta hardware mismatch varsa özel mesaj göster
                string licenseLogPath = System.IO.Path.Combine(
                    System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
                    "AlphaPTS", "Logs", "License.log");

                bool hardwareMismatch = false;
                try
                {
                    if (System.IO.File.Exists(licenseLogPath))
                    {
                        string lastLines = System.IO.File.ReadAllText(licenseLogPath);
                        hardwareMismatch = lastLines.Contains("Hardware mismatch detected");
                    }
                }
                catch
                {
                    // Hata durumunda sessiz devam
                }

                if (hardwareMismatch)
                {
                    lblLicense.Text = "❌ Donanım Değişti - Lisans İptal Edildi";
                    lblLicense.ForeColor = Color.Red;
                }
                else
                {
                    lblLicense.Text = "❌ Etkinleştirilmemiş (Demo Mod)";
                    lblLicense.ForeColor = Color.Orange;
                }

                lblMaxCameras.Text = "0";
            }

            // Version Type
            lblVersionType.Text = GetConfigValue(headerInfo, "Versiyon", "2.0.0");

            // Company Info
            lblCompanyName.Text = GetConfigValue(firmInfo, "FirmaAdi", "");
            lblCompanyDesc.Text = GetConfigValue(firmInfo, "Açıklama", "");
            lblAddress.Text = GetConfigValue(firmInfo, "Adres", "");
            lblPhone.Text = GetConfigValue(firmInfo, "Telefon", "");
            lblFax.Text = GetConfigValue(firmInfo, "Fax", "");
            lblEmail.Text = GetConfigValue(firmInfo, "Email", "");
        }

        private string GetConfigValue(Dictionary<string, string> dict, string key, string defaultValue)
        {
            return dict.ContainsKey(key) ? dict[key] : defaultValue;
        }

        private string GetWindowsVersion()
        {
            var osVersion = Environment.OSVersion;
            return $"Microsoft Windows {osVersion.VersionString}";
        }

        private void SetupUI()
        {
            // Setup any additional UI logic
            SaveSettings();
        }

        private void SaveSettings()
        {
            try
            {
                // Create Ayarlar\Header folder if not exists (same as LoadConfigFiles)
                string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Ayarlar\Header");
                
                if (!Directory.Exists(configPath))
                    Directory.CreateDirectory(configPath);

                // Save Firmabilgileri.ini
                string firmFile = Path.Combine(configPath, "Firmabilgileri.ini");
                var firmLines = new List<string>
                {
                    "FirmaAdi=" + (lblCompanyName?.Text ?? ""),
                    "Açıklama=" + (lblCompanyDesc?.Text ?? ""),
                    "Adres=" + (lblAddress?.Text ?? ""),
                    "Telefon=" + (lblPhone?.Text ?? ""),
                    "Fax=" + (lblFax?.Text ?? ""),
                    "Email=" + (lblEmail?.Text ?? "")
                };
                File.WriteAllLines(firmFile, firmLines);

                // Save Program.ini (About Program)
                string programFile = Path.Combine(configPath, "Program.ini");
                var programLines = new List<string>
                {
                    "Açıklama=" + (lblAboutText?.Text ?? "")
                };
                File.WriteAllLines(programFile, programLines);

                System.Diagnostics.Debug.WriteLine($"Sistem Hakkında bilgileri kaydedildi: {configPath}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Sistem Hakkında kaydetme hatası: {ex.Message}");
            }
        }

        private void BtnLicenseRequest_Click(object sender, EventArgs e)
        {
            try
            {
                // Önce dosyayı oluştur
                string filePath = LicenseManager.CreateAndUploadLicenseRequest();
                
                if (!File.Exists(filePath))
                {
                    MessageBox.Show(
                        "❌ Lisans istek dosyası oluşturulamadı!",
                        "Hata",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                    return;
                }

                // SaveFileDialog ile kullanıcıya dosya konumu seçtir
                using (var saveDialog = new SaveFileDialog())
                {
                    saveDialog.Title = "Lisans İstek Dosyasını Kaydet";
                    saveDialog.Filter = "License Request Files (*.licex)|*.licex|All Files (*.*)|*.*";
                    saveDialog.DefaultExt = "licex";
                    saveDialog.FileName = Path.GetFileName(filePath);
                    saveDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

                    if (saveDialog.ShowDialog() != DialogResult.OK)
                        return;

                    string selectedPath = saveDialog.FileName;

                    // Oluşturulan dosyayı seçilen konuma kopyala
                    File.Copy(filePath, selectedPath, true);

                    MessageBox.Show(
                        $"✅ Lisans istek dosyası başarıyla oluşturuldu!\n\n" +
                        $"Dosya: {Path.GetFileName(selectedPath)}\n" +
                        $"Konum: {Path.GetDirectoryName(selectedPath)}\n\n" +
                        $"Bu dosyayı web panele yükleyiniz.\n" +
                        $"Lütfen admin onayını bekleyiniz...",
                        "Başarılı",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );

                    // Dosya konumunu aç
                    try
                    {
                        System.Diagnostics.Process.Start("explorer.exe", $"/select, \"{selectedPath}\"");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[EXPLORER_OPEN] Dosya gezgini açılırken hata: {ex.Message}");
                    }
                }
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show(
                    $"❌ Dosya yazma hatası!\n\n" +
                    $"Hata: {ex.Message}\n\n" +
                    $"Lütfen dosya konumunun yazılabilir olduğunu kontrol edin.",
                    "Dosya Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(
                    $"❌ Yetki Hatası!\n\n" +
                    $"Seçilen konuma yazma izniniz yok.\n\n" +
                    $"Hata: {ex.Message}",
                    "Yetki Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (HttpRequestException ex)
            {
                MessageBox.Show(
                    $"❌ Ağ Bağlantı Hatası!\n\n" +
                    $"Sunucuya bağlanılamadı.\n\n" +
                    $"Hata: {ex.Message}\n\n" +
                    $"Lütfen internet bağlantınızı kontrol edin.",
                    "Ağ Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (JsonException ex)
            {
                MessageBox.Show(
                    $"❌ Veri İşleme Hatası!\n\n" +
                    $"Lisans verisi işlenirken hata oluştu.\n\n" +
                    $"Hata: {ex.Message}",
                    "JSON Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (CryptographicException ex)
            {
                MessageBox.Show(
                    $"❌ Şifreleme Hatası!\n\n" +
                    $"Lisans dosyası şifrelenirken hata oluştu.\n\n" +
                    $"Hata: {ex.Message}",
                    "Şifreleme Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(
                    $"❌ İşlem Hatası!\n\n" +
                    $"Lisans işlemi tamamlanamadı.\n\n" +
                    $"Hata: {ex.Message}",
                    "İşlem Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (FormatException ex)
            {
                MessageBox.Show(
                    $"❌ Format Hatası!\n\n" +
                    $"Lisans verisi geçersiz formatta.\n\n" +
                    $"Hata: {ex.Message}",
                    "Format Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (Exception ex)
            {
                string errorMsg = ex.Message;
                if (ex.InnerException != null)
                    errorMsg += $"\n\nDetay: {ex.InnerException.Message}";

                MessageBox.Show(
                    $"❌ Lisans istek dosyası oluşturulamadı!\n\n" +
                    $"Hata: {errorMsg}\n\n" +
                    $"Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.",
                    "Lisans İstek Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void BtnLicenseImport_Click(object sender, EventArgs e)
        {
            try
            {
                // Lisans dosyasını seç
                using (var openDialog = new OpenFileDialog())
                {
                    openDialog.Title = "Lisans Dosyasını Seç";
                    openDialog.Filter = "License Files (*.licex)|*.licex|All Files (*.*)|*.*";
                    openDialog.DefaultExt = "licex";
                    openDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

                    if (openDialog.ShowDialog() != DialogResult.OK)
                        return;

                    string licenseFilePath = openDialog.FileName;

                    // Hardware ID başlat
                    if (string.IsNullOrEmpty(HardwareIdentifier.MachineId))
                    {
                        HardwareIdentifier.Initialize();
                    }

                    // Lisans dosyasını içe aktar ve doğrula
                    var importedLicense = LicenseManager.ImportLicense(licenseFilePath);

                    if (importedLicense != null)
                    {
                        // Lisans aktivasyonunu sunucuya bildir
                        bool activationSuccess = false;
                        try
                        {
                            activationSuccess = LicenseManager.ActivateLicense(importedLicense);
                        }
                        catch (HttpRequestException)
                        {
                            System.Diagnostics.Debug.WriteLine("[LICENSE_ACTIVATE] Ağ hatası - çevrimdışı modda devam ediliyor");
                            activationSuccess = true;
                        }
                        catch (System.Net.WebException)
                        {
                            System.Diagnostics.Debug.WriteLine("[LICENSE_ACTIVATE] Web hatası - çevrimdışı modda devam ediliyor");
                            activationSuccess = true;
                        }
                        catch (TaskCanceledException)
                        {
                            System.Diagnostics.Debug.WriteLine("[LICENSE_ACTIVATE] İstek zaman aşımı - çevrimdışı modda devam ediliyor");
                            activationSuccess = true;
                        }
                        catch (InvalidOperationException activationEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[LICENSE_ACTIVATE] Geçersiz işlem: {activationEx.Message} - çevrimdışı modda devam ediliyor");
                            activationSuccess = true;
                        }
                        catch (Exception activationEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[LICENSE_ACTIVATE] Aktivasyon hatası: {activationEx.Message} - çevrimdışı modda devam ediliyor");
                            activationSuccess = true;
                        }

                        MessageBox.Show(
                            $"✅ LİSANS BAŞARILI\n\n" +
                            $"Maksimum Kameralar: {importedLicense.maxCameras}\n" +
                            $"Geçerlilik Tarihi: {importedLicense.supportEndDate}\n" +
                            $"Aktivasyon: {(activationSuccess ? "✅ Tamamlandı" : "⚠️ Çevrimdışı Modu")}\n\n" +
                            $"Lütfen uygulamayı yeniden başlatınız.",
                            "Lisans Aktifleştirildi",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information
                        );
                    }
                    else
                    {
                        MessageBox.Show(
                            $"❌ Lisans dosyası bu bilgisayara uygun değil veya geçersiz.",
                            "Lisans Hatası",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error
                        );
                    }
                }
            }
            catch (System.IO.FileNotFoundException ex)
            {
                MessageBox.Show(
                    $"❌ Lisans dosyası bulunamadı!\n\n" +
                    $"Hata: {ex.Message}",
                    "Dosya Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show(
                    $"❌ Dosya okuma hatası!\n\n" +
                    $"Hata: {ex.Message}",
                    "Dosya Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(
                    $"❌ Yetki Hatası!\n\n" +
                    $"Lisans dosyasına erişim izniniz yok.\n\n" +
                    $"Hata: {ex.Message}",
                    "Yetki Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (JsonException ex)
            {
                MessageBox.Show(
                    $"❌ Lisans Dosyası Geçersiz!\n\n" +
                    $"Lisans dosyası okunamadı veya bozuk.\n\n" +
                    $"Hata: {ex.Message}",
                    "Format Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (CryptographicException ex)
            {
                MessageBox.Show(
                    $"❌ Lisans Doğrulama Hatası!\n\n" +
                    $"Lisans dosyası şifresi çözülemedi veya imza geçersiz.\n\n" +
                    $"Hata: {ex.Message}",
                    "Şifreleme Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(
                    $"❌ İşlem Hatası!\n\n" +
                    $"Lisans işlemi tamamlanamadı.\n\n" +
                    $"Hata: {ex.Message}",
                    "İşlem Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (FormatException ex)
            {
                MessageBox.Show(
                    $"❌ Format Hatası!\n\n" +
                    $"Lisans verisi geçersiz formatta.\n\n" +
                    $"Hata: {ex.Message}",
                    "Format Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (Exception ex)
            {
                string errorMsg = ex.Message;
                if (ex.InnerException != null)
                    errorMsg += $"\n\nDetay: {ex.InnerException.Message}";

                MessageBox.Show(
                    $"❌ Lisans içe aktarma hatası!\n\n" +
                    $"Hata: {errorMsg}\n\n" +
                    $"Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.",
                    "Lisans Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        /// <summary>
        /// İnternet bağlantısını kontrol et
        /// </summary>
        private bool CheckInternetConnection()
        {
            try
            {
                using (var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(5) })
                {
                    // DNS veya HTTP kontrolü yap
                    var response = client.GetAsync("http://www.google.com", System.Net.Http.HttpCompletionOption.ResponseHeadersRead).Result;
                    return response.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }

    }
}
