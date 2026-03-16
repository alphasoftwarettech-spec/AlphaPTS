using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Models;

namespace AlphaPTS.UI.Forms
{
    public class OperatorLoginForm : Form
    {
        private readonly UserRepository _userRepository;
        private readonly User _currentUser;

        private ComboBox cmbUsers;
        private TextBox txtPassword;

        public User LoggedInUser { get; private set; }
        public bool LogoutRequested { get; private set; }

        public OperatorLoginForm(DatabaseHelper db, User currentUser)
        {
            _userRepository = new UserRepository(db);
            _currentUser = currentUser;

            InitializeComponent();
            LoadUsers();
        }

        private void InitializeComponent()
        {
            Text = "Kullanıcı Giriş Formu";
            Size = new Size(460, 260);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            var grpLogin = new GroupBox
            {
                Text = "Kullanıcı Giriş İşlemleri",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 3,
                Padding = new Padding(5)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140)); // kilit resmi
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));  // etiketler
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));  // alanlar
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // kullanıcı
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // şifre
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55)); // butonlar

            var iconImage = LoadIcon("kll.png");
            if (iconImage != null)
            {
                var picLock = new PictureBox
                {
                    Image = iconImage,
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Margin = new Padding(8)
                };
                layout.SetRowSpan(picLock, 3);
                layout.Controls.Add(picLock, 0, 0);
            }

            layout.Controls.Add(new Label
            {
                Text = "Kullanıcı :",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            }, 1, 0);

            cmbUsers = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            layout.Controls.Add(cmbUsers, 2, 0);

            layout.Controls.Add(new Label
            {
                Text = "Şifre :",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            }, 1, 1);

            txtPassword = new TextBox
            {
                Dock = DockStyle.Fill,
                UseSystemPasswordChar = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Regular)
            };
            layout.Controls.Add(txtPassword, 2, 1);

            var buttonsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Margin = new Padding(0, 5, 0, 0)
            };

            var btnLogin = new Button
            {
                Text = "Tamam",
                Width = 95,
                Height = 38,
                BackColor = Color.FromArgb(76, 175, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += BtnLogin_Click;

            var btnClose = new Button
            {
                Text = "Kapat",
                Width = 95,
                Height = 38,
                BackColor = Color.FromArgb(244, 67, 54),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            buttonsPanel.Controls.Add(btnLogin);
            buttonsPanel.Controls.Add(btnClose);

            layout.Controls.Add(buttonsPanel, 1, 2);
            layout.SetColumnSpan(buttonsPanel, 2);

            grpLogin.Controls.Add(layout);

            var linksPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                ColumnCount = 2,
                Height = 30
            };
            linksPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            linksPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            var lnkChangePassword = new LinkLabel
            {
                Text = "Şifre Değiştirme",
                AutoSize = true,
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            lnkChangePassword.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkChangePassword.LinkClicked += (s, e) => BtnChangePassword_Click(s, EventArgs.Empty);

            var lnkLogout = new LinkLabel
            {
                Text = "Oturumu Kapat",
                AutoSize = true,
                Dock = DockStyle.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Enabled = _currentUser != null,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            lnkLogout.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkLogout.LinkClicked += (s, e) => BtnLogout_Click(s, EventArgs.Empty);

            linksPanel.Controls.Add(lnkChangePassword, 0, 0);
            linksPanel.Controls.Add(lnkLogout, 1, 0);

            mainPanel.Controls.Add(grpLogin);
            mainPanel.Controls.Add(linksPanel);

            Controls.Add(mainPanel);

            AcceptButton = btnLogin;
            CancelButton = btnClose;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            var username = cmbUsers.SelectedItem != null
                ? ((User)cmbUsers.SelectedItem).Username
                : string.Empty;
            var password = txtPassword.Text ?? string.Empty;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Kullanıcı adı ve şifre boş olamaz.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var user = _userRepository.ValidateLogin(username, password);
            if (user == null)
            {
                MessageBox.Show("Kullanıcı adı veya şifre hatalı.", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            LoggedInUser = user;
            LogoutRequested = false;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            LoggedInUser = null;
            LogoutRequested = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void BtnChangePassword_Click(object sender, EventArgs e)
        {
            using (var dlg = new PasswordChangeForm(_userRepository))
            {
                dlg.ShowDialog(this);
            }
        }

        private void LoadUsers()
        {
            var users = _userRepository
                .GetAll()
                .Where(u => u.IsActive)
                .ToList();

            cmbUsers.DisplayMember = "Username";
            cmbUsers.ValueMember = "Id";
            cmbUsers.DataSource = users;

            if (_currentUser != null)
            {
                var index = users.FindIndex(u => u.Id == _currentUser.Id);
                if (index >= 0)
                    cmbUsers.SelectedIndex = index;
                else if (users.Count > 0)
                    cmbUsers.SelectedIndex = 0;
            }
            else if (users.Count > 0)
            {
                cmbUsers.SelectedIndex = 0;
            }
        }

        private Image LoadIcon(string fileName)
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var path = Path.Combine(baseDir, "Resources", "Icons", fileName);
                if (File.Exists(path))
                {
                    using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        return Image.FromStream(stream);
                    }
                }
            }
            catch (System.IO.FileNotFoundException fileEx)
            {
                System.Diagnostics.Debug.WriteLine($"[OperatorLoginForm.LoadIcon] Icon not found: {fileEx.Message}");
            }
            catch (System.IO.IOException ioEx)
            {
                System.Diagnostics.Debug.WriteLine($"[OperatorLoginForm.LoadIcon] IO Error: {ioEx.Message}");
            }
            catch (ArgumentException argEx)
            {
                System.Diagnostics.Debug.WriteLine($"[OperatorLoginForm.LoadIcon] Invalid image: {argEx.Message}");
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[OperatorLoginForm.LoadIcon] Operation error: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[OperatorLoginForm.LoadIcon] Unexpected: {ex.Message}");
            }
            return null;
        }
    }
}
