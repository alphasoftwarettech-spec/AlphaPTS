using System;
using System.Drawing;
using System.Windows.Forms;
using AlphaPTS.Services;
using AlphaPTS.Data;
using AlphaPTS.Models;
using AlphaPTS.UI.Services;
using static AlphaPTS.Services.PermissionKeys;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        private void BtnCameraSettings_Click(object sender, EventArgs e)
        {
            // ✅ Yetki kontrolü
            if (!_authService.HasPermission(_currentUser, PermissionKeys.CAMERA_MANAGE))
            {
                ShowAccessDeniedDialog("Kamera Tanımlama", PermissionKeys.CAMERA_MANAGE);
                return;
            }

            try
             {
                 var form = new CameraSettingsForm(_cameraRepository);
                 if (form.ShowDialog() == DialogResult.OK)
                 {
                     // ✅ Sadece kamera adlarını güncelle (tüm sistemi yenileme)
                     _logger?.Info("[CAMERA_SETTINGS] Camera names updated...");
                     UpdateCameraNames();
                 }
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[CAMERA_SETTINGS_ERROR] InvalidOperation: {ex.Message}");
                MessageBox.Show($"Kamera ayarları açılırken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.IO.FileNotFoundException ex)
            {
                _logger?.Error($"[CAMERA_SETTINGS_ERROR] FileNotFound: {ex.Message}");
                MessageBox.Show($"Kamera ayarları dosyası bulunamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.UnauthorizedAccessException ex)
            {
                _logger?.Error($"[CAMERA_SETTINGS_ERROR] UnauthorizedAccess: {ex.Message}");
                MessageBox.Show($"Kamera ayarlarına erişim reddedildi: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnManagePlates_Click(object sender, EventArgs e)
        {
            // ✅ Yetki kontrolü
            if (!_authService.HasPermission(_currentUser, PermissionKeys.PLATE_VIEW))
            {
                ShowAccessDeniedDialog("Abone Tanımlama", PermissionKeys.PLATE_VIEW);
                return;
            }

            try
            {
                var form = new PlateManagementForm(_plateRepository, _quotaRepository, _db.ConnectionString);
                form.ShowDialog();
            }
            catch (ArgumentNullException)
            {
                UpdateStatus($"Abone İşlemleri hatası: null argument");
                MessageBox.Show($"Abone formu açılırken hata: Null parametre", "Abone İşlemleri", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.IO.FileNotFoundException ex)
            {
                UpdateStatus($"Abone İşlemleri hatası: Dosya bulunamadı");
                MessageBox.Show($"Abone formu açılırken hata: {ex.Message}", "Abone İşlemleri", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatus($"Abone İşlemleri hatası: Invalid operation");
                MessageBox.Show($"Abone formu açılırken hata: {ex.Message}", "Abone İşlemleri", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnGuests_Click(object sender, EventArgs e)
        {
            // ✅ Yetki kontrolü
            if (!_authService.HasPermission(_currentUser, PermissionKeys.PLATE_VIEW))
            {
                ShowAccessDeniedDialog("Misafir Araç", PermissionKeys.PLATE_VIEW);
                return;
            }

            try
            {
                var form = new GuestVehicleForm();
                form.ShowDialog();
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatus($"Misafir Araç hatası: Invalid operation");
                MessageBox.Show($"Misafir araç formu açılırken hata: {ex.Message}", "Misafir Araç İşlemleri", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.IO.FileNotFoundException ex)
            {
                UpdateStatus($"Misafir Araç hatası: Dosya bulunamadı");
                MessageBox.Show($"Misafir araç formu dosyası bulunamadı: {ex.Message}", "Misafir Araç İşlemleri", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnViewLogs_Click(object sender, EventArgs e)
        {
            // ✅ Yetki kontrolü
            if (!_authService.HasPermission(_currentUser, PermissionKeys.LOG_VIEW))
            {
                ShowAccessDeniedDialog("Sistem Logları", PermissionKeys.LOG_VIEW);
                return;
            }

            var form = new SystemLogForm(_db);
            form.ShowDialog();
        }

        private void BtnUnknownVehicles_Click(object sender, EventArgs e)
        {
            // ✅ Yetki kontrolü
            if (!_authService.HasPermission(_currentUser, PermissionKeys.UNKNOWN_APPROVE))
            {
                ShowAccessDeniedDialog("Tanımsız Araçlar", PermissionKeys.UNKNOWN_APPROVE);
                return;
            }

            var form = new UnknownVehiclesForm(_unknownVehicleRepository);
            form.ShowDialog();
        }

        private void BtnSettings_Click(object sender, EventArgs e)
        {
            // ✅ Yetki kontrolü
            if (!_authService.HasPermission(_currentUser, PermissionKeys.SYSTEM_SETTINGS))
            {
                ShowAccessDeniedDialog("Sistem Ayarları", PermissionKeys.SYSTEM_SETTINGS);
                return;
            }

            var menu = new ContextMenuStrip();

            // Sistem Ayarları
            var itemSistemAyarlari = new ToolStripMenuItem("⚙️ Sistem Ayarları");
            itemSistemAyarlari.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            itemSistemAyarlari.Click += (s, ev) =>
            {
                var form = new SettingsForm();
                if (form.ShowDialog() == DialogResult.OK)
                {
                    if (_hotkeyManager != null)
                    {
                        _hotkeyManager.SetEnabled(AppSettings.Instance.KeyboardShortcutsEnabled);
                    }
                    else if (AppSettings.Instance.KeyboardShortcutsEnabled)
                    {
                        _hotkeyManager = new CameraHotkeyManager();
                        _hotkeyManager.OnCameraTrigger += HotkeyManager_OnCameraTrigger;
                    }
                }
            };
            menu.Items.Add(itemSistemAyarlari);

            // Veritabanı Ayarları
            var itemVeritabaniAyarlari = new ToolStripMenuItem("🗄️ Veritabanı Ayarları");
            itemVeritabaniAyarlari.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            itemVeritabaniAyarlari.Click += (s, ev) =>
            {
                var form = new DatabaseSettingsForm();
                form.ShowDialog();
            };
            menu.Items.Add(itemVeritabaniAyarlari);

            menu.Items.Add(new ToolStripSeparator());

            var itemAbout = new ToolStripMenuItem("ℹ️ Sistem Hakkında");
            itemAbout.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            itemAbout.Click += (s, ev) =>
            {
                try
                {
                    using (var aboutForm = new SystemAboutForm())
                    {
                        aboutForm.ShowDialog(this);
                    }
                }
                catch (ObjectDisposedException)
                {
                    MessageBox.Show($"Sistem Hakkında penceresi açılırken hata oluştu: ObjectDisposed", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Sistem Hakkında penceresi açılırken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (System.IO.FileNotFoundException ex)
                {
                    MessageBox.Show($"Sistem Hakkında dosyası bulunamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemAbout);

            menu.Show(btnSettings, new Point(0, btnSettings.Height));
        }

        private void BtnDefinitions_Click(object sender, EventArgs e)
        {
            var menu = new ContextMenuStrip();
            menu.Opening += DefinitionsMenu_Opening;

            var itemBlock = new ToolStripMenuItem("📋 Blok Tanımlama");
            itemBlock.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemBlock.Click += (s, ev) =>
            {
                // ✅ Yetki kontrolü
                if (!_authService.HasPermission(_currentUser, PermissionKeys.BARRIER_MANAGE))
                {
                    ShowAccessDeniedDialog("Blok Tanımlama", PermissionKeys.BARRIER_MANAGE);
                    return;
                }
                var form = new BlockDefinitionForm(_db.ConnectionString);
                form.ShowDialog();
            };
            menu.Items.Add(itemBlock);

            var itemGroup = new ToolStripMenuItem("🚪 Geçiş Grubu Yönetimi");
            itemGroup.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemGroup.Click += (s, ev) =>
            {
                // ✅ Yetki kontrolü
                if (!_authService.HasPermission(_currentUser, PermissionKeys.BARRIER_MANAGE))
                {
                    ShowAccessDeniedDialog("Geçiş Grubu Yönetimi", PermissionKeys.BARRIER_MANAGE);
                    return;
                }
                var db = new DatabaseHelper();
                var form = new GecisGrubuForm(db.ConnectionString);
                form.ShowDialog();
            };
            menu.Items.Add(itemGroup);

            var itemBlacklist = new ToolStripMenuItem("🚫 Kara Liste Yönetimi");
            itemBlacklist.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemBlacklist.Click += (s, ev) =>
            {
                // ✅ Yetki kontrolü
                if (!_authService.HasPermission(_currentUser, PermissionKeys.QUOTA_MANAGE))
                {
                    ShowAccessDeniedDialog("Kara Liste Yönetimi", PermissionKeys.QUOTA_MANAGE);
                    return;
                }
                var form = new BlacklistManagementForm(_db, _plateRepository, _currentUser);
                form.ShowDialog();
            };
            menu.Items.Add(itemBlacklist);

            var itemCapacity = new ToolStripMenuItem("🅿️ Kapasite Düzeltme");
            itemCapacity.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemCapacity.Click += (s, ev) =>
            {
                // ✅ Yetki kontrolü
                if (!_authService.HasPermission(_currentUser, PermissionKeys.SYSTEM_SETTINGS))
                {
                    ShowAccessDeniedDialog("Kapasite Düzeltme", PermissionKeys.SYSTEM_SETTINGS);
                    return;
                }
                var form = new CapacitySettingsForm();
                form.ShowDialog();
                RefreshCapacity(); // Ana ekrandaki kapasite panelini güncelle
            };
            menu.Items.Add(itemCapacity);

            var btn = sender as Button;
            if (btn != null)
            {
                menu.Show(btn, new Point(0, btn.Height));
            }
        }

        private void BtnReports_Click(object sender, EventArgs e)
        {
            // ✅ Yetki kontrolü
            if (!_authService.HasPermission(_currentUser, PermissionKeys.REPORT_VIEW))
            {
                ShowAccessDeniedDialog("Raporlar", PermissionKeys.REPORT_VIEW);
                return;
            }

            var menu = new ContextMenuStrip();

            var itemTransitReport = new ToolStripMenuItem("📊 Abone Geçiş Raporu");
            itemTransitReport.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemTransitReport.Click += (s, ev) =>
            {
                try
                {
                    var form = new SubscriptionTransitReportForm(_db);
                    form.ShowDialog();
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Abonelik Geçiş Raporu açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    MessageBox.Show($"Abonelik Geçiş Raporu veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemTransitReport);

            var itemUnknownVehicleReport = new ToolStripMenuItem("🚨 Tanımsız Araç Raporlaması");
            itemUnknownVehicleReport.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemUnknownVehicleReport.Click += (s, ev) =>
            {
                try
                {
                    var form = new UnknownVehicleReportForm(_db);
                    form.ShowDialog();
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Tanımsız Araç Raporu açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    MessageBox.Show($"Tanımsız Araç Raporu veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemUnknownVehicleReport);

            var itemInsideOutsideVehicleReport = new ToolStripMenuItem("🚗 İçerideki-Dışarıdaki Araç Raporu");
            itemInsideOutsideVehicleReport.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemInsideOutsideVehicleReport.Click += (s, ev) =>
            {
                try
                {
                    var form = new InsideOutsideVehicleReportForm(_db);
                    form.ShowDialog();
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"İçerideki-Dışarıdaki Araç Raporu açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    MessageBox.Show($"İçerideki-Dışarıdaki Araç Raporu veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemInsideOutsideVehicleReport);

            var itemSubscriberRegistrationReport = new ToolStripMenuItem("📋 Abone Kayıt Raporu");
            itemSubscriberRegistrationReport.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemSubscriberRegistrationReport.Click += (s, ev) =>
            {
                try
                {
                    var form = new SubscriberRegistrationReportForm(_db);
                    form.ShowDialog();
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Abone Kayıt Raporu açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    MessageBox.Show($"Abone Kayıt Raporu veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemSubscriberRegistrationReport);

            var itemGuestVehicleReport = new ToolStripMenuItem("🚗 Misafir Araç Geçiş Raporu");
            itemGuestVehicleReport.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemGuestVehicleReport.Click += (s, ev) =>
            {
                try
                {
                    var form = new GuestVehicleReportForm(_db);
                    form.ShowDialog();
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Misafir Araç Geçiş Raporu açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    MessageBox.Show($"Misafir Araç Geçiş Raporu veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemGuestVehicleReport);

            var itemBlacklistVehicleReport = new ToolStripMenuItem("🚫 Kara Liste Araç Hareket Raporu");
            itemBlacklistVehicleReport.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            itemBlacklistVehicleReport.Click += (s, ev) =>
            {
                try
                {
                    var form = new BlacklistVehicleReportForm(_db);
                    form.ShowDialog();
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Kara Liste Araç Raporu açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    MessageBox.Show($"Kara Liste Araç Raporu veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemBlacklistVehicleReport);

            var btn = sender as Button;
            if (btn != null)
            {
                menu.Show(btn, new Point(0, btn.Height));
            }
        }

        private void BtnUsers_Click(object sender, EventArgs e)
        {
            var menu = new ContextMenuStrip
            {
                ImageScalingSize = new Size(32, 32),
                ShowImageMargin = true
            };

            var userDefItem = new ToolStripMenuItem("Kullanıcı Tanımlama");
            var userIcon = LoadIcon("K.tannmla.png");
            if (userIcon != null)
                userDefItem.Image = new Bitmap(userIcon, new Size(32, 32));
            userDefItem.Font = new Font(userDefItem.Font ?? this.Font, FontStyle.Bold);
            userDefItem.Click += (s, args) =>
            {
                MessageBox.Show("Kullanıcı Tanımlama ekranı henüz uygulanmadı.", "Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            menu.Items.Add(userDefItem);

            var operatorLoginItem = new ToolStripMenuItem("Operatör Oturum Aç");
            var loginIcon = LoadIcon("oturumac.png");
            if (loginIcon != null)
                operatorLoginItem.Image = new Bitmap(loginIcon, new Size(32, 32));
            operatorLoginItem.Font = new Font(operatorLoginItem.Font ?? this.Font, FontStyle.Bold);
            operatorLoginItem.Click += (s, args) =>
            {
                var form = new OperatorLoginForm(_db, _currentUser);
                var result = form.ShowDialog(this);
                if (result == DialogResult.OK)
                {
                    if (form.LoggedInUser != null)
                    {
                        _currentUser = form.LoggedInUser;
                    }
                    else if (form.LogoutRequested)
                    {
                        _currentUser = null;
                    }

                    UpdateUserInfoLabel();
                }
            };

            menu.Items.Add(operatorLoginItem);

            var button = sender as Control;
            if (button != null)
            {
                var location = button.PointToScreen(new Point(0, button.Height));
                menu.Show(location);
            }
            else
            {
                menu.Show(Cursor.Position);
            }
        }

        private void BtnUsersMenu_Click(object sender, EventArgs e)
        {
            var menu = new ContextMenuStrip
            {
                ImageScalingSize = new Size(32, 32),
                ShowImageMargin = true
            };

            var userDefItem = new ToolStripMenuItem("Kullanıcı Tanımlama");
            var userIcon = LoadIcon("K.tannmla.png");
            if (userIcon != null)
                userDefItem.Image = new Bitmap(userIcon, new Size(32, 32));
            userDefItem.Font = new Font(userDefItem.Font ?? this.Font, FontStyle.Bold);
            userDefItem.Click += (s, args) =>
            {
                var form = new UserManagementForm(_db);
                form.ShowDialog(this);
            };
            menu.Items.Add(userDefItem);

            var operatorLoginItem = new ToolStripMenuItem("Operatör Oturum Aç");
            var loginIcon = LoadIcon("oturumac.png");
            if (loginIcon != null)
                operatorLoginItem.Image = new Bitmap(loginIcon, new Size(32, 32));
            operatorLoginItem.Font = new Font(operatorLoginItem.Font ?? this.Font, FontStyle.Bold);
            operatorLoginItem.Click += (s, args) =>
            {
                var form = new OperatorLoginForm(_db, _currentUser);
                var result = form.ShowDialog(this);
                if (result == DialogResult.OK)
                {
                    if (form.LoggedInUser != null)
                    {
                        _currentUser = form.LoggedInUser;
                    }
                    else if (form.LogoutRequested)
                    {
                        _currentUser = null;
                    }

                    UpdateUserInfoLabel();
                }
            };

            menu.Items.Add(operatorLoginItem);

            var button = sender as Control;
            if (button != null)
            {
                var location = button.PointToScreen(new Point(0, button.Height));
                menu.Show(location);
            }
            else
            {
                menu.Show(Cursor.Position);
            }
        }

        private void ShowAccessDeniedDialog(string formName, string permissionKey)
        {
            var result = MessageBox.Show(
                "Yetki Yetersiz! Erişim izni bulunmamaktadır.\n\nFarklı bir hesapla oturum açmak ister misiniz?",
                "Uyarı!",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2
            );

            if (result == DialogResult.Yes)
            {
                // Başka bir oturum aç
                var loginForm = new OperatorLoginForm(_db, _currentUser);
                if (loginForm.ShowDialog(this) == DialogResult.OK)
                {
                    if (loginForm.LoggedInUser != null)
                    {
                        _currentUser = loginForm.LoggedInUser;
                        UpdateUserInfoLabel();
                    }
                    else if (loginForm.LogoutRequested)
                    {
                        _currentUser = null;
                        UpdateUserInfoLabel();
                    }
                }
            }
        }
    }
}

