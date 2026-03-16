using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Models;

namespace AlphaPTS.UI.Forms
{
    public class PasswordChangeForm : Form
    {
        private readonly UserRepository _userRepository;
        private List<User> _users;

        private ComboBox cmbUsers;
        private TextBox txtCurrentPassword;
        private TextBox txtNewPassword;
        private TextBox txtRepeatPassword;

        public PasswordChangeForm(UserRepository userRepository)
        {
            _userRepository = userRepository;
            InitializeComponent();
            LoadUsers();
        }

        private void InitializeComponent()
        {
            Text = "Şifre Değiştirme";
            Size = new Size(420, 260);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(10)
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Kullanıcı listesi
            layout.Controls.Add(CreateLabel("Kullanıcı :"), 0, 0);
            cmbUsers = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            layout.Controls.Add(cmbUsers, 1, 0);

            // Mevcut şifre
            layout.Controls.Add(CreateLabel("Mevcut Şifre :"), 0, 1);
            txtCurrentPassword = CreatePasswordBox();
            layout.Controls.Add(txtCurrentPassword, 1, 1);

            // Yeni şifre
            layout.Controls.Add(CreateLabel("Yeni Şifre :"), 0, 2);
            txtNewPassword = CreatePasswordBox();
            layout.Controls.Add(txtNewPassword, 1, 2);

            // Şifre tekrar
            layout.Controls.Add(CreateLabel("Şifre Tekrar :"), 0, 3);
            txtRepeatPassword = CreatePasswordBox();
            layout.Controls.Add(txtRepeatPassword, 1, 3);

            var buttonsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft
            };

            var btnSave = new Button
            {
                Text = "Kaydet",
                Width = 90,
                Height = 30,
                BackColor = Color.FromArgb(76, 175, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnSave.Click += BtnSave_Click;

            var btnCancel = new Button
            {
                Text = "İptal",
                Width = 90,
                Height = 30,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnCancel.Click += (s, e) => Close();

            buttonsPanel.Controls.Add(btnSave);
            buttonsPanel.Controls.Add(btnCancel);

            layout.SetColumnSpan(buttonsPanel, 2);
            layout.Controls.Add(buttonsPanel, 0, 4);

            Controls.Add(layout);
        }

        private static Label CreateLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
        }

        private static TextBox CreatePasswordBox()
        {
            return new TextBox
            {
                Dock = DockStyle.Fill,
                UseSystemPasswordChar = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
        }

        private void LoadUsers()
        {
            _users = _userRepository.GetAll();
            cmbUsers.DisplayMember = "Username";
            cmbUsers.ValueMember = "Id";
            cmbUsers.DataSource = _users;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (cmbUsers.SelectedItem == null)
            {
                MessageBox.Show("Lütfen bir kullanıcı seçiniz.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var user = (User)cmbUsers.SelectedItem;
            var currentPassword = txtCurrentPassword.Text ?? string.Empty;
            var newPassword = txtNewPassword.Text ?? string.Empty;
            var repeatPassword = txtRepeatPassword.Text ?? string.Empty;

            if (string.IsNullOrEmpty(currentPassword) ||
                string.IsNullOrEmpty(newPassword) ||
                string.IsNullOrEmpty(repeatPassword))
            {
                MessageBox.Show("Lütfen tüm şifre alanlarını doldurun.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (newPassword != repeatPassword)
            {
                MessageBox.Show("Yeni şifre ve şifre tekrar aynı olmalıdır.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Mevcut şifreyi kontrol et
            var verifiedUser = _userRepository.ValidateLogin(user.Username, currentPassword);
            if (verifiedUser == null)
            {
                MessageBox.Show("Mevcut şifre hatalı.", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                _userRepository.ChangePassword(user.Id, newPassword);
                MessageBox.Show("Şifre başarıyla değiştirildi.", "Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Veritabanı hatası: {sqlEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PasswordChangeForm.BtnOK_Click] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"İşlem hatası: {opEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PasswordChangeForm.BtnOK_Click] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Şifre değiştirilirken hata: {ex.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PasswordChangeForm.BtnOK_Click] Exception: {ex}");
            }
        }
    }
}
