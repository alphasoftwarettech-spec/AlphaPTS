using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public class TransitionGroupFormComplete : Form
    {
        private readonly string _connectionString;
        private int _currentGroupId = 0;

        // SOL Panel
        private TextBox txtGroupName;
        private NumericUpDown numMaxVehicles;
        private NumericUpDown numSharedGroupId;
        private CheckBox chkCapacity;
        private CheckBox chkHistorical;
        private RadioButton rbAllow, rbDeny;
        private DateTimePicker dtpStart, dtpEnd;
        private CheckBox chkExitHistorical, chkExitTimeControl;

        // ORTA Panel - Kameralar
        private DataGridView dgvCameras;

        // SAĞ Panel - Günler
        private CheckBox[] chkDays = new CheckBox[7];
        private DateTimePicker[] dtpDayStart = new DateTimePicker[7];
        private DateTimePicker[] dtpDayEnd = new DateTimePicker[7];

        // ALT - Liste
        private DataGridView dgvGroups;

        public TransitionGroupFormComplete(string connectionString)
        {
            _connectionString = connectionString;
            InitializeUI();
            LoadCameras();
            LoadGroups();
        }

        private void InitializeUI()
        {
            this.Text = "🎫 Geçiş Grubu Tanımlama ve Yetkilendirme Formu";
            this.Size = new Size(1400, 850);
            this.StartPosition = FormStartPosition.CenterScreen;

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                Padding = new Padding(10)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F)); // Sol
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F)); // Orta
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F)); // Sağ
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 450F));     // Üst
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));      // Alt

            // SOL - Grup Tanımlama
            mainLayout.Controls.Add(CreateLeftPanel(), 0, 0);

            // ORTA - Kameralar
            mainLayout.Controls.Add(CreateCameraPanel(), 1, 0);

            // SAĞ - Günlük Zaman
            mainLayout.Controls.Add(CreateDaysPanel(), 2, 0);

            // ALT - Liste
            var listPanel = CreateListPanel();
            mainLayout.Controls.Add(listPanel, 0, 1);
            mainLayout.SetColumnSpan(listPanel, 3);

            this.Controls.Add(mainLayout);
        }

        private GroupBox CreateLeftPanel()
        {
            var grp = new GroupBox { Text = "📝 Yeni Geçiş Grubu Tanımlama", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 12 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            int row = 0;

            layout.Controls.Add(new Label { Text = "Grup Adı:", Dock = DockStyle.Fill }, 0, row);
            txtGroupName = new TextBox { Dock = DockStyle.Fill };
            layout.Controls.Add(txtGroupName, 1, row++);

            layout.Controls.Add(new Label { Text = "Max Araç Sa.:", Dock = DockStyle.Fill }, 0, row);
            var pnl = new FlowLayoutPanel { Dock = DockStyle.Fill };
            numMaxVehicles = new NumericUpDown { Width = 80, Maximum = 999 };
            pnl.Controls.Add(numMaxVehicles);
            pnl.Controls.Add(new Label { Text = "(0:Sınırsız)", ForeColor = Color.Gray });
            layout.Controls.Add(pnl, 1, row++);

            layout.Controls.Add(new Label { Text = "Ortak Grup ID:", Dock = DockStyle.Fill }, 0, row);
            numSharedGroupId = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1, Maximum = 999, Value = 1 };
            layout.Controls.Add(numSharedGroupId, 1, row++);

            chkCapacity = new CheckBox { Text = "Otopark Kapasitesini Değiştirme", Checked = true, Dock = DockStyle.Fill };
            layout.Controls.Add(chkCapacity, 1, row++);

            chkHistorical = new CheckBox { Text = "Tarih Bazlı Geçiş Aktif", Dock = DockStyle.Fill };
            chkHistorical.CheckedChanged += (s, e) =>
            {
                rbAllow.Enabled = chkHistorical.Checked;
                rbDeny.Enabled = chkHistorical.Checked;
                dtpStart.Enabled = chkHistorical.Checked;
                dtpEnd.Enabled = chkHistorical.Checked;
            };
            layout.Controls.Add(chkHistorical, 1, row++);

            layout.Controls.Add(new Label { Text = "Tarihsel Geçiş:", Dock = DockStyle.Fill }, 0, row);
            var pnlRadio = new FlowLayoutPanel { Dock = DockStyle.Fill };
            rbAllow = new RadioButton { Text = "Geçiş İzinli", Checked = true, Enabled = false };
            rbDeny = new RadioButton { Text = "Geçiş Yasak", Enabled = false };
            pnlRadio.Controls.AddRange(new Control[] { rbAllow, rbDeny });
            layout.Controls.Add(pnlRadio, 1, row++);

            layout.Controls.Add(new Label { Text = "Başlangıç Tarihi:", Dock = DockStyle.Fill }, 0, row);
            dtpStart = new DateTimePicker { Dock = DockStyle.Fill, Enabled = false, Format = DateTimePickerFormat.Short };
            layout.Controls.Add(dtpStart, 1, row++);

            layout.Controls.Add(new Label { Text = "Bitiş Tarihi:", Dock = DockStyle.Fill }, 0, row);
            dtpEnd = new DateTimePicker { Dock = DockStyle.Fill, Enabled = false, Format = DateTimePickerFormat.Short };
            dtpEnd.Value = DateTime.Now.AddMonths(1);
            layout.Controls.Add(dtpEnd, 1, row++);

            chkExitHistorical = new CheckBox { Text = "Çıkışta Tarihsel Engelleme Yapma", Dock = DockStyle.Fill };
            layout.Controls.Add(chkExitHistorical, 1, row++);

            chkExitTimeControl = new CheckBox { Text = "Çıkış Kapısında Gün ve Zaman Kontrolü Yapma", Dock = DockStyle.Fill };
            layout.Controls.Add(chkExitTimeControl, 1, row++);

            // Butonlar
            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Fill };
            var btnNew = new Button { Text = "Yeni", Width = 90, Height = 35, BackColor = Color.FromArgb(0, 150, 136), ForeColor = Color.White };
            var btnSave = new Button { Text = "Kaydet", Width = 90, Height = 35, BackColor = Color.FromArgb(40, 167, 69), ForeColor = Color.White };
            var btnDelete = new Button { Text = "Sil", Width = 90, Height = 35, BackColor = Color.FromArgb(220, 53, 69), ForeColor = Color.White };

            btnNew.Click += BtnNew_Click;
            btnSave.Click += BtnSave_Click;
            btnDelete.Click += BtnDelete_Click;

            btnPanel.Controls.AddRange(new Control[] { btnNew, btnSave, btnDelete });
            layout.Controls.Add(btnPanel, 0, row);
            layout.SetColumnSpan(btnPanel, 2);

            grp.Controls.Add(layout);
            return grp;
        }

        private GroupBox CreateCameraPanel()
        {
            var grp = new GroupBox { Text = "📹 Geçiş Noktası ve Zaman Kontrolü", Dock = DockStyle.Fill, Padding = new Padding(10) };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(240, 240, 240) };
            var lblHeader = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            lblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60F));
            lblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            lblHeader.Controls.Add(new Label { Text = "Aktif", Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter }, 0, 0);
            lblHeader.Controls.Add(new Label { Text = "Geçiş Noktası", Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 1, 0);
            header.Controls.Add(lblHeader);
            layout.Controls.Add(header, 0, 0);

            dgvCameras = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            var chkCol = new DataGridViewCheckBoxColumn { Name = "Aktif", HeaderText = "", Width = 60 };
            dgvCameras.Columns.Add(chkCol);
            dgvCameras.Columns.Add("ID", "ID");
            dgvCameras.Columns.Add("GeçişNoktası", "Geçiş Noktası");
            dgvCameras.Columns["ID"].Width = 50;
            dgvCameras.Columns["ID"].ReadOnly = true;
            dgvCameras.Columns["ID"].Visible = false;
            dgvCameras.Columns["GeçişNoktası"].ReadOnly = true;

            layout.Controls.Add(dgvCameras, 0, 1);

            var info = new Label
            {
                Text = "✓ işaretli kameralar bu grup için geçiş noktası olarak eklenecektir.",
                Dock = DockStyle.Fill,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(info, 0, 2);

            grp.Controls.Add(layout);
            return grp;
        }

        private GroupBox CreateDaysPanel()
        {
            var grp = new GroupBox { Text = "📅 Günlük Zaman Kontrolü", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 9 };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            string[] days = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

            for (int i = 0; i < 7; i++)
            {
                chkDays[i] = new CheckBox { Text = days[i], Dock = DockStyle.Fill };
                layout.Controls.Add(chkDays[i], 0, i);

                dtpDayStart[i] = new DateTimePicker
                {
                    Dock = DockStyle.Fill,
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "HH:mm:ss",
                    ShowUpDown = true,
                    Value = DateTime.Today
                };
                layout.Controls.Add(dtpDayStart[i], 1, i);

                var lblDash = new Label { Text = "-", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };

                dtpDayEnd[i] = new DateTimePicker
                {
                    Dock = DockStyle.Fill,
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "HH:mm:ss",
                    ShowUpDown = true,
                    Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59)
                };

                var pnl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3 };
                pnl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
                pnl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
                pnl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
                pnl.Controls.Add(dtpDayStart[i], 0, 0);
                pnl.Controls.Add(lblDash, 1, 0);
                pnl.Controls.Add(dtpDayEnd[i], 2, 0);
                layout.Controls.Add(pnl, 1, i);
                layout.SetColumnSpan(pnl, 2);
            }

            // Alt bilgi
            var info1 = new CheckBox { Text = "Çıkışta Tarihsel Engelleme Yapma", Dock = DockStyle.Fill, ForeColor = Color.Green };
            layout.Controls.Add(info1, 0, 7);
            layout.SetColumnSpan(info1, 3);

            var info2 = new CheckBox { Text = "Çıkış Kapısında Gün ve Zaman Kontrolü Yapma", Dock = DockStyle.Fill, ForeColor = Color.Green };
            layout.Controls.Add(info2, 0, 8);
            layout.SetColumnSpan(info2, 3);

            grp.Controls.Add(layout);
            return grp;
        }

        private GroupBox CreateListPanel()
        {
            var grp = new GroupBox { Text = "📋 Mevcut Gruplar Listesi", Dock = DockStyle.Fill, Padding = new Padding(10) };

            dgvGroups = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false
            };

            dgvGroups.Columns.Add("SıraNo", "Sıra No");
            dgvGroups.Columns.Add("GrupAdı", "Grup Adı");
            dgvGroups.Columns.Add("GrupİçiAraçS", "Grup İçi Araç S...");
            dgvGroups.Columns.Add("Bilgi", "Bilgi");
            dgvGroups.Columns.Add("ÇıkıştaTarihsel", "Çıkışta Tarihsel...");
            dgvGroups.Columns.Add("ÇıkışdaGünKo", "Çıkışda Gün Ko...");
            dgvGroups.Columns.Add("OrtakGrupID", "Ortak Grup ID");
            dgvGroups.Columns.Add("OtoparkKapasit", "Otopark Kapasiit...");

            dgvGroups.Columns["SıraNo"].Width = 60;
            dgvGroups.SelectionChanged += DgvGroups_SelectionChanged;

            grp.Controls.Add(dgvGroups);
            return grp;
        }

        private void LoadCameras()
        {
            try
            {
                var cameras = new List<KeyValuePair<int, string>>();
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloKamera (Turkish)
                    var cmd = new SqlCommand("SELECT ID, Adi FROM TabloKamera WHERE Aktif = 1 ORDER BY Adi", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        dgvCameras.Rows.Clear();
                        while (reader.Read())
                        {
                            int id = reader.GetInt32(0);
                            string name = reader.IsDBNull(1) ? "" : reader.GetString(1);
                            cameras.Add(new KeyValuePair<int, string>(id, name));
                        }
                    }
                }
                dgvCameras.Rows.Clear();
                foreach (var cam in cameras
                             .OrderBy(c => GetCameraSortOrder(c.Value))
                             .ThenBy(c => c.Value ?? string.Empty, StringComparer.CurrentCultureIgnoreCase))
                {
                    dgvCameras.Rows.Add(false, cam.Key, cam.Value);
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

        private void LoadGroups()
        {
            try
            {
                dgvGroups.Rows.Clear();
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    var cmd = new SqlCommand("SELECT Id, Name, MaxVehicleCount, SharedGroupId FROM TransitionGroups WHERE IsActive = 1 ORDER BY Name", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            dgvGroups.Rows.Add(
                                reader.GetInt32(0),
                                reader.GetString(1),
                                reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                                "",
                                "✓",
                                "✓",
                                reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                                "✓"
                            );
                        }
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvGroups_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvGroups.SelectedRows.Count == 0)
            {
                _currentGroupId = 0;
                ClearForm();
                return;
            }

            _currentGroupId = (int)dgvGroups.SelectedRows[0].Cells["SıraNo"].Value;

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Grup bilgisi
                    var cmd = new SqlCommand("SELECT Name, MaxVehicleCount, SharedGroupId FROM TransitionGroups WHERE Id = @id", conn);
                    cmd.Parameters.AddWithValue("@id", _currentGroupId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtGroupName.Text = reader.GetString(0);
                            numMaxVehicles.Value = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                            numSharedGroupId.Value = reader.IsDBNull(2) ? 1 : reader.GetInt32(2);
                        }
                    }

                    // Kameraları işaretle
                    var cmdCam = new SqlCommand("SELECT CameraId FROM TransitionGroupCameras WHERE GroupId = @id AND IsActive = 1", conn);
                    cmdCam.Parameters.AddWithValue("@id", _currentGroupId);
                    var selectedCameras = new List<int>();
                    using (var reader = cmdCam.ExecuteReader())
                    {
                        while (reader.Read())
                            selectedCameras.Add(reader.GetInt32(0));
                    }

                    foreach (DataGridViewRow row in dgvCameras.Rows)
                    {
                        int camId = (int)row.Cells["ID"].Value;
                        row.Cells["Aktif"].Value = selectedCameras.Contains(camId);
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnNew_Click(object sender, EventArgs e)
        {
            _currentGroupId = 0;
            dgvGroups.ClearSelection();
            ClearForm();
        }

        private void ClearForm()
        {
            txtGroupName.Clear();
            numMaxVehicles.Value = 0;
            numSharedGroupId.Value = 1;
            chkCapacity.Checked = true;
            chkHistorical.Checked = false;

            foreach (DataGridViewRow row in dgvCameras.Rows)
                row.Cells["Aktif"].Value = false;

            for (int i = 0; i < 7; i++)
                chkDays[i].Checked = false;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtGroupName.Text))
            {
                MessageBox.Show("Grup adı giriniz.", "Uyarı");
                return;
            }

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        int groupId = _currentGroupId;

                        if (groupId == 0)
                        {
                            var cmd = new SqlCommand(@"
                                INSERT INTO TransitionGroups (Name, MaxVehicleCount, SharedGroupId, IncludeInCapacity, IsActive, CreatedDate, UpdatedDate)
                                VALUES (@name, @max, @shared, @cap, 1, GETDATE(), GETDATE()); SELECT CAST(SCOPE_IDENTITY() AS INT)", conn, tx);
                            cmd.Parameters.AddWithValue("@name", txtGroupName.Text);
                            cmd.Parameters.AddWithValue("@max", (int)numMaxVehicles.Value);
                            cmd.Parameters.AddWithValue("@shared", (int)numSharedGroupId.Value);
                            cmd.Parameters.AddWithValue("@cap", chkCapacity.Checked);
                            groupId = (int)cmd.ExecuteScalar();
                        }
                        else
                        {
                            var cmd = new SqlCommand(@"
                                UPDATE TransitionGroups SET Name = @name, MaxVehicleCount = @max, 
                                SharedGroupId = @shared, IncludeInCapacity = @cap, UpdatedDate = GETDATE()
                                WHERE Id = @id", conn, tx);
                            cmd.Parameters.AddWithValue("@id", groupId);
                            cmd.Parameters.AddWithValue("@name", txtGroupName.Text);
                            cmd.Parameters.AddWithValue("@max", (int)numMaxVehicles.Value);
                            cmd.Parameters.AddWithValue("@shared", (int)numSharedGroupId.Value);
                            cmd.Parameters.AddWithValue("@cap", chkCapacity.Checked);
                            cmd.ExecuteNonQuery();
                        }

                        // Kameraları kaydet
                        new SqlCommand($"DELETE FROM TransitionGroupCameras WHERE GroupId = {groupId}", conn, tx).ExecuteNonQuery();

                        foreach (DataGridViewRow row in dgvCameras.Rows)
                        {
                            if (row.Cells["Aktif"].Value != null && (bool)row.Cells["Aktif"].Value)
                            {
                                var cmd = new SqlCommand("INSERT INTO TransitionGroupCameras (GroupId, CameraId, IsActive, CreatedDate) VALUES (@gid, @cid, 1, GETDATE())", conn, tx);
                                cmd.Parameters.AddWithValue("@gid", groupId);
                                cmd.Parameters.AddWithValue("@cid", (int)row.Cells["ID"].Value);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Zamanlamaları kaydet
                        new SqlCommand($"DELETE FROM TransitionGroupSchedules WHERE GroupId = {groupId}", conn, tx).ExecuteNonQuery();

                        for (int i = 0; i < 7; i++)
                        {
                            if (chkDays[i].Checked)
                            {
                                int dayOfWeek = (i == 6) ? 0 : i + 1; // Pazar=0
                                var cmd = new SqlCommand(@"
                                    INSERT INTO TransitionGroupSchedules (GroupId, DayOfWeek, StartTime, EndTime, IsActive, CreatedDate)
                                    VALUES (@gid, @day, @start, @end, 1, GETDATE())", conn, tx);
                                cmd.Parameters.AddWithValue("@gid", groupId);
                                cmd.Parameters.AddWithValue("@day", dayOfWeek);
                                cmd.Parameters.AddWithValue("@start", dtpDayStart[i].Value.TimeOfDay);
                                cmd.Parameters.AddWithValue("@end", dtpDayEnd[i].Value.TimeOfDay);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        MessageBox.Show("Kaydedildi!", "Başarılı");
                        LoadGroups();
                        BtnNew_Click(null, null);
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvGroups.SelectedRows.Count == 0)
            {
                MessageBox.Show("Silinecek grup seçiniz.", "Uyarı");
                return;
            }

            if (MessageBox.Show($"{dgvGroups.SelectedRows.Count} grup silinecek. Emin misiniz?", "Onay", MessageBoxButtons.YesNo) != DialogResult.Yes)
                return;

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    foreach (DataGridViewRow row in dgvGroups.SelectedRows)
                    {
                        new SqlCommand($"DELETE FROM TransitionGroups WHERE Id = {(int)row.Cells["SıraNo"].Value}", conn).ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Silindi!", "Başarılı");
                LoadGroups();
                BtnNew_Click(null, null);
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
