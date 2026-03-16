using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;
using AlphaPTS.Data;

namespace AlphaPTS.UI.Forms
{
    public partial class GuestVehicleForm : Form
    {
        private DatabaseHelper _db;
        private TextBox txtAraRight;
        private string _defaultPlateNumber;

        public GuestVehicleForm(string plateNumber = null)
        {
            InitializeComponent();
            _db = new DatabaseHelper();
            _defaultPlateNumber = plateNumber;
        }

        private void GuestVehicleForm_Load(object sender, EventArgs e)
        {
            LoadCameras();
            LoadGecisTipleri();
            LoadSureBirimleri();
            LoadMisafirKayitlari();

            // Plaka doldur
            if (!string.IsNullOrEmpty(_defaultPlateNumber))
            {
                // Clean plate - remove emojis and special characters
                string cleanPlate = System.Text.RegularExpressions.Regex.Replace(_defaultPlateNumber.ToUpper(), @"[^A-Z0-9\-]", "");
                txtPlaka.Text = cleanPlate;
                LoadVehicleInfoByPlate(cleanPlate);
            }

            // Sağ panel arama kontrollerini bul ve event ekle
            foreach (Control ctrl in rightPanel.Controls)
            {
                if (ctrl is Panel searchPanel)
                {
                    foreach (Control c in searchPanel.Controls)
                    {
                        if (c is TextBox txt && txt.Tag?.ToString() == "SearchBox")
                        {
                            txtAraRight = txt;
                            txt.TextChanged += TxtAraRight_TextChanged;
                        }
                        if (c is Button btn && btn.Text == "Ara")
                        {
                            btn.Click += BtnAraRight_Click;
                        }
                    }
                }
            }
        }

        private void LoadCameras()
        {
            try
            {
                clbKapiYetkisi.Items.Clear();
                clbKapiYetkisi.Items.Add("Tüm Kapılar");

                var cameras = new List<CameraItem>();

                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloKamera (Turkish) kullan, Cameras değil
                    string query = "SELECT ID, Adi FROM TabloKamera WHERE Aktif = 1 ORDER BY Adi";
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int cameraId = reader.GetInt32(0);
                                string cameraName = reader.IsDBNull(1) ? $"Kamera {cameraId}" : reader.GetString(1);
                                cameras.Add(new CameraItem(cameraId, cameraName));
                            }
                        }
                    }
                }

                foreach (var camera in cameras
                             .OrderBy(c => GetCameraSortOrder(c?.Name))
                             .ThenBy(c => c?.Name ?? string.Empty, StringComparer.CurrentCultureIgnoreCase))
                {
                    clbKapiYetkisi.Items.Add(camera);
                }

                if (clbKapiYetkisi.Items.Count > 0)
                    clbKapiYetkisi.SetItemChecked(0, true);
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Kamera yükleme veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadCameras] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Kamera yükleme işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadCameras] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kamera yükleme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadCameras] Exception: {ex}");
            }
        }

        private static int GetCameraSortOrder(string cameraName)
        {
            if (string.IsNullOrWhiteSpace(cameraName))
                return 2;

            var upper = cameraName.Trim().ToUpperInvariant();

            if (upper.Contains("GİRİŞ") || upper.Contains("GIRIS") || upper.Contains("ENTRY"))
                return 0;
            if (upper.Contains("ÇIKIŞ") || upper.Contains("CIKIS") || upper.Contains("EXIT"))
                return 1;

            return 2;
        }

        private class CameraItem
        {
            public int Id { get; set; }
            public string Name { get; set; }

            public CameraItem(int id, string name)
            {
                Id = id;
                Name = name;
            }

            public override string ToString()
            {
                return Name;
            }
        }

        private bool _isCheckingAll = false;

        private void ClbKapiYetkisi_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_isCheckingAll) return;

            if (e.Index == 0)
            {
                _isCheckingAll = true;
                bool isChecked = e.NewValue == CheckState.Checked;

                for (int i = 1; i < clbKapiYetkisi.Items.Count; i++)
                {
                    clbKapiYetkisi.SetItemChecked(i, isChecked);
                }
                _isCheckingAll = false;
            }
        }

        private void LoadGecisTipleri()
        {
            cmbGecisTipi.Items.Clear();
            cmbGecisTipi.Items.Add("Zamana Bağlı Geçiş Hakkı");
            cmbGecisTipi.Items.Add("Tek Seferlik (Bir Giriş-Bir Çıkış)");
            cmbGecisTipi.SelectedIndex = 0;
        }

        private void LoadSureBirimleri()
        {
            cmbSureBirimi.Items.Clear();
            cmbSureBirimi.Items.Add("Dakika");
            cmbSureBirimi.Items.Add("Saat");
            cmbSureBirimi.Items.Add("Gün");
            cmbSureBirimi.SelectedIndex = 0;
        }

        private void LoadVehicleInfoByPlate(string plateNumber)
        {
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT TOP 1 
                            VehicleColor, VehicleType, VehicleBrand, VehicleModel
                        FROM Subscribers
                        WHERE PlateNumber = @PlateNumber AND IsActive = 1
                        ORDER BY CreatedAt DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@PlateNumber", plateNumber.ToUpper());
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtRenk.Text = reader.IsDBNull(0) ? "" : reader.GetString(0);
                                txtModel.Text = reader.IsDBNull(3) ? "" : reader.GetString(3);
                                txtMarka.Text = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                return;
                            }
                        }
                    }

                    query = @"
                        SELECT TOP 1 
                            VehicleColor, VehicleType
                        FROM AccessLogs
                        WHERE PlateNumber = @PlateNumber
                        ORDER BY EventTime DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@PlateNumber", plateNumber.ToUpper());
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtRenk.Text = reader.IsDBNull(0) ? "" : reader.GetString(0);
                            }
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadVehicleInfoByPlate] SQL Error: {sqlEx.Message}");
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadVehicleInfoByPlate] InvalidOp: {opEx.Message}");
            }
            catch (ArgumentException argEx)
            {
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadVehicleInfoByPlate] Argument Error: {argEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadVehicleInfoByPlate] Exception: {ex.Message}");
            }
        }

        private void LoadMisafirKayitlari(string searchText = "")
        {
            try
            {
                dgvMisafirKayitlari.Rows.Clear();
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT TOP 100 
                            PlateNumber, 
                            ISNULL(GuestName, '') + ' ' + ISNULL(GuestSurname, '') AS MisafirAdi,
                            ISNULL(Block, '') AS Blok,
                            ISNULL(Apartment, '') AS Daire,
                            EntryTime,
                            CASE 
                                WHEN GuestCancelled = 1 THEN 'İptal'
                                WHEN ExitTime IS NOT NULL THEN 'Çıkış Yaptı'
                                WHEN EntryTime IS NOT NULL THEN 'İçeride'
                                ELSE 'Beklemede'
                            END AS Durum
                        FROM GuestVehicles 
                        WHERE IsActive = 1";

                    if (!string.IsNullOrWhiteSpace(searchText))
                    {
                        query += @" AND (PlateNumber LIKE @search 
                                   OR GuestName LIKE @search 
                                   OR GuestSurname LIKE @search 
                                   OR Block LIKE @search 
                                   OR Apartment LIKE @search)";
                    }

                    query += " ORDER BY CreatedDate DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        if (!string.IsNullOrWhiteSpace(searchText))
                        {
                            cmd.Parameters.AddWithValue("@search", $"%{searchText}%");
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string rawPlaka = reader.IsDBNull(0) ? "" : reader.GetString(0);
                                // Clean plate - remove emojis and special characters
                                string plaka = System.Text.RegularExpressions.Regex.Replace(rawPlaka, @"[^A-Z0-9\-]", "");
                                string misafirAdi = reader.IsDBNull(1) ? "" : reader.GetString(1);
                                string blok = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                string daire = reader.IsDBNull(3) ? "" : reader.GetString(3);
                                string giris = reader.IsDBNull(4) ? "" : reader.GetDateTime(4).ToString("dd.MM.yyyy HH:mm");
                                string durum = reader.IsDBNull(5) ? "" : reader.GetString(5);

                                dgvMisafirKayitlari.Rows.Add(plaka, misafirAdi.Trim(), blok, daire, giris, durum);
                            }
                        }
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadMisafirKayitlari] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadMisafirKayitlari] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadMisafirKayitlari] Exception: {ex}");
            }
        }

        private void TxtAraRight_TextChanged(object sender, EventArgs e)
        {
            // Anlık arama (her karakter girişinde)
        }

        private void BtnAraRight_Click(object sender, EventArgs e)
        {
            string searchText = txtAraRight?.Text ?? "";
            LoadMisafirKayitlari(searchText);
        }

        private void BtnAbonelerdenSec_Click(object sender, EventArgs e)
        {
            using (var dialog = new SelectPlateDialog())
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    var selected = dialog.SelectedPlate;
                    if (selected != null)
                    {
                        txtMisafirAdi.Text = selected.Name;
                        txtMisafirSoyadi.Text = selected.Surname;
                        txtBlok.Text = selected.Block;
                        txtDaire.Text = selected.Floor;
                    }
                }
            }
        }

        private void BtnGenelTemizle_Click(object sender, EventArgs e)
        {
            txtPlaka.Clear();
            txtModel.Clear();
            txtAdi.Clear();
            txtRenk.Clear();
            txtSoyadi.Clear();
            txtTcNo.Clear();
            txtMarka.Clear();
            txtNot.Clear();
        }

        private void BtnMisafirTemizle_Click(object sender, EventArgs e)
        {
            txtMisafirAdi.Clear();
            txtMisafirSoyadi.Clear();
            txtBlok.Clear();
            txtDaire.Clear();
        }

        private void BtnSonKaydiGetir_Click(object sender, EventArgs e)
        {
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT TOP 1 
                            PlateNumber, VehicleModel, GuestName, VehicleColor, 
                            GuestSurname, TcNo, VehicleBrand, Notes,
                            ResidentName, ResidentSurname, Block, Apartment,
                            PassType, VisitDuration, DurationUnit,
                            StopOnExit, GuestCancelled, DenyExitIfOvertime
                        FROM GuestVehicles 
                        WHERE IsActive = 1
                        ORDER BY CreatedDate DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                 // Clean plate - remove emojis and special characters
                                 string rawPlate = reader.IsDBNull(0) ? "" : reader.GetString(0);
                                 string cleanPlate = System.Text.RegularExpressions.Regex.Replace(rawPlate, @"[^A-Z0-9\-]", "");
                                 txtPlaka.Text = cleanPlate;
                                 txtModel.Text = reader.IsDBNull(1) ? "" : reader.GetString(1);
                                txtAdi.Text = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                txtRenk.Text = reader.IsDBNull(3) ? "" : reader.GetString(3);
                                txtSoyadi.Text = reader.IsDBNull(4) ? "" : reader.GetString(4);
                                txtTcNo.Text = reader.IsDBNull(5) ? "" : reader.GetString(5);
                                txtMarka.Text = reader.IsDBNull(6) ? "" : reader.GetString(6);
                                txtNot.Text = reader.IsDBNull(7) ? "" : reader.GetString(7);
                                txtMisafirAdi.Text = reader.IsDBNull(8) ? "" : reader.GetString(8);
                                txtMisafirSoyadi.Text = reader.IsDBNull(9) ? "" : reader.GetString(9);
                                txtBlok.Text = reader.IsDBNull(10) ? "" : reader.GetString(10);
                                txtDaire.Text = reader.IsDBNull(11) ? "" : reader.GetString(11);

                                string passType = reader.IsDBNull(12) ? "" : reader.GetString(12);
                                for (int i = 0; i < cmbGecisTipi.Items.Count; i++)
                                {
                                    if (cmbGecisTipi.Items[i].ToString().Contains(passType))
                                    {
                                        cmbGecisTipi.SelectedIndex = i;
                                        break;
                                    }
                                }

                                if (!reader.IsDBNull(13))
                                    nudZiyaretSuresi.Value = reader.GetInt32(13);

                                string durationUnit = reader.IsDBNull(14) ? "" : reader.GetString(14);
                                for (int i = 0; i < cmbSureBirimi.Items.Count; i++)
                                {
                                    if (cmbSureBirimi.Items[i].ToString() == durationUnit)
                                    {
                                        cmbSureBirimi.SelectedIndex = i;
                                        break;
                                    }
                                }

                                chkCikmakIstedigindeDurdur.Checked = !reader.IsDBNull(15) && reader.GetBoolean(15);
                                chkMisafirlikIptal.Checked = !reader.IsDBNull(16) && reader.GetBoolean(16);
                                chkZiyaretSuresiAstigindaCikisIzinVerme.Checked = !reader.IsDBNull(17) && reader.GetBoolean(17);

                                MessageBox.Show("Son kayıt başarıyla getirildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                            else
                            {
                                MessageBox.Show("Henüz kayıt bulunmamaktadır.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                        }
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Son kayıt getirme veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadLastRecord] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Son kayıt getirme işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadLastRecord] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Son kayıt getirme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.LoadLastRecord] Exception: {ex}");
            }
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPlaka.Text))
            {
                MessageBox.Show("Plaka giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPlaka.Focus();
                return;
            }

            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        INSERT INTO GuestVehicles (
                            PlateNumber, VehicleModel, GuestName, VehicleColor, 
                            GuestSurname, TcNo, VehicleBrand, Notes,
                            ResidentName, ResidentSurname, Block, Apartment,
                            PassType, VisitDuration, DurationUnit,
                            StopOnExit, GuestCancelled, DenyExitIfOvertime,
                            PassagePoints, IsActive, CreatedDate, Status, TransitionGroupId,
                            EntryDateTime, EstimatedExitDateTime
                        ) VALUES (
                            @PlateNumber, @VehicleModel, @GuestName, @VehicleColor,
                            @GuestSurname, @TcNo, @VehicleBrand, @Notes,
                            @ResidentName, @ResidentSurname, @Block, @Apartment,
                            @PassType, @VisitDuration, @DurationUnit,
                            @StopOnExit, @GuestCancelled, @DenyExitIfOvertime,
                            @PassagePoints, 1, GETDATE(), 'Beklemede', 
                            (SELECT TOP 1 Id FROM TransitionGroups WHERE IsActive = 1 ORDER BY Id),
                            GETDATE(), @EstimatedExitDateTime
                        )";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        // Extract only alphanumeric characters and dashes from plate
                        string cleanPlate = System.Text.RegularExpressions.Regex.Replace(txtPlaka.Text.Trim().ToUpper(), @"[^A-Z0-9\-]", "");
                        cmd.Parameters.AddWithValue("@PlateNumber", cleanPlate);
                        cmd.Parameters.AddWithValue("@VehicleModel", txtModel.Text.Trim());
                        cmd.Parameters.AddWithValue("@GuestName", txtAdi.Text.Trim());
                        cmd.Parameters.AddWithValue("@VehicleColor", txtRenk.Text.Trim());
                        cmd.Parameters.AddWithValue("@GuestSurname", txtSoyadi.Text.Trim());
                        cmd.Parameters.AddWithValue("@TcNo", txtTcNo.Text.Trim());
                        cmd.Parameters.AddWithValue("@VehicleBrand", txtMarka.Text.Trim());
                        cmd.Parameters.AddWithValue("@Notes", txtNot.Text.Trim());
                        cmd.Parameters.AddWithValue("@ResidentName", txtMisafirAdi.Text.Trim());
                        cmd.Parameters.AddWithValue("@ResidentSurname", txtMisafirSoyadi.Text.Trim());
                        cmd.Parameters.AddWithValue("@Block", txtBlok.Text.Trim());
                        cmd.Parameters.AddWithValue("@Apartment", txtDaire.Text.Trim());
                        cmd.Parameters.AddWithValue("@PassType", cmbGecisTipi.SelectedItem?.ToString() ?? "");
                        cmd.Parameters.AddWithValue("@VisitDuration", (int)nudZiyaretSuresi.Value);
                        cmd.Parameters.AddWithValue("@DurationUnit", cmbSureBirimi.SelectedItem?.ToString() ?? "");
                        cmd.Parameters.AddWithValue("@StopOnExit", chkCikmakIstedigindeDurdur.Checked);
                        cmd.Parameters.AddWithValue("@GuestCancelled", chkMisafirlikIptal.Checked);
                        cmd.Parameters.AddWithValue("@DenyExitIfOvertime", chkZiyaretSuresiAstigindaCikisIzinVerme.Checked);

                        // Seçili kameraları kaydet
                        string passagePoints = "";
                        for (int i = 0; i < clbKapiYetkisi.CheckedItems.Count; i++)
                        {
                            var item = clbKapiYetkisi.CheckedItems[i];
                            if (item is CameraItem cam)
                            {
                                passagePoints += cam.Id + ",";
                            }
                            else if (item.ToString() == "Tüm Kapılar")
                            {
                                passagePoints = "ALL";
                                break;
                            }
                        }
                        cmd.Parameters.AddWithValue("@PassagePoints", passagePoints.TrimEnd(','));

                        // Tahmini çıkış zamanını hesapla
                        DateTime estimatedExit = DateTime.Now;
                        int duration = (int)nudZiyaretSuresi.Value;
                        string unit = cmbSureBirimi.SelectedItem?.ToString() ?? "Dakika";
                        switch (unit)
                        {
                            case "Dakika":
                                estimatedExit = DateTime.Now.AddMinutes(duration);
                                break;
                            case "Saat":
                                estimatedExit = DateTime.Now.AddHours(duration);
                                break;
                            case "Gün":
                                estimatedExit = DateTime.Now.AddDays(duration);
                                break;
                        }
                        cmd.Parameters.AddWithValue("@EstimatedExitDateTime", estimatedExit);

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Misafir araç kaydı başarıyla oluşturuldu!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Formu temizle ve listeyi yenile
                BtnGenelTemizle_Click(null, null);
                BtnMisafirTemizle_Click(null, null);
                LoadMisafirKayitlari();
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Kayıt veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.BtnKaydet_Click] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Kayıt işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.BtnKaydet_Click] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kayıt hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleForm.BtnKaydet_Click] Exception: {ex}");
            }
        }
    }
}

