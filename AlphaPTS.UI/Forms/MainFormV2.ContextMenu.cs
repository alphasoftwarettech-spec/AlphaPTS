using System;
using System.Collections.Generic;
using System.Drawing;
using System.Data.SqlClient;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Models;
using AlphaPTS.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        #region PlatesList Context Menu

        private void PlatesList_MouseClick(object sender, MouseEventArgs e)
        {
            // Sadece sol tıkta plaka bilgisi aç, sağ tıkta menü açılacak
            if (e.Button != MouseButtons.Left)
                return;

            // ✅ Tıklanan item'ı bul
            ListViewItem item = plateEventList.GetItemAt(e.X, e.Y);
            if (item == null)
                return;

            var plateEvent = item.Tag as PlateRecognitionEvent;

            if (plateEvent == null)
                return;

            var plate = _plateRepository.GetByPlateNumber(plateEvent.PlateNumber);
            var transitionGroup = plate != null ? GetTransitionGroupForPlate(plate.Id) : "Yok";

            var imageForm = new Form
             {
                  Text = $"Araç Fotoğrafı | {plateEvent.PlateNumber}",
                  StartPosition = FormStartPosition.CenterScreen,
                  BackColor = Color.White,  // ✅ Beyaz arka plan
                  WindowState = FormWindowState.Maximized,
                  FormBorderStyle = FormBorderStyle.Sizable,
                  TopMost = false,
                  Font = new Font("Segoe UI", 10, FontStyle.Bold),
                  AutoScaleMode = AutoScaleMode.Font,
                  Padding = Padding.Empty,
                  Margin = Padding.Empty
             };

            // ANA LAYOUT: Dikey (Resim üst, Bilgiler alt)
              var mainLayout = new TableLayoutPanel
              {
                  Dock = DockStyle.Fill,
                  ColumnCount = 1,
                  RowCount = 3,
                  Padding = Padding.Empty,
                  Margin = Padding.Empty,
                  AutoSize = false,
                  BorderStyle = BorderStyle.None
              };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));   // Header
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));   // Resim
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150F));  // Bilgiler

            // Header: Başlık + Kapı Aç Butonu
            var headerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,  // ✅ Beyaz
                Padding = new Padding(15, 5, 15, 5),
                BorderStyle = BorderStyle.FixedSingle
            };
            
            var headerLabel = new Label
            {
                Text = $"🚗 {plateEvent.PlateNumber}  |  👤 {(plate?.OwnerName ?? "Tanımsız")}",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.Black,  // ✅ Siyah yazı
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false
            };
            headerPanel.Controls.Add(headerLabel);
            mainLayout.Controls.Add(headerPanel, 0, 0);

            // ÜST ORTASI: Resim (Tam Gözüksün)
            Bitmap plateImageBitmap = null;
            var pictureBox = new PictureBox
             {
                 Dock = DockStyle.Fill,
                 SizeMode = PictureBoxSizeMode.Zoom,
                 BackColor = Color.White,
                 BorderStyle = BorderStyle.None,
                 Cursor = Cursors.Default,
                 Padding = Padding.Empty,
                 Margin = Padding.Empty
             };

            if (plateEvent.PlateImage != null && plateEvent.PlateImage.Length > 0)
            {
                try
                {
                    using (var ms = new System.IO.MemoryStream(plateEvent.PlateImage))
                    {
                        var tempImage = Image.FromStream(ms);
                        plateImageBitmap = new Bitmap(tempImage);
                        pictureBox.Image = plateImageBitmap;
                    }
                    
                    // Zoom özelliği kaldırıldı - resim ekran ebatında gösterilir
                }
                catch
                {
                    pictureBox.Image = null;
                    var noImageLabel = new Label
                    {
                        Text = "? Resim yüklenemedi",
                        Dock = DockStyle.Fill,
                        TextAlign = ContentAlignment.MiddleCenter,
                        Font = new Font("Segoe UI", 14),
                        ForeColor = Color.Gray
                    };
                    pictureBox.Controls.Add(noImageLabel);
                }
            }
            else
            {
                var noImageLabel = new Label
                {
                    Text = "📷 Plaka resmi mevcut değil",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 14),
                    ForeColor = Color.Gray
                };
                pictureBox.Controls.Add(noImageLabel);
            }

            mainLayout.Controls.Add(pictureBox, 0, 1);

            // ALT: Bilgiler
            var infoPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                AutoScroll = true,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                BorderStyle = BorderStyle.FixedSingle
            };

            var flowPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(15),
                BackColor = Color.White,
                AutoScroll = true
            };

            // Zaman
            var timeLabel = new Label
            {
                Text = $"⏰ Zaman: {plateEvent.EventTime:yyyy-MM-dd HH:mm:ss}",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.Black,
                AutoSize = true,
                Margin = new Padding(0, 3, 0, 3)
            };
            flowPanel.Controls.Add(timeLabel);

            // Araç Rengi
            var colorLabel = new Label
            {
                Text = $"🎨 Araç Rengi: {plateEvent.VehicleColor ?? "Bilinmiyor"}",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.Black,
                AutoSize = true,
                Margin = new Padding(0, 3, 0, 3)
            };
            flowPanel.Controls.Add(colorLabel);

            // Araç Tipi
            var typeLabel = new Label
            {
                Text = $"🚙 Araç Tipi: {plateEvent.VehicleType ?? "Bilinmiyor"}",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.Black,
                AutoSize = true,
                Margin = new Padding(0, 3, 0, 3)
            };
            flowPanel.Controls.Add(typeLabel);

            // Geçiş Grubu - Araç Tipi'nin hemen altında, kalın, büyük yazı
            var groupLabel = new Label
            {
                Text = $"👥 Geçiş Grubu: {transitionGroup}",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.Black,  // ✅ Siyah
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 10)
            };
            flowPanel.Controls.Add(groupLabel);

            infoPanel.Controls.Add(flowPanel);
            mainLayout.Controls.Add(infoPanel, 0, 2);
            imageForm.Controls.Add(mainLayout);
            imageForm.ShowDialog();
            
            // Bitmap temizle
            plateImageBitmap?.Dispose();
        }

        private string GetTransitionGroupForPlate(int plateId)
        {
            try
            {
                var query = @"
                    SELECT TOP 1 tg.Name
                    FROM PlateTransitionGroups ptg
                    INNER JOIN TransitionGroups tg ON ptg.GroupId = tg.Id
                    WHERE ptg.PlateId = @PlateId AND tg.IsActive = 1";

                var parameters = new[] { new SqlParameter("@PlateId", plateId) };
                var result = _db.ExecuteReader(query, reader => reader.GetString(0), parameters);
                
                return result ?? "Yok";
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                UpdateStatus($"Geçiş Grubu SQL hatası: {ex.Message}");
                return "Yok";
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatus($"Geçiş Grubu InvalidOperation: {ex.Message}");
                return "Yok";
            }
            catch (Exception ex)
            {
                UpdateStatus($"Geçiş Grubu sorgusu hatası: {ex.Message}");
                return "Yok";
            }
        }

        #endregion

        #region Okunan Plakalar Sağ Tık Menüsü

        private void MnuEditPlate_Click(object sender, EventArgs e)
        {
            if (plateEventList.SelectedItems.Count == 0)
            {
                MessageBox.Show("Lütfen önce bir plaka seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedItem = plateEventList.SelectedItems[0];
            string currentPlate = selectedItem.Text;
            
            // Tag, PlateRecognitionEvent nesnesidir
            var plateEvent = selectedItem.Tag as PlateRecognitionEvent;
            int cameraChannel = plateEvent?.CameraChannel ?? 1;

            using (var dialog = new EditPlateDialog(currentPlate, cameraChannel))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    // ✅ Veritabanında plakayı güncelle (TabloGecis)
                    try
                    {
                        var eventTime = plateEvent?.EventTime ?? DateTime.Now;
                        string updateQuery = @"
                            UPDATE TabloGecis 
                            SET Plaka = @NewPlate 
                            WHERE Plaka = @OldPlate 
                              AND Tarihsaat = @EventTime";
                        var updateParams = new[]
                        {
                            new System.Data.SqlClient.SqlParameter("@NewPlate", dialog.NewPlateNumber),
                            new System.Data.SqlClient.SqlParameter("@OldPlate", currentPlate),
                            new System.Data.SqlClient.SqlParameter("@EventTime", eventTime)
                        };
                        int updated = _db.ExecuteNonQuery(updateQuery, updateParams);
                        
                        if (updated == 0)
                        {
                            // Zaman eşleşmezse en son kaydı güncelle
                            string fallbackQuery = @"
                                UPDATE TabloGecis 
                                SET Plaka = @NewPlate 
                                WHERE ID = (SELECT TOP 1 ID FROM TabloGecis WHERE Plaka = @OldPlate ORDER BY Tarihsaat DESC)";
                            var fallbackParams = new[]
                            {
                                new System.Data.SqlClient.SqlParameter("@NewPlate", dialog.NewPlateNumber),
                                new System.Data.SqlClient.SqlParameter("@OldPlate", currentPlate)
                            };
                            updated = _db.ExecuteNonQuery(fallbackQuery, fallbackParams);
                        }
                        
                        _logger?.Debug($"[PLATE_EDIT] DB updated: {currentPlate} → {dialog.NewPlateNumber}, rows={updated}");
                        
                        // ✅ 1. ListView cache'ini güncelle (_masterPlateItems)
                        if (_masterPlateItems != null && _masterPlateItems.Count > 0)
                        {
                            foreach (var cachedItem in _masterPlateItems)
                            {
                                if (cachedItem.SubItems[0].Text == currentPlate)
                                {
                                    cachedItem.SubItems[0].Text = dialog.NewPlateNumber;
                                }
                            }
                            _logger?.Debug($"[PLATE_EDIT] Cache updated: {_masterPlateItems.Count} items");
                        }
                        
                        // ✅ 2. Açık olan rapor formlarını yenile
                        RefreshOpenReportForms(dialog.NewPlateNumber, currentPlate);
                    }
                    catch (Exception ex)
                    {
                        _logger?.Error($"[PLATE_EDIT] DB update failed: {ex.Message}");
                        MessageBox.Show($"Veritabanı güncellenemedi: {ex.Message}", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }

                    // ✅ 3. Listedeki plakayı güncelle
                    selectedItem.Text = dialog.NewPlateNumber;
                    
                    // ✅ 4. Yön filtresi aktifse, filtreyi yeniden uygula
                    if (_directionFilter != 0)
                    {
                        ApplyDirectionFilter();
                    }
                    
                    // Kapı açılsın mı?
                    if (dialog.OpenBarrier)
                    {
                        OpenBarrierForCamera(cameraChannel, dialog.NewPlateNumber);
                    }
                    
                    UpdateStatus($"Plaka düzenlendi: {currentPlate} → {dialog.NewPlateNumber}");
                }
            }
        }
        
        /// <summary>
        /// Açık olan rapor formlarını yenile (plaka değişikliği için)
        /// </summary>
        private void RefreshOpenReportForms(string newPlate, string oldPlate)
        {
            try
            {
                // InsideOutsideVehicleReportForm'ları bul ve yenile
                foreach (Form form in Application.OpenForms)
                {
                    if (form is InsideOutsideVehicleReportForm insideForm)
                    {
                        // Cache'leri temizle ve raporu yeniden yükle
                        insideForm.RefreshReportAfterPlateEdit(newPlate, oldPlate);
                    }
                    else if (form is UnknownVehicleReportForm unknownForm)
                    {
                        // UnknownVehicleReportForm'u yenile
                        unknownForm.RefreshReportAfterPlateEdit(newPlate, oldPlate);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.Error($"[REFRESH_REPORTS] Error: {ex.Message}");
            }
        }

        private void MnuOpenBarrier_Click(object sender, EventArgs e)
        {
            if (plateEventList.SelectedItems.Count == 0)
            {
                MessageBox.Show("Lütfen önce bir plaka seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedItem = plateEventList.SelectedItems[0];
            string plateNumber = selectedItem.Text;
            int? cameraChannel = selectedItem.Tag as int?;

            OpenBarrierForCamera(cameraChannel ?? 1, plateNumber);
        }

        private void MnuAddToWhitelist_Click(object sender, EventArgs e)
        {
            if (plateEventList.SelectedItems.Count == 0)
            {
                MessageBox.Show("Lütfen önce bir plaka seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedItem = plateEventList.SelectedItems[0];
            string plateNumber = selectedItem.Text;

            // Plaka zaten kayıtlı mı kontrol et
            var existingPlate = _plateRepository.GetByPlateNumberAll(plateNumber);
            if (existingPlate != null)
            {
                MessageBox.Show($"{plateNumber} plakası zaten sistemde kayıtlı!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Abone Tanımlama formunu aç ve plakayı parametreyle geç
            var form = new PlateManagementForm(_plateRepository, _quotaRepository, _db.ConnectionString);
            form.SetPlateNumber(plateNumber);
            form.Show();
        }

        private void MnuAddGuestVehicle_Click(object sender, EventArgs e)
        {
            if (plateEventList.SelectedItems.Count == 0)
            {
                MessageBox.Show("Lütfen önce bir plaka seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedItem = plateEventList.SelectedItems[0];
            string plateNumber = selectedItem.Text;

            // Misafir Araç Kayıt formunu aç ve plakayı otomatik doldur
            var form = new GuestVehicleForm(plateNumber);
            form.Show();
        }

        private void OpenBarrierForCamera(int cameraChannel, string plateNumber)
        {
            try
            {
                if (_multiCameraManager != null)
                {
                    bool result = _multiCameraManager.ManualTriggerBarrier(cameraChannel);
                    if (result)
                    {
                        UpdateStatus($"Kapı açıldı: Kamera {cameraChannel} - {plateNumber}");
                        MessageBox.Show($"Kapı açıldı!\n\nKamera: {cameraChannel}\nPlaka: {plateNumber}", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show($"Kapı açılamadı!\n\nKamera {cameraChannel} bulunamadı veya bağlı değil.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                else
                {
                    MessageBox.Show("Kamera bağlantısı bulunamadı!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (InvalidOperationException)
            {
                MessageBox.Show($"Kapı açma hatası: Invalid operation", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (NullReferenceException)
            {
                MessageBox.Show($"Kapı açma hatası: Null reference", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kapı açma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Kullanıcı Menüsü

        private void BtnUsersMenu_Click2(object sender, EventArgs e)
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
                // ✅ Yetki kontrolü
                if (!_authService.HasPermission(_currentUser, PermissionKeys.USER_VIEW))
                {
                    ShowAccessDeniedDialog("Kullanıcı Tanımlama", PermissionKeys.USER_VIEW);
                    return;
                }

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

        #endregion

        #region Yön Filtreleme (All/Entry/Exit Cycle)

        private int _directionFilter = 0; // 0=Hepsi, 1=Giriş (⬇), 2=Çıkış (⬆)
        private List<ListViewItem> _masterPlateItems = new List<ListViewItem>(); // Tüm araçlar (master cache - hiçbir filtre yok)

        private void PlatesList_ColumnClick(object sender, ColumnClickEventArgs e)
         {
             System.Diagnostics.Debug.WriteLine($"[CLICK] Sütun {e.Column} tıklandı");
             
             // Yön sütunu (index 2)
             if (e.Column != 2)
                 return;

             // ✅ ÖNCE cache'i güncelle (ListView'deki items'ları kaydedilmesi için)
             if (plateEventList != null && plateEventList.Items.Count > 0)
             {
                 var items = new List<ListViewItem>();
                 foreach (ListViewItem item in plateEventList.Items)
                 {
                     items.Add(item);
                 }
                 UpdatePlatesCache(items);
                 System.Diagnostics.Debug.WriteLine($"[CLICK] Cache güncellendi: {_masterPlateItems.Count} araç");
             }

             // Döngü: Hepsi (0) → Giriş (1) → Çıkış (2) → Hepsi (0)
             _directionFilter = (_directionFilter + 1) % 3;
             System.Diagnostics.Debug.WriteLine($"[CLICK] Filter değişti: {_directionFilter}");
             ApplyDirectionFilter();
             UpdateDirectionColumnHeader();
         }
        
        private void UpdateDirectionColumnHeader()
        {
            if (plateEventList == null || plateEventList.Columns.Count < 3)
                return;
            
            string headerText = "Yön";
            
            if (_directionFilter == 0)
                headerText = "Yön\n(🔄 Hepsi)";
            else if (_directionFilter == 1)
                headerText = "Yön\n(▼ Giriş)";
            else if (_directionFilter == 2)
                headerText = "Yön\n(▲ Çıkış)";
            
            plateEventList.Columns[2].Text = headerText;
        }

        public void UpdatePlatesCache(List<ListViewItem> items)
        {
            // Master cache'i güncelle (TÜM araçlar, filtre yok)
            if (items != null && items.Count > 0)
            {
                // Deep copy: Her item'ı tamamen kopyala
                _masterPlateItems.Clear();
                foreach (var item in items)
                {
                    var copiedItem = new ListViewItem(
                        new[] {
                            item.SubItems[0].Text,  // Plaka
                            item.SubItems[1].Text,  // Adı Soyadı
                            item.SubItems[2].Text,  // Yön
                            item.SubItems[3].Text   // Saat
                        });
                    copiedItem.Tag = item.Tag;
                    copiedItem.ForeColor = item.ForeColor;
                    _masterPlateItems.Add(copiedItem);
                }
                System.Diagnostics.Debug.WriteLine($"[CACHE_UPDATE] Master cache güncellendi: {_masterPlateItems.Count} araç");
            }

            // NOT: ApplyDirectionFilter çağırma - sadece cache'i güncelle
            // Filtreleme sadece user yön sütununa tıkladığında çalışsın
        }

        private void ApplyDirectionFilter()
         {
             System.Diagnostics.Debug.WriteLine($"[FILTER] ApplyDirectionFilter çağrıldı - Filter={_directionFilter}, Cache={_masterPlateItems?.Count ?? 0}");
             
             if (plateEventList == null || plateEventList.IsDisposed)
                 return;

             plateEventList.Items.Clear();

             // Master cache boşsa hiçbir şey gösterme
             if (_masterPlateItems == null || _masterPlateItems.Count == 0)
             {
                 System.Diagnostics.Debug.WriteLine($"[FILTER] Cache boş! {_directionFilter} filtresinde araç gösterilmeyecek");
                 return;
             }

            // Araçları göster (master cache'den)
            int addedCount = 0;
            foreach (var item in _masterPlateItems)
            {
                // Filter OFF ise her şeyi göster
                if (_directionFilter == 0)
                {
                    var newItem = new ListViewItem(
                        new[] { 
                            item.SubItems[0].Text,  // Plaka
                            item.SubItems[1].Text,  // Adı Soyadı
                            item.SubItems[2].Text,  // Yön
                            item.SubItems[3].Text   // Saat
                        });
                    newItem.Tag = item.Tag;
                    newItem.ForeColor = item.ForeColor;
                    plateEventList.Items.Add(newItem);
                    addedCount++;
                    continue;
                    }

                    // Filter aktif - yön kontrolü yap
                    if (item.SubItems.Count > 2)
                    {
                    string directionText = item.SubItems[2].Text;
                    
                    bool isEntry = directionText.Contains("▼") || directionText.Contains("⬇") || directionText.Contains("GİRİŞ");
                    bool shouldShow = false;

                    if (_directionFilter == 1) // Sadece giriş
                        shouldShow = isEntry;
                    else if (_directionFilter == 2) // Sadece çıkış
                        shouldShow = !isEntry;

                    if (shouldShow)
                    {
                        var newItem = new ListViewItem(
                            new[] { 
                                item.SubItems[0].Text,  // Plaka
                                item.SubItems[1].Text,  // Adı Soyadı
                                item.SubItems[2].Text,  // Yön
                                item.SubItems[3].Text   // Saat
                            });
                        newItem.Tag = item.Tag;
                        newItem.ForeColor = item.ForeColor;
                        plateEventList.Items.Add(newItem);
                        addedCount++;
                    }
                    }
                    }
                    System.Diagnostics.Debug.WriteLine($"[FILTER] Filter={_directionFilter}, {addedCount} araç eklendi");
                    }

        #endregion
    }
}
