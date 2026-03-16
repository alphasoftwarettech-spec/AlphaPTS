using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Data.SqlClient;
using AlphaPTS.Models;
using AlphaPTS.License;
using AlphaPTS.UI.Services;

namespace AlphaPTS.UI.Forms
{
    public class SettingsForm : Form
    {
        private CheckBox chkUnknownVehicleAutoOpen;
        private CheckBox chkKeyboardShortcuts;
        private CheckBox chkSaveImages;
        private CheckBox chkAutoOpenBarrier;
        private NumericUpDown numLogRetentionDays;
        private NumericUpDown numBarrierOpenDuration;
        private NumericUpDown numEmergencyModeInterval;
        private NumericUpDown numEntryDuplicateTimeout;
        private NumericUpDown numExitDuplicateTimeout;
        private Button btnSave;
        private Button btnCancel;
        private Button btnSystemInfo;
        private Button btnRemoteImagePath;
        private Label labelTitle;
        private GroupBox grpAccessControl;
        private GroupBox grpKeyboard;
        private GroupBox grpGeneral;
        private GroupBox grpEmergency;
        private GroupBox grpDuplicatePlate;
        private ApiSettingsService _apiService;

        // Mail Settings Controls
        private TabControl tabControlMain;
        private ComboBox ddlMailType; // Gmail, Hotmail, Domain

        // Mail Tetikleri - Genel Ayarlar (İlk 3)
        private CheckBox chkHerAracGecisinde;
        private ComboBox ddlHerAracGecisinde;
        private CheckBox chkMailPlaka;
        private TextBox txtMailPlaka;
        private CheckBox chkMailFazla;
        private TextBox txtMailFazla;
        private CheckBox chkMailKaraListeGeneral;
        private TextBox txtMailKaraListeGeneral;

        // Mail Tetikleri - Rapor Başına Ayarlar
        // Tanımsız Araç Hareket Raporu
        private CheckBox chkMailTanimsizAracRaporu;
        private RadioButton rbMailTanimsizResimli;
        private RadioButton rbMailTanimsizResimsiz;
        private NumericUpDown numMailTanimsizGun;
        private DateTimePicker dtpMailTanimsizBaslangicSaati;
        private DateTimePicker dtpMailTanimsizBitisSaati;
        private TextBox txtMailTanimsizAliciEmail;

        // Abone Geçiş Hareket Raporu
        private CheckBox chkMailAboneGecisRaporu;
        private RadioButton rbMailAboneResimli;
        private RadioButton rbMailAboneResimsiz;
        private NumericUpDown numMailAboneGun;
        private DateTimePicker dtpMailAboneBaslangicSaati;
        private DateTimePicker dtpMailAboneBitisSaati;
        private TextBox txtMailAboneAliciEmail;

        // Kara Liste Araç Raporu
        private CheckBox chkMailKaraListeRaporu;
        private RadioButton rbMailKaraListeResimli;
        private RadioButton rbMailKaraListeResimsiz;
        private NumericUpDown numMailKaraListeGun;
        private DateTimePicker dtpMailKaraListeBaslangicSaati;
        private DateTimePicker dtpMailKaraListeBitisSaati;
        private TextBox txtMailKaraListeAliciEmail;

        // Mail Sunucu Ayarları
        private TextBox txtMailSmtpServer;
        private NumericUpDown numMailSmtpPort;
        private TextBox txtMailGondericiEmail;
        private TextBox txtMailGondericiParola;
        private CheckBox chkMailSmtpSsl;

        // Database Settings Controls
        private TextBox txtDbServer;
        private TextBox txtDbName;
        private TextBox txtDbUsername;
        private TextBox txtDbPassword;
        private NumericUpDown numDbPort;
        private CheckBox chkDbTrustCertificate;
        private Button btnTestDbConnection;
        private Button btnBackupDatabase;
        private Button btnRestoreDatabase;

        // Server-Client Settings Controls
        private TextBox txtServerUrl;
        private NumericUpDown numServerPort;
        private CheckBox chkServerAutoStart;
        private CheckBox chkServerEnableHttps;
        private TextBox txtClientApiUrl;
        private NumericUpDown numClientTimeout;
        private Button btnTestServerConnection;

        public SettingsForm()
        {
            try
            {
                InitializeComponents();
                LoadSettings();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sistem Ayarları yüklenirken hata oluştu:\n\n{ex.Message}\n\n{ex.StackTrace}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw;
            }
        }

        private void InitializeComponents()
        {
            this.Text = "Sistem Ayarları";
            this.Size = new Size(1400, 900);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = ColorScheme.Background;

            labelTitle = new Label
            {
                Text = "⚙️ SİSTEM AYARLARI",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = ColorScheme.Primary,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 60,
                Padding = new Padding(10)
            };

            // Create Main TabControl
            tabControlMain = new TabControl
            {
                Dock = DockStyle.Fill,
                ItemSize = new Size(150, 35),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };

            // TAB 1: Yapısal Ayarlar (alt alta dikey layout)
            var tabYapısalAyarlar = new TabPage("Yapısal Ayarlar")
            {
                BackColor = ColorScheme.Background,
                Padding = new Padding(10)
            };

            var scrollPanelYapısal = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ColorScheme.Background
            };

            var flowLayoutYapısal = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(10),
                BackColor = ColorScheme.Background
            };

            try
            {
                grpGeneral = CreateGeneralGroup();
                flowLayoutYapısal.Controls.Add(grpGeneral);

                grpAccessControl = CreateAccessControlGroup();
                flowLayoutYapısal.Controls.Add(grpAccessControl);

                grpEmergency = CreateEmergencyGroup();
                flowLayoutYapısal.Controls.Add(grpEmergency);

                grpDuplicatePlate = CreateDuplicatePlateGroup();
                flowLayoutYapısal.Controls.Add(grpDuplicatePlate);

                grpKeyboard = CreateKeyboardGroup();
                flowLayoutYapısal.Controls.Add(grpKeyboard);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR in CreateGroupBoxes: {ex.Message}");
                throw;
            }

            scrollPanelYapısal.Controls.Add(flowLayoutYapısal);
            tabYapısalAyarlar.Controls.Add(scrollPanelYapısal);
            tabControlMain.TabPages.Add(tabYapısalAyarlar);

            // TAB 2: Mail İşlemleri
            var tabMailIslemleri = new TabPage("📧 Mail İşlemleri")
            {
                BackColor = ColorScheme.Background,
                Padding = new Padding(10)
            };

            var scrollPanelMail = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ColorScheme.Background
            };

            var flowLayoutMail = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(10),
                BackColor = ColorScheme.Background
            };

            var grpMailSettings = CreateMailSettingsGroup();
            flowLayoutMail.Controls.Add(grpMailSettings);

            var grpMailTriggersSettings = CreateMailTriggersSettingsGroup();
            flowLayoutMail.Controls.Add(grpMailTriggersSettings);

            scrollPanelMail.Controls.Add(flowLayoutMail);
            tabMailIslemleri.Controls.Add(scrollPanelMail);
            tabControlMain.TabPages.Add(tabMailIslemleri);

            var buttonPanel = CreateButtonPanel();
            buttonPanel.Dock = DockStyle.Bottom;

            this.Controls.Add(tabControlMain);
            this.Controls.Add(buttonPanel);
            this.Controls.Add(labelTitle);
        }

        private GroupBox CreateAccessControlGroup()
        {
            var grp = new GroupBox
            {
                Text = "🚗 Erişim Kontrol Ayarları",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 640,
                AutoSize = true,
                Padding = new Padding(10)
            };

            chkAutoOpenBarrier = new CheckBox
            {
                Text = "Otomatik bariyer açma (yetkili araçlar için)",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(600, 25),
                Checked = true
            };

            chkUnknownVehicleAutoOpen = new CheckBox
            {
                Text = "✓ İŞARETLİ: Tanımsız araçlara ROT. bariyer aç  |  ✗ BOŞSA: Pasif (sadece kayıt)",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.Danger,
                Location = new Point(20, 60),
                Size = new Size(600, 35),
                Checked = false,
                AutoSize = false
            };

            var labelBarrierDuration = new Label
            {
                Text = "Bariyer Açık Kalma Süresi (Saniye):",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 95),
                Size = new Size(250, 25)
            };

            numBarrierOpenDuration = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(280, 92),
                Size = new Size(80, 25),
                Minimum = 1,
                Maximum = 30,
                Value = 7
            };

            grp.Controls.Add(chkAutoOpenBarrier);
            grp.Controls.Add(chkUnknownVehicleAutoOpen);
            grp.Controls.Add(labelBarrierDuration);
            grp.Controls.Add(numBarrierOpenDuration);

            return grp;
        }

        private GroupBox CreateEmergencyGroup()
        {
            var grp = new GroupBox
            {
                Text = "🚨 Acil Durum Ayarları",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 640,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelInterval = new Label
            {
                Text = "Röle Kontrol Aralığı (Milisaniye):",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(300, 25)
            };

            numEmergencyModeInterval = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(320, 27),
                Size = new Size(100, 25),
                Minimum = 20,
                Maximum = 2000,
                Value = 500,
                Increment = 10
            };

            var labelHint = new Label
            {
                Text = "Daha düşük değer = daha sık açma komutu (20-100ms tavsiye)",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.Gray,
                Location = new Point(20, 60),
                Size = new Size(600, 25)
            };

            grp.Controls.Add(labelInterval);
            grp.Controls.Add(numEmergencyModeInterval);
            grp.Controls.Add(labelHint);

            return grp;
        }

        private GroupBox CreateKeyboardGroup()
        {
            var grp = new GroupBox
            {
                Text = "⌨️ Klavye Kısayolları",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 640,
                AutoSize = true,
                Padding = new Padding(10)
            };

            chkKeyboardShortcuts = new CheckBox
            {
                Text = "Klavye kısayollarını etkinleştir (F1-F12: Kamera 0-11, Shift+F1-F12: Kamera 12-23)",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(600, 25),
                Checked = true
            };

            grp.Controls.Add(chkKeyboardShortcuts);

            return grp;
        }

        private GroupBox CreateImagesGroup()
        {
            var grp = new GroupBox
            {
                Text = "📸 Görüntü Ayarları",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 640,
                AutoSize = true,
                Padding = new Padding(10)
            };

            chkSaveImages = new CheckBox
            {
                Text = "Plaka ve araç görüntülerini kaydet (Kurulum Dosyaları/Resimler klasörüne kaydedilecek)",
                Font = new Font("Segoe UI", 10F),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(600, 35),
                Checked = true,
                AutoSize = false
            };

            grp.Controls.Add(chkSaveImages);

            return grp;
        }

        private GroupBox CreateGeneralGroup()
        {
            var grp = new GroupBox
            {
                Text = "🔧 Genel Ayarlar",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 640,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelRetention = new Label
            {
                Text = "Log Saklama Süresi (Gün):",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 35),
                Size = new Size(200, 25)
            };

            numLogRetentionDays = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(220, 32),
                Size = new Size(100, 25),
                Minimum = 7,
                Maximum = 365,
                Value = 90
            };

            grp.Controls.Add(labelRetention);
            grp.Controls.Add(numLogRetentionDays);

            return grp;
        }

        private GroupBox CreateDuplicatePlateGroup()
        {
            var grp = new GroupBox
            {
                Text = "🚫 Mükerrer Plaka Deduplikasyonu (saniye)",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 640,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelEntry = new Label
            {
                Text = "Giriş Kamerasında Timeout:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(250, 25)
            };

            numEntryDuplicateTimeout = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(270, 30),
                Size = new Size(80, 25),
                Minimum = 1,
                Maximum = 60,
                Value = 5
            };

            var labelExit = new Label
            {
                Text = "Çıkış Kamerasında Timeout:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 70),
                Size = new Size(250, 25)
            };

            numExitDuplicateTimeout = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(270, 70),
                Size = new Size(80, 25),
                Minimum = 1,
                Maximum = 60,
                Value = 5
            };

            grp.Controls.Add(labelEntry);
            grp.Controls.Add(numEntryDuplicateTimeout);
            grp.Controls.Add(labelExit);
            grp.Controls.Add(numExitDuplicateTimeout);

            return grp;
        }

        private GroupBox CreateApiButtonsPanel()
        {
            var panel = new GroupBox
            {
                Text = "🌐 Sunucu Ayarları",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 640,
                AutoSize = true,
                Padding = new Padding(10)
            };

            btnSystemInfo = new Button
            {
                Text = "📊 Sistem Bilgisi",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(150, 40),
                BackColor = ColorScheme.Secondary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(20, 30)
            };
            btnSystemInfo.Click += BtnSystemInfo_Click;

            btnRemoteImagePath = new Button
            {
                Text = "📁 Sunucudaki Resimler",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(150, 40),
                BackColor = ColorScheme.Secondary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(180, 30)
            };
            btnRemoteImagePath.Click += BtnRemoteImagePath_Click;

            var lblInfo = new Label
            {
                Text = "Sunucu üzerinden ayarları yönetmek için bağlantı kurun",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.Gray,
                Location = new Point(20, 80),
                Size = new Size(600, 25)
            };

            panel.Controls.Add(btnSystemInfo);
            panel.Controls.Add(btnRemoteImagePath);
            panel.Controls.Add(lblInfo);

            return panel;
        }

        private GroupBox CreateMailSettingsGroup()
        {
            var grp = new GroupBox
            {
                Text = "📧 Mail Sunucu Ayarları",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 750,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelMailType = new Label
            {
                Text = "Mail Türü:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(150, 25)
            };

            ddlMailType = new ComboBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 27),
                Size = new Size(200, 25),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            ddlMailType.Items.AddRange(new object[] { "Gmail", "Hotmail", "Domain" });
            ddlMailType.SelectedIndex = 0;

            var labelSmtpServer = new Label
            {
                Text = "SMTP Sunucusu:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 65),
                Size = new Size(150, 25)
            };

            txtMailSmtpServer = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 62),
                Size = new Size(450, 25),
                Text = "smtp.gmail.com"
            };

            var labelSmtpPort = new Label
            {
                Text = "SMTP Port:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 100),
                Size = new Size(150, 25)
            };

            numMailSmtpPort = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 97),
                Size = new Size(100, 25),
                Minimum = 1,
                Maximum = 65535,
                Value = 587
            };

            chkMailSmtpSsl = new CheckBox
            {
                Text = "SSL/TLS Kullan",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(300, 100),
                Size = new Size(200, 25),
                Checked = true
            };

            var labelGondericiEmail = new Label
            {
                Text = "Gönderici E-Mail:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 135),
                Size = new Size(150, 25)
            };

            txtMailGondericiEmail = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 132),
                Size = new Size(450, 25),
                Text = "alphaptsnotif@gmail.com"
            };

            var labelGondericiParola = new Label
            {
                Text = "Gönderici Şifresi:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 170),
                Size = new Size(150, 25)
            };

            txtMailGondericiParola = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 167),
                Size = new Size(450, 25),
                PasswordChar = '*'
            };

            grp.Controls.Add(labelMailType);
            grp.Controls.Add(ddlMailType);
            grp.Controls.Add(labelSmtpServer);
            grp.Controls.Add(txtMailSmtpServer);
            grp.Controls.Add(labelSmtpPort);
            grp.Controls.Add(numMailSmtpPort);
            grp.Controls.Add(chkMailSmtpSsl);
            grp.Controls.Add(labelGondericiEmail);
            grp.Controls.Add(txtMailGondericiEmail);
            grp.Controls.Add(labelGondericiParola);
            grp.Controls.Add(txtMailGondericiParola);



            return grp;
        }

        private GroupBox CreateMailTriggersSettingsGroup()
        {
            var grp = new GroupBox
            {
                Text = "📬 Mail Gönderim Tetikleri",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 1000,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var font10 = new Font("Segoe UI", 10F, FontStyle.Bold);
            var y = 25;

            // ===== 1. HER ARAÇ GEÇİŞİNDE MAIL AT (Dropdown) =====
            chkHerAracGecisinde = new CheckBox
            {
                Text = "Her Araç Geçişinde Mail At",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, y),
                Size = new Size(200, 25),
                Checked = false,
                AutoSize = false
            };
            grp.Controls.Add(chkHerAracGecisinde);

            ddlHerAracGecisinde = new ComboBox
            {
                Font = font10,
                Location = new Point(220, y - 2),
                Size = new Size(280, 25),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            ddlHerAracGecisinde.Items.AddRange(new object[]
            {
                "Abone Araçlarda Mail Gönder",
                "Tanımsız Araçlar da Mail Gönder",
                "Her ikisi de"
            });
            ddlHerAracGecisinde.SelectedIndex = 2;
            grp.Controls.Add(ddlHerAracGecisinde);

            var lblHerAracMailDropdown = new Label
            {
                Text = "Mail:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Location = new Point(550, y),
                Size = new Size(45, 25),
                TextAlign = ContentAlignment.MiddleRight
            };
            grp.Controls.Add(lblHerAracMailDropdown);

            var txtHerAracMailDropdown = new TextBox
            {
                Font = font10,
                Location = new Point(600, y - 2),
                Size = new Size(450, 25),
                Text = ""
            };
            grp.Controls.Add(txtHerAracMailDropdown);

            y += 25;

            // ===== 2. PLAKA KAYIT EDİLDİĞİNDE GÖNDER =====
            chkMailPlaka = new CheckBox
            {
                Text = "Plaka Kayıt Edildiğinde Gönder",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, y),
                Size = new Size(300, 25),
                Checked = false,
                AutoSize = false
            };
            grp.Controls.Add(chkMailPlaka);

            var lblPlakaMailer = new Label
            {
                Text = "Mail:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Location = new Point(550, y),
                Size = new Size(45, 25),
                TextAlign = ContentAlignment.MiddleRight
            };
            grp.Controls.Add(lblPlakaMailer);

            txtMailPlaka = new TextBox
            {
                Font = font10,
                Location = new Point(600, y - 2),
                Size = new Size(450, 25),
                Text = ""
            };
            grp.Controls.Add(txtMailPlaka);

            y += 25;

            // ===== 3. FAZLA GEÇİŞ ALARMINDA GÖNDER =====
            chkMailFazla = new CheckBox
            {
                Text = "Fazla Geçiş Alarmında Gönder",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, y),
                Size = new Size(300, 25),
                Checked = false,
                AutoSize = false
            };
            grp.Controls.Add(chkMailFazla);

            var lblFazlaMailer = new Label
            {
                Text = "Mail:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Location = new Point(550, y),
                Size = new Size(45, 25),
                TextAlign = ContentAlignment.MiddleRight
            };
            grp.Controls.Add(lblFazlaMailer);

            txtMailFazla = new TextBox
            {
                Font = font10,
                Location = new Point(600, y - 2),
                Size = new Size(450, 25),
                Text = ""
            };
            grp.Controls.Add(txtMailFazla);

            y += 25;

            // ===== 4. KARA LİSTEDEKİ ARAÇ İÇİN GÖNDER =====
            chkMailKaraListeGeneral = new CheckBox
            {
                Text = "Kara Listedeki Araç İçin Gönder",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, y),
                Size = new Size(300, 25),
                Checked = false,
                AutoSize = false
            };
            grp.Controls.Add(chkMailKaraListeGeneral);

            var lblKaraListeMailer = new Label
            {
                Text = "Mail:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Location = new Point(550, y),
                Size = new Size(45, 25),
                TextAlign = ContentAlignment.MiddleRight
            };
            grp.Controls.Add(lblKaraListeMailer);

            txtMailKaraListeGeneral = new TextBox
            {
                Font = font10,
                Location = new Point(600, y - 2),
                Size = new Size(450, 25),
                Text = ""
            };
            grp.Controls.Add(txtMailKaraListeGeneral);

            y += 25;

            // ===== 5. TANIMSIZ ARAÇ HAREKET RAPORU =====
            CreateMailTriggerRow(grp, ref y, "Tanımsız Araç Hareket Raporunu Mail At",
                out chkMailTanimsizAracRaporu,
                out rbMailTanimsizResimli, out rbMailTanimsizResimsiz,
                out numMailTanimsizGun,
                out dtpMailTanimsizBaslangicSaati, out dtpMailTanimsizBitisSaati,
                out txtMailTanimsizAliciEmail, hasCheckbox: true, isChecked: false);

            // ===== 6. ABONE GEÇİŞ HAREKET RAPORU =====
            CreateMailTriggerRow(grp, ref y, "Abone Geçiş Hareket Raporunu Mail At",
                out chkMailAboneGecisRaporu,
                out rbMailAboneResimli, out rbMailAboneResimsiz,
                out numMailAboneGun,
                out dtpMailAboneBaslangicSaati, out dtpMailAboneBitisSaati,
                out txtMailAboneAliciEmail, hasCheckbox: true, isChecked: false);

            // ===== 7. KARA LİSTE ARAÇ RAPORU =====
            CreateMailTriggerRow(grp, ref y, "Kara Liste Araç Raporunu Mail At",
                out chkMailKaraListeRaporu,
                out rbMailKaraListeResimli, out rbMailKaraListeResimsiz,
                out numMailKaraListeGun,
                out dtpMailKaraListeBaslangicSaati, out dtpMailKaraListeBitisSaati,
                out txtMailKaraListeAliciEmail, hasCheckbox: true, isChecked: false);

            return grp;
        }

        private void CreateMailTriggerRow(GroupBox grp, ref int y,
            string labelText,
            out CheckBox checkbox,
            out RadioButton rbResimli, out RadioButton rbResimsiz,
            out NumericUpDown numGun,
            out DateTimePicker dtpBaslangicSaati, out DateTimePicker dtpBitisSaati,
            out TextBox txtAliciEmail, bool hasCheckbox = false, bool isChecked = false)
        {
            var font10 = new Font("Segoe UI", 10F, FontStyle.Bold);
            var font9 = new Font("Segoe UI", 9F);

            // Checkbox
            checkbox = new CheckBox
            {
                Text = labelText,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black,
                Location = new Point(20, y),
                Size = new Size(300, 25),
                Checked = isChecked,
                Visible = hasCheckbox,
                AutoSize = false
            };
            grp.Controls.Add(checkbox);

            // Label (hidden, kept for compatibility)
            var lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black,
                Location = new Point(hasCheckbox ? 50 : 20, y),
                Size = new Size(320, 25),
                TextAlign = ContentAlignment.MiddleLeft,
                Visible = false
            };
            grp.Controls.Add(lbl);

            // Resimli / Resimsiz
            rbResimli = new RadioButton
            {
                Text = "Resimli",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black,
                Location = new Point(370, y),
                Size = new Size(90, 25),
                Checked = true
            };
            grp.Controls.Add(rbResimli);

            rbResimsiz = new RadioButton
            {
                Text = "Resimsiz",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black,
                Location = new Point(470, y),
                Size = new Size(90, 25),
                Checked = false
            };
            grp.Controls.Add(rbResimsiz);

            // Gün Aralığı
            var lblGun = new Label
            {
                Text = "Gün",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black,
                Location = new Point(570, y),
                Size = new Size(35, 25),
                TextAlign = ContentAlignment.MiddleCenter
            };
            grp.Controls.Add(lblGun);

            numGun = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(610, y),
                Size = new Size(50, 25),
                Minimum = 0,
                Maximum = 365,
                Value = 1
            };
            grp.Controls.Add(numGun);

            // Saat
            dtpBitisSaati = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(670, y),
                Size = new Size(65, 25)
            };
            dtpBitisSaati.Value = DateTime.Today.AddHours(23).AddMinutes(59);
            grp.Controls.Add(dtpBitisSaati);

            // Başlangıç saati deklarasyonu ancak kullanılmayacak
            dtpBaslangicSaati = new DateTimePicker
            {
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true,
                Font = font10,
                Location = new Point(-100, -100),
                Size = new Size(1, 1),
                Visible = false
            };
            grp.Controls.Add(dtpBaslangicSaati);

            // Mail
            var lblMailer = new Label
            {
                Text = "Mail:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black,
                Location = new Point(745, y),
                Size = new Size(45, 25),
                TextAlign = ContentAlignment.MiddleRight
            };
            grp.Controls.Add(lblMailer);

            txtAliciEmail = new TextBox
            {
                Font = font10,
                Location = new Point(770, y),
                Size = new Size(280, 25),
                Text = ""
            };
            grp.Controls.Add(txtAliciEmail);

            y += 25;
        }

        private GroupBox CreateDatabaseConnectionGroup()
        {
            var grp = new GroupBox
            {
                Text = "🔌 Veritabanı Bağlantı Ayarları",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 750,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelServer = new Label
            {
                Text = "Sunucu Adresi:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 35),
                Size = new Size(150, 25)
            };

            txtDbServer = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 32),
                Size = new Size(300, 25),
                Text = "193.111.77.225"
            };

            var labelPort = new Label
            {
                Text = "Port:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(500, 35),
                Size = new Size(50, 25)
            };

            numDbPort = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(560, 32),
                Size = new Size(80, 25),
                Minimum = 1,
                Maximum = 65535,
                Value = 1433
            };

            var labelDbName = new Label
            {
                Text = "Veritabanı Adı:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 70),
                Size = new Size(150, 25)
            };

            txtDbName = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 67),
                Size = new Size(300, 25),
                Text = "AlphaCloud_DB"
            };

            var labelUsername = new Label
            {
                Text = "Kullanıcı Adı:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 105),
                Size = new Size(150, 25)
            };

            txtDbUsername = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 102),
                Size = new Size(300, 25),
                Text = "sa"
            };

            var labelPassword = new Label
            {
                Text = "Şifre:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 140),
                Size = new Size(150, 25)
            };

            txtDbPassword = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 137),
                Size = new Size(300, 25),
                PasswordChar = '*',
                Text = "595150TrkQQ"
            };

            chkDbTrustCertificate = new CheckBox
            {
                Text = "Sertifikaya Güven (TrustServerCertificate)",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 175),
                Size = new Size(400, 25),
                Checked = true
            };

            btnTestDbConnection = new Button
            {
                Text = "🔍 Bağlantıyı Test Et",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(180, 40),
                BackColor = ColorScheme.Secondary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(20, 210)
            };
            btnTestDbConnection.Click += BtnTestDbConnection_Click;

            grp.Controls.Add(labelServer);
            grp.Controls.Add(txtDbServer);
            grp.Controls.Add(labelPort);
            grp.Controls.Add(numDbPort);
            grp.Controls.Add(labelDbName);
            grp.Controls.Add(txtDbName);
            grp.Controls.Add(labelUsername);
            grp.Controls.Add(txtDbUsername);
            grp.Controls.Add(labelPassword);
            grp.Controls.Add(txtDbPassword);
            grp.Controls.Add(chkDbTrustCertificate);
            grp.Controls.Add(btnTestDbConnection);

            return grp;
        }

        private GroupBox CreateDatabaseManagementGroup()
        {
            var grp = new GroupBox
            {
                Text = "🛠️ Veritabanı Yönetimi",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 750,
                AutoSize = true,
                Padding = new Padding(10)
            };

            btnBackupDatabase = new Button
            {
                Text = "💾 Yedek Al",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(150, 40),
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(20, 35)
            };
            btnBackupDatabase.Click += BtnBackupDatabase_Click;

            btnRestoreDatabase = new Button
            {
                Text = "📥 Geri Yükle",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(150, 40),
                BackColor = Color.FromArgb(52, 152, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(180, 35)
            };
            btnRestoreDatabase.Click += BtnRestoreDatabase_Click;

            var lblInfo = new Label
            {
                Text = "⚠️ Yedekleme ve geri yükleme işlemleri veritabanı bağlantısını gerektirir.",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.Gray,
                Location = new Point(20, 85),
                Size = new Size(700, 25)
            };

            grp.Controls.Add(btnBackupDatabase);
            grp.Controls.Add(btnRestoreDatabase);
            grp.Controls.Add(lblInfo);

            return grp;
        }

        private GroupBox CreateServerSettingsGroup()
        {
            var grp = new GroupBox
            {
                Text = "🖥️ Sunucu Ayarları",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 750,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelServerUrl = new Label
            {
                Text = "Sunucu URL:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 35),
                Size = new Size(150, 25)
            };

            txtServerUrl = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 32),
                Size = new Size(300, 25),
                Text = "http://0.0.0.0"
            };

            var labelServerPort = new Label
            {
                Text = "Port:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(500, 35),
                Size = new Size(50, 25)
            };

            numServerPort = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(560, 32),
                Size = new Size(80, 25),
                Minimum = 1,
                Maximum = 65535,
                Value = 5000
            };

            chkServerAutoStart = new CheckBox
            {
                Text = "Uygulama başladığında sunucuyu otomatik başlat",
                Font = new Font("Segoe UI", 10F),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 70),
                Size = new Size(400, 25),
                Checked = true
            };

            chkServerEnableHttps = new CheckBox
            {
                Text = "HTTPS kullan (SSL/TLS)",
                Font = new Font("Segoe UI", 10F),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 100),
                Size = new Size(400, 25),
                Checked = false
            };

            var lblInfo = new Label
            {
                Text = "ℹ️ Sunucu ayarları değişikliği için uygulamayı yeniden başlatmanız gerekebilir.",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.Gray,
                Location = new Point(20, 135),
                Size = new Size(700, 25)
            };

            grp.Controls.Add(labelServerUrl);
            grp.Controls.Add(txtServerUrl);
            grp.Controls.Add(labelServerPort);
            grp.Controls.Add(numServerPort);
            grp.Controls.Add(chkServerAutoStart);
            grp.Controls.Add(chkServerEnableHttps);
            grp.Controls.Add(lblInfo);

            return grp;
        }

        private GroupBox CreateClientSettingsGroup()
        {
            var grp = new GroupBox
            {
                Text = "💻 İstemci Ayarları",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 750,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelClientApiUrl = new Label
            {
                Text = "API URL:",
                Font = new Font("Segoe UI", 10F),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 35),
                Size = new Size(150, 25)
            };

            txtClientApiUrl = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 32),
                Size = new Size(400, 25),
                Text = "http://localhost:5000"
            };

            var labelClientTimeout = new Label
            {
                Text = "Bağlantı Zaman Aşımı (sn):",
                Font = new Font("Segoe UI", 10F),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 70),
                Size = new Size(200, 25)
            };

            numClientTimeout = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(220, 67),
                Size = new Size(80, 25),
                Minimum = 5,
                Maximum = 300,
                Value = 30
            };

            btnTestServerConnection = new Button
            {
                Text = "🔍 Sunucu Bağlantısını Test Et",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(220, 40),
                BackColor = ColorScheme.Secondary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(20, 105)
            };
            btnTestServerConnection.Click += BtnTestServerConnection_Click;

            grp.Controls.Add(labelClientApiUrl);
            grp.Controls.Add(txtClientApiUrl);
            grp.Controls.Add(labelClientTimeout);
            grp.Controls.Add(numClientTimeout);
            grp.Controls.Add(btnTestServerConnection);

            return grp;
        }

        private Panel CreateButtonPanel()
        {
            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                BackColor = Color.White,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(15)
            };

            btnCancel = new Button
            {
                Text = "❌ İptal",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Size = new Size(140, 45),
                BackColor = Color.FromArgb(149, 165, 166),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(5),
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderSize = 0;

            btnSave = new Button
            {
                Text = "💾 Kaydet",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Size = new Size(140, 45),
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(5)
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            panel.Controls.Add(btnCancel);
            panel.Controls.Add(btnSave);

            return panel;
        }

        private void LoadSettings()
        {
            var settings = AppSettings.Instance;

            chkAutoOpenBarrier.Checked = settings.AutoOpenBarrier;
            chkUnknownVehicleAutoOpen.Checked = settings.UnknownVehicleAutoOpen;
            chkKeyboardShortcuts.Checked = settings.KeyboardShortcutsEnabled;
            numLogRetentionDays.Value = settings.LogRetentionDays;
            numBarrierOpenDuration.Value = settings.BarrierOpenDuration;
            numEmergencyModeInterval.Value = settings.EmergencyModeInterval;
            numEntryDuplicateTimeout.Value = settings.EntryDuplicatePlateTimeoutSeconds;
            numExitDuplicateTimeout.Value = settings.ExitDuplicatePlateTimeoutSeconds;

            // Mail Settings - UI'da saklanan değerler
            // Her Araç Geçişinde Mail At
            chkHerAracGecisinde.Checked = false;
            ddlHerAracGecisinde.SelectedIndex = 2;

            // Genel Ayarlar (İlk 3)
            chkMailPlaka.Checked = false;
            txtMailPlaka.Text = "";
            chkMailFazla.Checked = false;
            txtMailFazla.Text = "";
            chkMailKaraListeGeneral.Checked = false;
            txtMailKaraListeGeneral.Text = "";

            // Tanımsız Araç Raporu
            chkMailTanimsizAracRaporu.Checked = false;
            rbMailTanimsizResimli.Checked = false;
            rbMailTanimsizResimsiz.Checked = false;
            numMailTanimsizGun.Value = 5;
            dtpMailTanimsizBaslangicSaati.Value = DateTime.Today;
            dtpMailTanimsizBitisSaati.Value = DateTime.Today.AddHours(23).AddMinutes(59);
            txtMailTanimsizAliciEmail.Text = "";

            // Abone Geçiş Raporu
            chkMailAboneGecisRaporu.Checked = false;
            rbMailAboneResimli.Checked = false;
            rbMailAboneResimsiz.Checked = false;
            numMailAboneGun.Value = 1;
            dtpMailAboneBaslangicSaati.Value = DateTime.Today;
            dtpMailAboneBitisSaati.Value = DateTime.Today.AddHours(23).AddMinutes(59);
            txtMailAboneAliciEmail.Text = "";

            // Kara Liste Raporu
            chkMailKaraListeRaporu.Checked = false;
            rbMailKaraListeResimli.Checked = false;
            rbMailKaraListeResimsiz.Checked = false;
            numMailKaraListeGun.Value = 30;
            dtpMailKaraListeBaslangicSaati.Value = DateTime.Today;
            dtpMailKaraListeBitisSaati.Value = DateTime.Today.AddHours(23).AddMinutes(59);
            txtMailKaraListeAliciEmail.Text = "";

            // Mail Sunucu
            ddlMailType.SelectedIndex = 0; // Gmail
            txtMailSmtpServer.Text = "smtp.gmail.com";
            numMailSmtpPort.Value = 587;
            chkMailSmtpSsl.Checked = true;
            txtMailGondericiEmail.Text = "alphaptsnotif@gmail.com";
            txtMailGondericiParola.Text = "";
        }

        private void SaveSettings()
        {
            var settings = AppSettings.Instance;

            settings.AutoOpenBarrier = chkAutoOpenBarrier.Checked;
            settings.UnknownVehicleAutoOpen = chkUnknownVehicleAutoOpen.Checked;
            settings.KeyboardShortcutsEnabled = chkKeyboardShortcuts.Checked;
            settings.LogRetentionDays = (int)numLogRetentionDays.Value;
            settings.BarrierOpenDuration = (int)numBarrierOpenDuration.Value;
            settings.EmergencyModeInterval = (int)numEmergencyModeInterval.Value;
            settings.EntryDuplicatePlateTimeoutSeconds = (int)numEntryDuplicateTimeout.Value;
            settings.ExitDuplicatePlateTimeoutSeconds = (int)numExitDuplicateTimeout.Value;

            // Mail Settings - Şimdilik sadece UI'da saklanıyor
            // Her Araç Geçişinde Mail At
            var herAracAktif = chkHerAracGecisinde.Checked;
            var herAracSecimi = ddlHerAracGecisinde.SelectedItem?.ToString() ?? "Her ikisi de";

            // Genel Ayarlar (İlk 3)
            var mailPlakaAktif = chkMailPlaka.Checked;
            var mailPlakaAliciEmail = txtMailPlaka.Text;
            var mailFazlaAktif = chkMailFazla.Checked;
            var mailFazlaAliciEmail = txtMailFazla.Text;
            var mailKaraListeGeneralAktif = chkMailKaraListeGeneral.Checked;
            var mailKaraListeGeneralAliciEmail = txtMailKaraListeGeneral.Text;

            // Tanımsız Araç Raporu
            var mailTanimsizAktif = chkMailTanimsizAracRaporu.Checked;
            var mailTanimsizResimli = rbMailTanimsizResimli.Checked;
            var mailTanimsizGun = (int)numMailTanimsizGun.Value;
            var mailTanimsizBaslangicSaati = dtpMailTanimsizBaslangicSaati.Value;
            var mailTanimsizBitisSaati = dtpMailTanimsizBitisSaati.Value;
            var mailTanimsizAliciEmail = txtMailTanimsizAliciEmail.Text;

            // Abone Geçiş Raporu
            var mailAboneAktif = chkMailAboneGecisRaporu.Checked;
            var mailAboneResimli = rbMailAboneResimli.Checked;
            var mailAboneGun = (int)numMailAboneGun.Value;
            var mailAboneBaslangicSaati = dtpMailAboneBaslangicSaati.Value;
            var mailAboneBitisSaati = dtpMailAboneBitisSaati.Value;
            var mailAboneAliciEmail = txtMailAboneAliciEmail.Text;

            // Kara Liste Raporu
            var mailKaraListeAktif = chkMailKaraListeRaporu.Checked;
            var mailKaraListeResimli = rbMailKaraListeResimli.Checked;
            var mailKaraListeGun = (int)numMailKaraListeGun.Value;
            var mailKaraListeBaslangicSaati = dtpMailKaraListeBaslangicSaati.Value;
            var mailKaraListeBitisSaati = dtpMailKaraListeBitisSaati.Value;
            var mailKaraListeAliciEmail = txtMailKaraListeAliciEmail.Text;

            // Mail Sunucu
            var mailType = ddlMailType.SelectedItem?.ToString() ?? "Gmail";
            var smtpServer = txtMailSmtpServer.Text;
            var smtpPort = (int)numMailSmtpPort.Value;
            var gondericiEmail = txtMailGondericiEmail.Text;
            var gondericiParola = txtMailGondericiParola.Text;
            var smtpSsl = chkMailSmtpSsl.Checked;

            settings.SaveToDatabase();
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                SaveSettings();
                MessageBox.Show("Ayarlar başarıyla kaydedildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show($"Dosya işlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ayarlar kaydedilirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnSystemInfo_Click(object sender, EventArgs e)
        {
            try
            {
                // TODO: API bağlantı bilgilerini al (config'den ya da settings'den)
                // Şimdilik örnek: string serverUrl = "http://localhost:5000";
                // string authToken = GetAuthToken();

                if (_apiService == null)
                {
                    MessageBox.Show("Sunucu bağlantısı yapılandırılmadı", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var systemInfo = await _apiService.GetSystemInfoAsync();
                if (systemInfo != null)
                {
                    var message = $@"
🖥️ SUNUCU BİLGİSİ

📛 Sunucu Adı: {systemInfo.ServerName}
📦 Versiyonu: {systemInfo.ServerVersion}
🗄️ Veritabanı: {systemInfo.DatabaseName}
📁 Resim Yolu: {systemInfo.ImagesPath}
⏰ Sunucu Saati: {systemInfo.CurrentTime:yyyy-MM-dd HH:mm:ss}

📊 İSTATİSTİKLER
🎥 Aktif Kameralar: {systemInfo.ActiveCameras}
👥 Toplam Abone: {systemInfo.TotalSubscribers}
📋 Toplam Log: {systemInfo.TotalAccessLogs}
";
                    MessageBox.Show(message, "Sistem Bilgisi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                MessageBox.Show($"Ağ hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (TaskCanceledException ex)
            {
                MessageBox.Show($"Bağlantı zaman aşımı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sistem bilgisi alınamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnRemoteImagePath_Click(object sender, EventArgs e)
        {
            try
            {
                if (_apiService == null)
                {
                    MessageBox.Show("Sunucu bağlantısı yapılandırılmadı", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var imagesPath = await _apiService.GetImagesPathAsync();
                if (imagesPath != null)
                {
                    string status = imagesPath.IsAccessible ? "✓ ERİŞİLEBİLİR" : "✗ ERİŞİLEMEZ";
                    var message = $@"
📁 SUNUCUDAKI RESİMLER KLASÖRÜ

Yol: {imagesPath.ImagesPath}
Durum: {status}
";
                    MessageBox.Show(message, "Resim Klasörü", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                MessageBox.Show($"Ağ hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (TaskCanceledException ex)
            {
                MessageBox.Show($"Bağlantı zaman aşımı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Resim yolu alınamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnTestDbConnection_Click(object sender, EventArgs e)
        {
            try
            {
                var connectionString = $"Server={txtDbServer.Text},{numDbPort.Value};Database={txtDbName.Text};User Id={txtDbUsername.Text};Password={txtDbPassword.Text};Encrypt=false;TrustServerCertificate={chkDbTrustCertificate.Checked};";

                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    MessageBox.Show("✅ Veritabanı bağlantısı başarılı!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"❌ Veritabanı bağlantı hatası:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Beklenmeyen hata:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnBackupDatabase_Click(object sender, EventArgs e)
        {
            try
            {
                using (var saveDialog = new SaveFileDialog())
                {
                    saveDialog.Filter = "SQL Backup Files (*.bak)|*.bak|All Files (*.*)|*.*";
                    saveDialog.Title = "Veritabanı Yedeği Kaydet";
                    saveDialog.FileName = $"{txtDbName.Text}_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.bak";

                    if (saveDialog.ShowDialog() == DialogResult.OK)
                    {
                        var connectionString = $"Server={txtDbServer.Text},{numDbPort.Value};Database={txtDbName.Text};User Id={txtDbUsername.Text};Password={txtDbPassword.Text};Encrypt=false;TrustServerCertificate={chkDbTrustCertificate.Checked};";

                        using (var connection = new SqlConnection(connectionString))
                        {
                            connection.Open();
                            var backupQuery = $"BACKUP DATABASE [{txtDbName.Text}] TO DISK = '{saveDialog.FileName}' WITH FORMAT, INIT, NAME = 'Full Backup', SKIP, NOREWIND, NOUNLOAD, STATS = 10";

                            using (var command = new SqlCommand(backupQuery, connection))
                            {
                                command.CommandTimeout = 300;
                                command.ExecuteNonQuery();
                            }
                        }

                        MessageBox.Show($"✅ Veritabanı yedeği başarıyla oluşturuldu!\n\nDosya: {saveDialog.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"❌ Yedekleme hatası:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Beklenmeyen hata:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnRestoreDatabase_Click(object sender, EventArgs e)
        {
            try
            {
                using (var openDialog = new OpenFileDialog())
                {
                    openDialog.Filter = "SQL Backup Files (*.bak)|*.bak|All Files (*.*)|*.*";
                    openDialog.Title = "Veritabanı Yedeği Seç";

                    if (openDialog.ShowDialog() == DialogResult.OK)
                    {
                        var result = MessageBox.Show(
                            "⚠️ UYARI: Bu işlem mevcut veritabanını tamamen silecek ve yedeği geri yükleyecektir!\n\nDevam etmek istediğinizden emin misiniz?",
                            "Onay",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning
                        );

                        if (result == DialogResult.Yes)
                        {
                            var connectionString = $"Server={txtDbServer.Text},{numDbPort.Value};Database=master;User Id={txtDbUsername.Text};Password={txtDbPassword.Text};Encrypt=false;TrustServerCertificate={chkDbTrustCertificate.Checked};";

                            using (var connection = new SqlConnection(connectionString))
                            {
                                connection.Open();

                                var killConnectionsQuery = $@"
                                    ALTER DATABASE [{txtDbName.Text}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                                    RESTORE DATABASE [{txtDbName.Text}] FROM DISK = '{openDialog.FileName}' WITH REPLACE;
                                    ALTER DATABASE [{txtDbName.Text}] SET MULTI_USER;
                                ";

                                using (var command = new SqlCommand(killConnectionsQuery, connection))
                                {
                                    command.CommandTimeout = 300;
                                    command.ExecuteNonQuery();
                                }
                            }

                            MessageBox.Show($"✅ Veritabanı başarıyla geri yüklendi!\n\nDosya: {openDialog.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"❌ Geri yükleme hatası:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Beklenmeyen hata:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnTestServerConnection_Click(object sender, EventArgs e)
        {
            try
            {
                using (var client = new System.Net.Http.HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds((double)numClientTimeout.Value);
                    var response = await client.GetAsync($"{txtClientApiUrl.Text}/api/health");

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("✅ Sunucu bağlantısı başarılı!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show($"⚠️ Sunucu yanıt verdi ancak durum kodu: {response.StatusCode}", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                MessageBox.Show($"❌ Sunucu bağlantı hatası:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (TaskCanceledException)
            {
                MessageBox.Show($"❌ Bağlantı zaman aşımına uğradı ({numClientTimeout.Value} saniye)", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Beklenmeyen hata:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void InitializeApiService(string serverUrl, string authToken)
        {
            _apiService = new ApiSettingsService(serverUrl, authToken);
        }
    }
}
