using System;
using System.Drawing;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public class DatabaseSettingsForm : Form
    {
        private Label labelTitle;
        private GroupBox grpDatabaseType;
        private GroupBox grpLocalDbSettings;
        private GroupBox grpServerDbSettings;
        private GroupBox grpBackupSettings;
        private GroupBox grpImagesSettings;
        private Button btnSave;
        private Button btnCancel;

        // Database Type Selection
        private RadioButton rbLocalDb;
        private RadioButton rbServerDatabase;

        // LocalDB Settings
        private TextBox txtLocalDbPath;
        private Button btnBrowseLocalDb;

        // Server Database Settings
        private RadioButton rbSqlEncrypted;
        private RadioButton rbSqlUnencrypted;
        private TextBox txtServerAddress;
        private TextBox txtDatabaseName;
        private TextBox txtSqlUsername;
        private TextBox txtSqlPassword;
        private Button btnTestConnection;

        // Backup Settings
        private CheckBox chkBackupEnabled;
        private NumericUpDown numBackupDays;

        // Images Settings
        private TextBox txtImagePath;
        private Button btnBrowseImagePath;

        public DatabaseSettingsForm()
        {
            try
            {
                InitializeComponents();
                LoadSettings();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Veritabanı Ayarları yüklenirken hata oluştu:\n\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw;
            }
        }

        private void InitializeComponents()
        {
            this.Text = "Veritabanı Ayarları";
            this.Size = new Size(1000, 850);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = ColorScheme.Background;

            labelTitle = new Label
            {
                Text = "🗄️ VERİTABANI AYARLARI",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = ColorScheme.Primary,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 60,
                Padding = new Padding(10)
            };

            var scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ColorScheme.Background
            };

            var flowLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(10),
                BackColor = ColorScheme.Background
            };

            grpDatabaseType = CreateDatabaseTypeGroup();
            flowLayout.Controls.Add(grpDatabaseType);

            grpLocalDbSettings = CreateLocalDbSettingsGroup();
            flowLayout.Controls.Add(grpLocalDbSettings);

            grpServerDbSettings = CreateServerDbSettingsGroup();
            flowLayout.Controls.Add(grpServerDbSettings);

            grpBackupSettings = CreateBackupSettingsGroup();
            flowLayout.Controls.Add(grpBackupSettings);

            grpImagesSettings = CreateImagesSettingsGroup();
            flowLayout.Controls.Add(grpImagesSettings);

            scrollPanel.Controls.Add(flowLayout);

            var buttonPanel = CreateButtonPanel();
            buttonPanel.Dock = DockStyle.Bottom;

            this.Controls.Add(scrollPanel);
            this.Controls.Add(buttonPanel);
            this.Controls.Add(labelTitle);

            // Event handlers
            rbLocalDb.CheckedChanged += (s, e) => UpdateDatabaseSettings();
            rbServerDatabase.CheckedChanged += (s, e) => UpdateDatabaseSettings();
        }

        private GroupBox CreateDatabaseTypeGroup()
        {
            var grp = new GroupBox
            {
                Text = "📊 Database Seçimi",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 750,
                AutoSize = true,
                Padding = new Padding(10)
            };

            rbLocalDb = new RadioButton
            {
                Text = "Ms Sql LocalDB",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(200, 25),
                Checked = true
            };

            rbServerDatabase = new RadioButton
            {
                Text = "Ms Sql Server Database",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(250, 30),
                Size = new Size(250, 25),
                Checked = false
            };

            grp.Controls.Add(rbLocalDb);
            grp.Controls.Add(rbServerDatabase);

            return grp;
        }

        private GroupBox CreateLocalDbSettingsGroup()
        {
            var grp = new GroupBox
            {
                Text = "💾 Ms Sql LocalDB Ayarları",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 650,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelDbPath = new Label
            {
                Text = "Database / AlphaDB.mdf",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(200, 25)
            };

            grp.Controls.Add(labelDbPath);

            return grp;
        }

        private GroupBox CreateServerDbSettingsGroup()
        {
            var grp = new GroupBox
            {
                Text = "🌐 Sql Server Database Ayarları",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 650,
                AutoSize = true,
                Padding = new Padding(10)
            };

            rbSqlEncrypted = new RadioButton
            {
                Text = "SQL Şifreli Bağlantı",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(180, 25),
                Checked = true
            };

            rbSqlUnencrypted = new RadioButton
            {
                Text = "SQL Şifresiz Bağlantı",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(220, 30),
                Size = new Size(200, 25),
                Checked = false
            };

            var labelServerAddr = new Label
            {
                Text = "Sunucu Adresi",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 65),
                Size = new Size(120, 25)
            };

            var labelColon1 = new Label
            {
                Text = ":",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(140, 65),
                Size = new Size(10, 25)
            };

            txtServerAddress = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(155, 62),
                Size = new Size(200, 25),
                Text = "."
            };

            var labelDbName = new Label
            {
                Text = "Database Adı",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 100),
                Size = new Size(120, 25)
            };

            var labelColon2 = new Label
            {
                Text = ":",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(140, 100),
                Size = new Size(10, 25)
            };

            txtDatabaseName = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(155, 97),
                Size = new Size(200, 25),
                Text = "AlphaDB"
            };

            var labelUsername = new Label
            {
                Text = "Sql Kullanıcı Adı",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 135),
                Size = new Size(120, 25)
            };

            var labelColon3 = new Label
            {
                Text = ":",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(140, 135),
                Size = new Size(10, 25)
            };

            txtSqlUsername = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(155, 132),
                Size = new Size(120, 25),
                Text = "sa"
            };

            var labelPassword = new Label
            {
                Text = "Database Şifresi",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 170),
                Size = new Size(120, 25)
            };

            var labelColon4 = new Label
            {
                Text = ":",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(140, 170),
                Size = new Size(10, 25)
            };

            txtSqlPassword = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(155, 167),
                Size = new Size(120, 25),
                PasswordChar = '*'
            };

            btnTestConnection = new Button
            {
                Text = "Bağlantıyı\nKontrol Et",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Size = new Size(100, 50),
                Location = new Point(300, 155),
                BackColor = Color.FromArgb(41, 128, 185),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnTestConnection.Click += BtnTestConnection_Click;

            grp.Controls.Add(rbSqlEncrypted);
            grp.Controls.Add(rbSqlUnencrypted);
            grp.Controls.Add(labelServerAddr);
            grp.Controls.Add(labelColon1);
            grp.Controls.Add(txtServerAddress);
            grp.Controls.Add(labelDbName);
            grp.Controls.Add(labelColon2);
            grp.Controls.Add(txtDatabaseName);
            grp.Controls.Add(labelUsername);
            grp.Controls.Add(labelColon3);
            grp.Controls.Add(txtSqlUsername);
            grp.Controls.Add(labelPassword);
            grp.Controls.Add(labelColon4);
            grp.Controls.Add(txtSqlPassword);
            grp.Controls.Add(btnTestConnection);

            return grp;
        }

        private GroupBox CreateBackupSettingsGroup()
        {
            var grp = new GroupBox
            {
                Text = "💾 Database Yedekleme",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 750,
                AutoSize = true,
                Padding = new Padding(10)
            };

            chkBackupEnabled = new CheckBox
            {
                Text = "Yedek Alma İşlemi Aktif",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(300, 25),
                Checked = true
            };

            var labelBackupDays = new Label
            {
                Text = "Yedekleme Süresi Gün:",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 65),
                Size = new Size(150, 25)
            };

            numBackupDays = new NumericUpDown
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(180, 62),
                Size = new Size(80, 25),
                Minimum = 1,
                Maximum = 30,
                Value = 5
            };

            grp.Controls.Add(chkBackupEnabled);
            grp.Controls.Add(labelBackupDays);
            grp.Controls.Add(numBackupDays);

            return grp;
        }

        private GroupBox CreateImagesSettingsGroup()
        {
            var grp = new GroupBox
            {
                Text = "📸 Resim Yolu",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                Width = 650,
                AutoSize = true,
                Padding = new Padding(10)
            };

            var labelImagePath = new Label
            {
                Text = "Resimler",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(20, 30),
                Size = new Size(100, 25)
            };

            var labelColon = new Label
            {
                Text = ":",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Location = new Point(120, 30),
                Size = new Size(10, 25)
            };

            txtImagePath = new TextBox
            {
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(135, 27),
                Size = new Size(250, 25),
                Text = @"Resimler\"
            };

            btnBrowseImagePath = new Button
            {
                Text = "Klasör Seç",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(395, 25),
                Size = new Size(100, 28),
                BackColor = ColorScheme.Secondary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnBrowseImagePath.Click += BtnBrowseImagePath_Click;

            grp.Controls.Add(labelImagePath);
            grp.Controls.Add(labelColon);
            grp.Controls.Add(txtImagePath);
            grp.Controls.Add(btnBrowseImagePath);

            return grp;
        }

        private Panel CreateButtonPanel()
        {
            var panel = new Panel
            {
                Height = 60,
                BackColor = ColorScheme.Background,
                BorderStyle = BorderStyle.FixedSingle
            };

            btnSave = new Button
            {
                Text = "💾 Kaydet",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Size = new Size(140, 45),
                Location = new Point(panel.Width - 290, 7),
                BackColor = Color.FromArgb(39, 174, 96),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Right
            };
            btnSave.Click += BtnSave_Click;

            btnCancel = new Button
            {
                Text = "❌ İptal",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Size = new Size(140, 45),
                Location = new Point(panel.Width - 150, 7),
                BackColor = Color.FromArgb(231, 76, 60),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Right
            };
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            panel.Controls.Add(btnSave);
            panel.Controls.Add(btnCancel);

            return panel;
        }

        private void UpdateDatabaseSettings()
        {
            bool isLocalDb = rbLocalDb.Checked;
            grpLocalDbSettings.Visible = isLocalDb;
            grpServerDbSettings.Visible = !isLocalDb;
        }

        private void LoadSettings()
        {
            // Just update the UI, don't do database operations
            UpdateDatabaseSettings();
        }

        private void SaveSettings()
        {
            try
            {
                // Create Ayarlar folder if not exists
                string ayarlarFolder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "..", "..", "Ayarlar");
                ayarlarFolder = System.IO.Path.GetFullPath(ayarlarFolder);
                
                if (!System.IO.Directory.Exists(ayarlarFolder))
                    System.IO.Directory.CreateDirectory(ayarlarFolder);

                // Create JSON object
                var settings = new
                {
                    DatabaseType = rbLocalDb.Checked ? "LocalDB" : "SqlServer",
                    LocalDbPath = txtLocalDbPath?.Text ?? "",
                    SqlServerAddress = txtServerAddress?.Text ?? "",
                    SqlDatabaseName = txtDatabaseName?.Text ?? "",
                    SqlUsername = txtSqlUsername?.Text ?? "",
                    SqlPassword = txtSqlPassword?.Text ?? "",
                    SqlEncrypted = rbSqlEncrypted.Checked,
                    BackupEnabled = chkBackupEnabled.Checked,
                    BackupDays = (int)numBackupDays.Value,
                    ImagesPath = txtImagePath?.Text ?? "",
                    SavedAt = System.DateTime.Now
                };

                // Save to JSON file
                string jsonFile = System.IO.Path.Combine(ayarlarFolder, "DatabaseSettings.json");
                string jsonContent = Newtonsoft.Json.JsonConvert.SerializeObject(settings, Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(jsonFile, jsonContent);

                System.Diagnostics.Debug.WriteLine($"Ayarlar kaydedildi: {jsonFile}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SaveSettings Hata: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        private string GetConnectionString()
        {
            if (rbLocalDb.Checked)
            {
                return $"Server=(localdb)\\mssqllocaldb;Integrated Security=true;Initial Catalog=AlphaDB;";
            }
            else
            {
                string encryption = rbSqlEncrypted.Checked ? "true" : "false";
                return $"Server={txtServerAddress.Text};Database={txtDatabaseName.Text};User Id={txtSqlUsername.Text};Password={txtSqlPassword.Text};Encrypt={encryption};TrustServerCertificate=true;";
            }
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
            catch (Exception ex)
            {
                MessageBox.Show($"Ayarlar kaydedilirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnTestConnection_Click(object sender, EventArgs e)
        {
            try
            {
                if (rbLocalDb.Checked)
                {
                    // LocalDB bağlantısı test et
                    string connectionString = $"Server=(localdb)\\mssqllocaldb;Integrated Security=true;";
                    using (var connection = new System.Data.SqlClient.SqlConnection(connectionString))
                    {
                        connection.Open();
                        MessageBox.Show("✅ LocalDB bağlantısı başarılı!", "Bağlantı Testi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        connection.Close();
                    }
                }
                else
                {
                    // SQL Server bağlantısı test et
                    string encryption = rbSqlEncrypted.Checked ? "true" : "false";
                    string connectionString = $"Server={txtServerAddress.Text};Database={txtDatabaseName.Text};" +
                        $"User Id={txtSqlUsername.Text};Password={txtSqlPassword.Text};" +
                        $"Encrypt={encryption};TrustServerCertificate=true;";
                    
                    using (var connection = new System.Data.SqlClient.SqlConnection(connectionString))
                    {
                        connection.Open();
                        MessageBox.Show("✅ SQL Server bağlantısı başarılı!", "Bağlantı Testi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        connection.Close();
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"❌ Veritabanı bağlantı hatası:\n{ex.Message}", "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Hata:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnBrowseLocalDb_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = "MDF Files (*.mdf)|*.mdf|All Files (*.*)|*.*";
                dialog.Title = "AlphaDB.mdf dosyasını seçin";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    txtLocalDbPath.Text = dialog.FileName;
                }
            }
        }

        private void BtnBrowseImagePath_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Resim klasörünü seçin";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    txtImagePath.Text = dialog.SelectedPath;
                }
            }
        }
    }
}
