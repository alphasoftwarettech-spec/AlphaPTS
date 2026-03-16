using System;
using System.Collections.Generic;
using System.Data;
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
    public class UserManagementForm : Form
    {
        private readonly DatabaseHelper _db;
        private readonly UserRepository _userRepository;
        private readonly SystemLogHelper _logHelper;
        private readonly int _currentUserId = 1; // şimdilik sabit admin
        private readonly string _currentUsername = "Admin"; // TODO: Get from session

        private TextBox txtUsername;
        private TextBox txtPassword;
        private TextBox txtPasswordRepeat;
        private TextBox txtFullName;
        private TextBox txtEmail;
        private TextBox txtPhone;
        private ComboBox cmbRole;
        private ComboBox cmbDoor;
        private ComboBox cmbLanguage;
        private CheckBox chkIsActive;

        // Yetki kutuları
        private CheckBox chkSelectAllPermissions;
        private CheckBox chkAboneTanimlama;
        private CheckBox chkAboneEkleSil;
        private CheckBox chkKaraListe;
        private CheckBox chkGecisGrubu;
        private CheckBox chkKullaniciTanimlama;
        private CheckBox chkBlokTanimlama;
        private CheckBox chkAboneIcDisRapor;
        private CheckBox chkTanimsizAracRapor;
        private CheckBox chkYasakliAracRapor;
        private CheckBox chkMisafirAracRapor;
        private CheckBox chkKameraTanimlama;
        private CheckBox chkGenelSistemAyar;
        private CheckBox chkDatabaseAyar;
        private CheckBox chkSistemLogRapor;
        private CheckBox chkAboneKayitRapor;

        private TextBox txtSearch;
        private DataGridView gridUsers;

        private Button btnNew;
        private Button btnSave;
        private Button btnDelete;

        private int? _selectedUserId;

        public UserManagementForm(DatabaseHelper db)
        {
            _db = db;
            _userRepository = new UserRepository(db);
            
            // Initialize logging
            var logRepository = new SystemLogRepository(db);
            var logService = new SystemLogService(logRepository);
            _logHelper = new SystemLogHelper(logService);

            InitializeComponent();
            LoadRoles();
            LoadDoorOptions();
            LoadUsers();

            // Kullanıcı tablosunu form genişliğine göre hizala
            if (gridUsers != null)
            {
                gridUsers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                if (gridUsers.Columns.Count >= 4)
                {
                    gridUsers.Columns[1].HeaderText = "Kullanıcı Adı";
                    gridUsers.Columns[2].HeaderText = "Şifre";
                    gridUsers.Columns[3].HeaderText = "Yetki";
                    gridUsers.Columns[4].HeaderText = "Tarih Saat";
                }
            }
        }

        private void InitializeComponent()
        {
            Text = "Kullanıcı Tanımlama Formu";
            Size = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterParent;

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };

            // Üst blok (Kullanıcı alanları + yetkiler) biraz daha aşağıda ve yüksek olsun
            // Üst blok (Kullanıcı alanları + yetkiler) daha aşağıda ve daha yüksek dursun
            // böylece yetkiler ve Aktif kutusu tamamen görünsün, alt grid tam formun aşağısına gelsin
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 340));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var topPanel = CreateTopPanel();
            var bottomPanel = CreateBottomPanel();

            mainLayout.Controls.Add(topPanel, 0, 0);
            mainLayout.Controls.Add(bottomPanel, 0, 1);

            Controls.Add(mainLayout);
        }

        private Control CreateTopPanel()
        {
            var group = new GroupBox
            {
                Text = "Kullanıcı Tanımlama İşlemleri",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 8,
                Padding = new Padding(10)
            };

            // 0: etiketler, 1: alanlar, 2: yetki paneli, 3: buton paneli
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));   // etiketler
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));     // alanlar (daha dar)
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));     // yetkiler (daha geniş alan)
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));   // Yeni / Sil / Kaydet

            int row = 0;

            // Kullanıcı Adı
            layout.Controls.Add(CreateLabel("Kullanıcı Adı :"), 0, row);
            txtUsername = CreateTextBox();
            layout.Controls.Add(txtUsername, 1, row);

            // Şifre
            row++;
            layout.Controls.Add(CreateLabel("Şifre :"), 0, row);
            txtPassword = CreatePasswordBox();
            layout.Controls.Add(txtPassword, 1, row);

            // Şifre Tekrar
            row++;
            layout.Controls.Add(CreateLabel("Şifre Tekrar :"), 0, row);
            txtPasswordRepeat = CreatePasswordBox();
            layout.Controls.Add(txtPasswordRepeat, 1, row);

            // Ad Soyad
            row++;
            layout.Controls.Add(CreateLabel("Ad Soyad :"), 0, row);
            txtFullName = CreateTextBox();
            layout.Controls.Add(txtFullName, 1, row);

            // E-posta
            row++;
            layout.Controls.Add(CreateLabel("E-posta :"), 0, row);
            txtEmail = CreateTextBox();
            layout.Controls.Add(txtEmail, 1, row);

            // Telefon
            row++;
            layout.Controls.Add(CreateLabel("Telefon :"), 0, row);
            txtPhone = CreateTextBox();
            layout.Controls.Add(txtPhone, 1, row);

            // Yetkisi
            row++;
            layout.Controls.Add(CreateLabel("Yetkisi :"), 0, row);
            cmbRole = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbRole.SelectedIndexChanged += CmbRole_SelectedIndexChanged;
            layout.Controls.Add(cmbRole, 1, row);

            // Kapı Yetkisi
            row++;
            layout.Controls.Add(CreateLabel("Kapı Yetkisi :"), 0, row);
            cmbDoor = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            layout.Controls.Add(cmbDoor, 1, row);

            // Dil Seçimi
            row++;
            layout.Controls.Add(CreateLabel("Dil Seçimi :"), 0, row);
            cmbLanguage = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbLanguage.Items.Add("Türkçe");
            cmbLanguage.Items.Add("English");
            cmbLanguage.SelectedIndex = 0;
            layout.Controls.Add(cmbLanguage, 1, row);

            // Aktif
            row++;
            layout.Controls.Add(CreateLabel(string.Empty), 0, row);
            chkIsActive = new CheckBox
            {
                Text = "Aktif",
                Dock = DockStyle.Left,
                Checked = true
            };
            layout.Controls.Add(chkIsActive, 1, row);

            // Sağdaki büyük yetki paneli (tek tek işaretlenecek)
            var permPanel = CreatePermissionPanel();
            layout.Controls.Add(permPanel, 2, 0);
            layout.SetRowSpan(permPanel, row + 1);

            // En sağdaki buton paneli (Yeni / Sil / Kaydet)
            var buttonsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            btnNew = CreateActionButton("Yeni", Color.FromArgb(33, 150, 243));
            btnNew.Click += BtnNew_Click;
            buttonsPanel.Controls.Add(btnNew);

            btnDelete = CreateActionButton("Sil", Color.FromArgb(244, 67, 54));
            btnDelete.Click += BtnDelete_Click;
            buttonsPanel.Controls.Add(btnDelete);

            btnSave = CreateActionButton("Kaydet", Color.FromArgb(76, 175, 80));
            btnSave.Click += BtnSave_Click;
            buttonsPanel.Controls.Add(btnSave);

            layout.Controls.Add(buttonsPanel, 3, 0);
            layout.SetRowSpan(buttonsPanel, row + 1);

            group.Controls.Add(layout);
            return group;
        }

        private Control CreateBottomPanel()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight
            };

            txtSearch = new TextBox
            {
                Width = 250
            };
            var btnSearch = new Button
            {
                Text = "Ara",
                Width = 80
            };
            btnSearch.Click += (s, e) => ApplySearchFilter();

            searchPanel.Controls.Add(new Label
            {
                Text = "Tüm Alanlarda Ara",
                AutoSize = true,
                Margin = new Padding(3, 8, 10, 3),
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            });
            searchPanel.Controls.Add(txtSearch);
            searchPanel.Controls.Add(btnSearch);

            gridUsers = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoGenerateColumns = false
            };
            gridUsers.SelectionChanged += GridUsers_SelectionChanged;

            gridUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Id",
                HeaderText = "Id",
                Visible = false
            });
            gridUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "Username",
                HeaderText = "Kullanıcı Adı",
                Width = 150
            });
            gridUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "PasswordMasked",
                HeaderText = "Şifre",
                Width = 80
            });
            gridUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "RoleName",
                HeaderText = "Yetki",
                Width = 120
            });
            gridUsers.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "CreatedDate",
                HeaderText = "Tarih Saat",
                Width = 160,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy HH:mm:ss" }
            });

            panel.Controls.Add(searchPanel, 0, 0);
            panel.Controls.Add(gridUsers, 0, 1);
            gridUsers.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            gridUsers.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            return panel;
        }

        private static Label CreateLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
        }

        private static TextBox CreateTextBox()
        {
            return new TextBox
            {
                Dock = DockStyle.Fill
            };
        }

        private static TextBox CreatePasswordBox()
        {
            return new TextBox
            {
                Dock = DockStyle.Fill,
                UseSystemPasswordChar = true
            };
        }

        private static Button CreateActionButton(string text, Color backColor)
        {
            return new Button
            {
                Text = text,
                Width = 130,
                Height = 40,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(5),
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
        }

        private Control CreatePermissionPanel()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 10
            };

            for (int i = 0; i < 2; i++)
                panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            for (int i = 0; i < 10; i++)
                panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));

            // Tümünü Seç
            chkSelectAllPermissions = new CheckBox
            {
                Text = "Tümünü Seç",
                AutoSize = true,
                Dock = DockStyle.Fill
            };
            chkSelectAllPermissions.CheckedChanged += (s, e) =>
            {
                bool isChecked = chkSelectAllPermissions.Checked;
                foreach (var chk in GetAllPermissionCheckboxes())
                {
                    chk.Checked = isChecked;
                }
            };
            panel.Controls.Add(chkSelectAllPermissions, 0, 0);
            panel.SetColumnSpan(chkSelectAllPermissions, 2);

            // Yetki kutuları
            chkAboneTanimlama = CreatePermCheckBox("Abone Tanımlama");
            chkAboneEkleSil = CreatePermCheckBox("Abone Ekle-Sil");
            chkKaraListe = CreatePermCheckBox("Kara Liste Araç Tanımlama");
            chkGecisGrubu = CreatePermCheckBox("Geçiş Grubu Tanımlama");
            chkKullaniciTanimlama = CreatePermCheckBox("Kullanıcı Tanımlama");
            chkBlokTanimlama = CreatePermCheckBox("Blok Tanımlama");
            chkAboneIcDisRapor = CreatePermCheckBox("Abone ve İçerde-Dışarıda Raporu");
            chkTanimsizAracRapor = CreatePermCheckBox("Tanımsız Araç Geçiş Raporu");
            chkYasakliAracRapor = CreatePermCheckBox("Yasaklı Araç Hareket Raporu");
            chkMisafirAracRapor = CreatePermCheckBox("Misafir Araç Raporu");
            chkKameraTanimlama = CreatePermCheckBox("Kamera Tanımlama");
            chkGenelSistemAyar = CreatePermCheckBox("Genel Sistem Ayarları");
            chkDatabaseAyar = CreatePermCheckBox("Database Ayarları");
            chkSistemLogRapor = CreatePermCheckBox("Sistem Log Raporu");
            chkAboneKayitRapor = CreatePermCheckBox("Abone Kayıt Raporu");

            // Sıralı yerleşim: satır 1'den itibaren sol-sağ, alt alta
            // Sol sütunda 8 yetki, sağda 7 yetki olacak şekilde sıralama.
            panel.Controls.Add(chkAboneTanimlama, 0, 1);
            panel.Controls.Add(chkAboneEkleSil, 1, 1);

            panel.Controls.Add(chkAboneKayitRapor, 0, 2);
            panel.Controls.Add(chkKaraListe, 1, 2);

            panel.Controls.Add(chkGecisGrubu, 0, 3);
            panel.Controls.Add(chkYasakliAracRapor, 1, 3);

            panel.Controls.Add(chkKullaniciTanimlama, 0, 4);
            panel.Controls.Add(chkMisafirAracRapor, 1, 4);

            panel.Controls.Add(chkBlokTanimlama, 0, 5);
            panel.Controls.Add(chkKameraTanimlama, 1, 5);

            panel.Controls.Add(chkAboneIcDisRapor, 0, 6);
            panel.Controls.Add(chkGenelSistemAyar, 1, 6);

            panel.Controls.Add(chkTanimsizAracRapor, 0, 7);
            panel.Controls.Add(chkDatabaseAyar, 1, 7);

            panel.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 8);
            panel.Controls.Add(chkSistemLogRapor, 1, 8);

            return panel;
        }

        private static CheckBox CreatePermCheckBox(string text)
        {
            return new CheckBox
            {
                Text = text,
                AutoSize = true,
                Dock = DockStyle.Fill
            };
        }

        private void LoadRoles()
        {
            var dt = _userRepository.GetRoles();
            cmbRole.DisplayMember = "RoleName";
            cmbRole.ValueMember = "Id";
            cmbRole.DataSource = dt;

            if (cmbRole.Items.Count > 0)
                cmbRole.SelectedIndex = 0;

            UpdatePermissionCheckboxes();
        }

        private void LoadDoorOptions()
        {
            // Kameraları Kapı Yetkisi listesine doldur
            try
            {
                var dt = _db.ExecuteQuery(
                    "SELECT ID as Id, Adi as CameraName FROM TabloKamera WHERE Aktif = 1 ORDER BY ID");

                cmbDoor.DisplayMember = "CameraName";
                cmbDoor.ValueMember = "Id";
                cmbDoor.DataSource = dt;
                cmbDoor.SelectedIndex = dt.Rows.Count > 0 ? 0 : -1;
            }
            catch
            {
                // Bağlantı hatası vb. durumda form açılmaya devam etsin
                cmbDoor.Items.Clear();
            }
        }

        private void LoadUsers()
        {
            var users = _userRepository.GetAll();
            gridUsers.DataSource = users;

            // Şifre sütununu sadece ***** gösterecek şekilde doldur
            foreach (DataGridViewRow row in gridUsers.Rows)
            {
                if (!row.IsNewRow)
                {
                    row.Cells["PasswordMasked"].Value = "*****";
                }
            }
        }

        private void ApplySearchFilter()
        {
            var term = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            var users = _userRepository.GetAll();

            if (!string.IsNullOrEmpty(term))
            {
                users = users
                    .Where(u =>
                        (!string.IsNullOrEmpty(u.Username) && u.Username.ToLowerInvariant().Contains(term)) ||
                        (!string.IsNullOrEmpty(u.FullName) && u.FullName.ToLowerInvariant().Contains(term)) ||
                        (!string.IsNullOrEmpty(u.Email) && u.Email.ToLowerInvariant().Contains(term)) ||
                        (!string.IsNullOrEmpty(u.RoleName) && u.RoleName.ToLowerInvariant().Contains(term)))
                    .ToList();
            }

            gridUsers.DataSource = users;
            foreach (DataGridViewRow row in gridUsers.Rows)
            {
                if (!row.IsNewRow)
                    row.Cells["PasswordMasked"].Value = "*****";
            }
        }

        private void GridUsers_SelectionChanged(object sender, EventArgs e)
        {
            if (gridUsers.CurrentRow == null || gridUsers.CurrentRow.DataBoundItem == null)
                return;

            var user = gridUsers.CurrentRow.DataBoundItem as User;
            if (user == null)
                return;

            _selectedUserId = user.Id;
            txtUsername.Text = user.Username;
            txtFullName.Text = user.FullName;
            txtEmail.Text = user.Email;
            txtPhone.Text = user.Phone;
            chkIsActive.Checked = user.IsActive;

            if (user.RoleId.HasValue)
                cmbRole.SelectedValue = user.RoleId.Value;

            UpdatePermissionCheckboxes();
        }

        private void BtnNew_Click(object sender, EventArgs e)
        {
            _selectedUserId = null;
            txtUsername.Text = string.Empty;
            txtPassword.Text = string.Empty;
            txtPasswordRepeat.Text = string.Empty;
            txtFullName.Text = string.Empty;
            txtEmail.Text = string.Empty;
            txtPhone.Text = string.Empty;
            chkIsActive.Checked = true;
            if (cmbRole.Items.Count > 0)
                cmbRole.SelectedIndex = 0;
            cmbDoor.SelectedIndex = -1;
            cmbLanguage.SelectedIndex = 0;
            foreach (var chk in GetAllPermissionCheckboxes())
                chk.Checked = false;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var username = (txtUsername.Text ?? string.Empty).Trim();
            var password = txtPassword.Text ?? string.Empty;
            var passwordRepeat = txtPasswordRepeat.Text ?? string.Empty;

            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("Kullanıcı adı boş olamaz.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_selectedUserId.HasValue || !string.IsNullOrEmpty(password) || !string.IsNullOrEmpty(passwordRepeat))
            {
                if (string.IsNullOrEmpty(password))
                {
                    MessageBox.Show("Şifre boş olamaz.", "Uyarı",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (password != passwordRepeat)
                {
                    MessageBox.Show("Şifre ve şifre tekrar aynı olmalıdır.", "Uyarı",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            if (cmbRole.SelectedValue == null)
            {
                MessageBox.Show("Lütfen bir yetki seçiniz.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_userRepository.UsernameExists(username, _selectedUserId))
            {
                MessageBox.Show("Bu kullanıcı adı zaten kayıtlı.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var user = new User
            {
                Id = _selectedUserId ?? 0,
                Username = username,
                FullName = (txtFullName.Text ?? string.Empty).Trim(),
                Email = (txtEmail.Text ?? string.Empty).Trim(),
                Phone = (txtPhone.Text ?? string.Empty).Trim(),
                IsActive = chkIsActive.Checked,
                RoleId = Convert.ToInt32(cmbRole.SelectedValue)
            };

            try
            {
                if (_selectedUserId.HasValue)
                {
                    _userRepository.Update(user, password, _currentUserId);
                }
                else
                {
                    var newId = _userRepository.Add(user, password, _currentUserId);
                    _selectedUserId = newId;
                    
                    // 📝 LOG: Kullanıcı oluşturuldu
                    _logHelper.LogUserCreated(
                        userId: _currentUserId,
                        username: _currentUsername,
                        newUserId: newId,
                        newUsername: user.Username
                    );
                }

                // Yetki kutularına göre RolePermissions güncelle
                var permissionKeys = BuildPermissionKeysFromCheckboxes();
                _userRepository.UpdateRolePermissions(user.RoleId.GetValueOrDefault(), permissionKeys);

                LoadUsers();
                MessageBox.Show("Kullanıcı kaydedildi.", "Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Veritabanı hatası: {sqlEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"İşlem hatası: {opEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException argEx)
            {
                MessageBox.Show($"Parametre hatası: {argEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (!_selectedUserId.HasValue)
            {
                MessageBox.Show("Lütfen silmek için bir kullanıcı seçiniz.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dialog = MessageBox.Show("Seçili kullanıcıyı pasif yapmak istediğinize emin misiniz?",
                "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (dialog != DialogResult.Yes)
                return;

            try
            {
                // Get user details before deletion for logging
                var userQuery = "SELECT Username FROM Users WHERE Id = @UserId";
                var userDt = _db.ExecuteQuery(userQuery, 
                    new System.Data.SqlClient.SqlParameter("@UserId", _selectedUserId.Value));
                var deletedUsername = userDt.Rows.Count > 0 ? userDt.Rows[0]["Username"].ToString() : "Unknown";
                
                _userRepository.Delete(_selectedUserId.Value, _currentUserId);
                
                // 📝 LOG: Kullanıcı silindi
                _logHelper.LogUserDeleted(
                    userId: _currentUserId,
                    username: _currentUsername,
                    targetUserId: _selectedUserId.Value,
                    targetUsername: deletedUsername
                );
                
                BtnNew_Click(sender, e);
                LoadUsers();
                MessageBox.Show("Kullanıcı pasif yapıldı.", "Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Veritabanı hatası: {sqlEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"İşlem hatası: {opEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CmbRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdatePermissionCheckboxes();
        }

        private void UpdatePermissionCheckboxes()
        {
            foreach (var chk in GetAllPermissionCheckboxes())
                chk.Checked = false;

            if (cmbRole.SelectedValue == null)
                return;

            int roleId;
            if (!int.TryParse(cmbRole.SelectedValue.ToString(), out roleId))
                return;

            var perms = _userRepository.GetRolePermissionKeys(roleId);

            // Aynı eşleştirme hem okuma hem yazma tarafında kullanılacak
            SetCheckedIfAny(perms, chkAboneTanimlama, "PLATE_VIEW", "PLATE_ADD", "PLATE_EDIT");
            SetCheckedIfAny(perms, chkAboneEkleSil, "PLATE_ADD", "PLATE_EDIT", "PLATE_DELETE");
            SetCheckedIfAny(perms, chkKaraListe, "SCENARIO_ASSIGN", "QUOTA_MANAGE");
            SetCheckedIfAny(perms, chkGecisGrubu, "BARRIER_MANAGE");
            SetCheckedIfAny(perms, chkKullaniciTanimlama, "USER_VIEW", "USER_ADD", "USER_EDIT", "USER_DELETE", "ROLE_ASSIGN");
            SetCheckedIfAny(perms, chkBlokTanimlama, "BARRIER_MANAGE");
            SetCheckedIfAny(perms, chkAboneIcDisRapor, "REPORT_VIEW");
            SetCheckedIfAny(perms, chkTanimsizAracRapor, "UNKNOWN_APPROVE", "REPORT_VIEW");
            SetCheckedIfAny(perms, chkYasakliAracRapor, "REPORT_VIEW");
            SetCheckedIfAny(perms, chkMisafirAracRapor, "REPORT_VIEW");
            SetCheckedIfAny(perms, chkKameraTanimlama, "CAMERA_VIEW", "CAMERA_MANAGE");
            SetCheckedIfAny(perms, chkGenelSistemAyar, "SYSTEM_SETTINGS");
            SetCheckedIfAny(perms, chkDatabaseAyar, "SYSTEM_BACKUP");
            SetCheckedIfAny(perms, chkSistemLogRapor, "LOG_VIEW", "LOG_EXPORT");
            SetCheckedIfAny(perms, chkAboneKayitRapor, "REPORT_VIEW");
        }

        private IEnumerable<CheckBox> GetAllPermissionCheckboxes()
        {
            return new[]
            {
                chkAboneTanimlama, chkAboneEkleSil, chkKaraListe, chkGecisGrubu,
                chkKullaniciTanimlama, chkBlokTanimlama, chkAboneIcDisRapor, chkTanimsizAracRapor,
                chkYasakliAracRapor, chkMisafirAracRapor, chkKameraTanimlama, chkGenelSistemAyar,
                chkDatabaseAyar, chkSistemLogRapor, chkAboneKayitRapor
            };
        }

        private static void SetCheckedIfAny(HashSet<string> permissionKeys, CheckBox checkBox, params string[] keys)
        {
            if (checkBox == null || permissionKeys == null || keys == null)
                return;

            foreach (var key in keys)
            {
                if (!string.IsNullOrEmpty(key) && permissionKeys.Contains(key))
                {
                    checkBox.Checked = true;
                    return;
                }
            }
        }

        private IEnumerable<string> BuildPermissionKeysFromCheckboxes()
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (chkAboneTanimlama.Checked)
            {
                keys.Add("PLATE_VIEW");
                keys.Add("PLATE_ADD");
                keys.Add("PLATE_EDIT");
            }

            if (chkAboneEkleSil.Checked)
            {
                keys.Add("PLATE_ADD");
                keys.Add("PLATE_EDIT");
                keys.Add("PLATE_DELETE");
            }

            if (chkKaraListe.Checked)
            {
                keys.Add("SCENARIO_ASSIGN");
                keys.Add("QUOTA_MANAGE");
            }

            if (chkGecisGrubu.Checked)
            {
                keys.Add("BARRIER_MANAGE");
            }

            if (chkKullaniciTanimlama.Checked)
            {
                keys.Add("USER_VIEW");
                keys.Add("USER_ADD");
                keys.Add("USER_EDIT");
                keys.Add("USER_DELETE");
                keys.Add("ROLE_ASSIGN");
            }

            if (chkBlokTanimlama.Checked)
            {
                keys.Add("BARRIER_MANAGE");
            }

            if (chkAboneIcDisRapor.Checked)
            {
                keys.Add("REPORT_VIEW");
            }

            if (chkTanimsizAracRapor.Checked)
            {
                keys.Add("UNKNOWN_APPROVE");
                keys.Add("REPORT_VIEW");
            }

            if (chkYasakliAracRapor.Checked)
            {
                keys.Add("REPORT_VIEW");
            }

            if (chkMisafirAracRapor.Checked)
            {
                keys.Add("REPORT_VIEW");
            }

            if (chkKameraTanimlama.Checked)
            {
                keys.Add("CAMERA_VIEW");
                keys.Add("CAMERA_MANAGE");
            }

            if (chkGenelSistemAyar.Checked)
            {
                keys.Add("SYSTEM_SETTINGS");
            }

            if (chkDatabaseAyar.Checked)
            {
                keys.Add("SYSTEM_BACKUP");
            }

            if (chkSistemLogRapor.Checked)
            {
                keys.Add("LOG_VIEW");
                keys.Add("LOG_EXPORT");
            }

            if (chkAboneKayitRapor.Checked)
            {
                keys.Add("REPORT_VIEW");
            }

            return keys;
        }
    }
}
