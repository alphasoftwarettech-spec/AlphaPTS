using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public class TransitionGroupForm : Form
    {
        private readonly string _connectionString;
        
        private DataGridView dgvGroups;
        private DataGridView dgvCameras;
        private TextBox txtGroupName;
        private NumericUpDown numMaxVehicles;
        private NumericUpDown numSharedGroupId;
        private CheckBox chkCapacity;
        private Button btnNew, btnSave, btnDelete;
        
        private List<CameraInfo> _cameras = new List<CameraInfo>();
        private int _currentGroupId = 0;

        public TransitionGroupForm(string connectionString)
        {
            _connectionString = connectionString;
            InitializeUI();
            LoadCameras();
            LoadGroups();
        }

        class CameraInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        private void InitializeUI()
        {
            this.Text = "Geçiş Grubu Yönetimi";
            this.Size = new Size(1200, 700);
            this.StartPosition = FormStartPosition.CenterScreen;

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(10)
            };
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 300F));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // SOL ÜST - Grup Bilgileri
            var grpInfo = new GroupBox { Text = "Grup Bilgileri", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6 };
            
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            layout.Controls.Add(new Label { Text = "Grup Adı:", Dock = DockStyle.Fill }, 0, 0);
            txtGroupName = new TextBox { Dock = DockStyle.Fill };
            layout.Controls.Add(txtGroupName, 1, 0);

            layout.Controls.Add(new Label { Text = "Max Araç:", Dock = DockStyle.Fill }, 0, 1);
            numMaxVehicles = new NumericUpDown { Dock = DockStyle.Fill, Maximum = 999 };
            layout.Controls.Add(numMaxVehicles, 1, 1);

            layout.Controls.Add(new Label { Text = "Ortak Grup ID:", Dock = DockStyle.Fill }, 0, 2);
            numSharedGroupId = new NumericUpDown { Dock = DockStyle.Fill, Maximum = 999 };
            layout.Controls.Add(numSharedGroupId, 1, 2);

            chkCapacity = new CheckBox { Text = "Kapasite Kontrolü Aktif", Checked = true, Dock = DockStyle.Fill };
            layout.Controls.Add(chkCapacity, 1, 3);

            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            btnNew = new Button { Text = "Yeni", Width = 80, Height = 35, BackColor = Color.FromArgb(0, 150, 136), ForeColor = Color.White };
            btnSave = new Button { Text = "Kaydet", Width = 80, Height = 35, BackColor = Color.FromArgb(40, 167, 69), ForeColor = Color.White };
            btnDelete = new Button { Text = "Sil", Width = 80, Height = 35, BackColor = Color.FromArgb(220, 53, 69), ForeColor = Color.White };
            
            btnNew.Click += BtnNew_Click;
            btnSave.Click += BtnSave_Click;
            btnDelete.Click += BtnDelete_Click;
            
            btnPanel.Controls.AddRange(new Control[] { btnNew, btnSave, btnDelete });
            layout.Controls.Add(btnPanel, 0, 5);
            layout.SetColumnSpan(btnPanel, 2);

            grpInfo.Controls.Add(layout);
            mainPanel.Controls.Add(grpInfo, 0, 0);

            // SAĞ ÜST - Kameralar
            var grpCameras = new GroupBox { Text = "Kameralar (✓ işaretli olanlar bu gruba eklenecek)", Dock = DockStyle.Fill };
            dgvCameras = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            
            var chkCol = new DataGridViewCheckBoxColumn { Name = "Selected", HeaderText = "Seç", Width = 50 };
            dgvCameras.Columns.Add(chkCol);
            dgvCameras.Columns.Add("ID", "ID");
            dgvCameras.Columns.Add("Name", "Kamera Adı");
            dgvCameras.Columns["ID"].Width = 50;
            dgvCameras.Columns["ID"].ReadOnly = true;
            dgvCameras.Columns["ID"].Visible = false;
            dgvCameras.Columns["Name"].ReadOnly = true;
            
            grpCameras.Controls.Add(dgvCameras);
            mainPanel.Controls.Add(grpCameras, 1, 0);

            // ALT - Grup Listesi
            var grpList = new GroupBox { Text = "Gruplar", Dock = DockStyle.Fill };
            dgvGroups = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            
            dgvGroups.Columns.Add("ID", "ID");
            dgvGroups.Columns.Add("Name", "Grup Adı");
            dgvGroups.Columns.Add("MaxVehicles", "Max Araç");
            dgvGroups.Columns.Add("Inside", "İçeride");
            dgvGroups.Columns.Add("Outside", "Dışarıda");
            dgvGroups.Columns["ID"].Width = 50;
            dgvGroups.Columns["MaxVehicles"].Width = 80;
            dgvGroups.Columns["Inside"].Width = 70;
            dgvGroups.Columns["Outside"].Width = 70;
            
            dgvGroups.SelectionChanged += DgvGroups_SelectionChanged;
            
            grpList.Controls.Add(dgvGroups);
            mainPanel.Controls.Add(grpList, 0, 1);
            mainPanel.SetColumnSpan(grpList, 2);

            this.Controls.Add(mainPanel);
        }

        private void LoadCameras()
        {
            try
            {
                _cameras.Clear();
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloKamera (Turkish)
                    var cmd = new SqlCommand("SELECT ID, Adi FROM TabloKamera WHERE Aktif = 1 ORDER BY Adi", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            _cameras.Add(new CameraInfo
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.IsDBNull(1) ? "" : reader.GetString(1)
                            });
                        }
                    }
                }
                _cameras = _cameras
                    .OrderBy(c => GetCameraSortOrder(c?.Name))
                    .ThenBy(c => c?.Name ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
                RefreshCameraGrid();
            }
            catch (SqlException ex)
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

        private void RefreshCameraGrid()
        {
            dgvCameras.Rows.Clear();
             
            List<int> selectedCameras = new List<int>();
            if (_currentGroupId > 0)
            {
                try
                {
                    using (var conn = new SqlConnection(_connectionString))
                    {
                        conn.Open();
                        var cmd = new SqlCommand("SELECT CameraId FROM TransitionGroupCameras WHERE GroupId = @id AND IsActive = 1", conn);
                        cmd.Parameters.AddWithValue("@id", _currentGroupId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                                selectedCameras.Add(reader.GetInt32(0));
                        }
                    }
                }
                catch (SqlException)
                {
                    // Veritabanı sorgusu başarısız - boş liste ile devam
                }
                catch (InvalidOperationException)
                {
                    // İşlem hatası - boş liste ile devam
                }
                catch (Exception)
                {
                    // Beklenmeyen hata - boş liste ile devam
                }
            }

            foreach (var camera in _cameras)
            {
                dgvCameras.Rows.Add(selectedCameras.Contains(camera.Id), camera.Id, camera.Name);
            }
        }

        private void LoadGroups()
        {
            try
            {
                dgvGroups.Rows.Clear();
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ Optimized: Single query instead of N+1
                    var cmd = new SqlCommand(@"
                        SELECT 
                            tg.Id,
                            tg.Name,
                            tg.MaxVehicleCount,
                            SUM(CASE WHEN pcv.IsInside = 1 THEN 1 ELSE 0 END) as InsideCount,
                            SUM(CASE WHEN pcv.IsInside = 0 THEN 1 ELSE 0 END) as OutsideCount
                        FROM TransitionGroups tg
                        LEFT JOIN PlateTransitionGroups ptg ON tg.Id = ptg.GroupId
                        LEFT JOIN PlateCurrentVehicles pcv ON ptg.PlateId = pcv.PlateId AND pcv.IsActive = 1
                        WHERE tg.IsActive = 1
                        GROUP BY tg.Id, tg.Name, tg.MaxVehicleCount
                        ORDER BY tg.Name", conn);
                    
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader.GetInt32(0);
                            string name = reader.GetString(1);
                            int maxVehicles = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                            int inside = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                            int outside = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
                            dgvGroups.Rows.Add(id, name, maxVehicles, inside, outside);
                        }
                    }
                }
            }
            catch (SqlException ex)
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
                txtGroupName.Clear();
                numMaxVehicles.Value = 0;
                numSharedGroupId.Value = 0;
                chkCapacity.Checked = true;
                RefreshCameraGrid();
                return;
            }

            _currentGroupId = (int)dgvGroups.SelectedRows[0].Cells["ID"].Value;
            
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    var cmd = new SqlCommand("SELECT Name, MaxVehicleCount, SharedGroupId, IncludeInCapacity FROM TransitionGroups WHERE Id = @id", conn);
                    cmd.Parameters.AddWithValue("@id", _currentGroupId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtGroupName.Text = reader.GetString(0);
                            numMaxVehicles.Value = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                            numSharedGroupId.Value = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                            chkCapacity.Checked = reader.GetBoolean(3);
                        }
                    }
                }
                RefreshCameraGrid();
            }
            catch (SqlException ex)
            {
                // Grup verisi yüklenemezse, form boş bırakılır
                System.Diagnostics.Debug.WriteLine($"[GROUP_LOAD_ERROR] SQL: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[GROUP_LOAD_ERROR] Operation: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[GROUP_LOAD_ERROR] {ex.Message}");
            }
        }

        private void BtnNew_Click(object sender, EventArgs e)
        {
            _currentGroupId = 0;
            dgvGroups.ClearSelection();
            txtGroupName.Clear();
            numMaxVehicles.Value = 0;
            numSharedGroupId.Value = 0;
            chkCapacity.Checked = true;
            RefreshCameraGrid();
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
                            cmd.Parameters.AddWithValue("@cap", chkCapacity.Checked ? 1 : 0);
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
                            cmd.Parameters.AddWithValue("@cap", chkCapacity.Checked ? 1 : 0);
                            cmd.ExecuteNonQuery();
                        }

                        // Kameraları kaydet
                        new SqlCommand($"DELETE FROM TransitionGroupCameras WHERE GroupId = {groupId}", conn, tx).ExecuteNonQuery();
                        
                        foreach (DataGridViewRow row in dgvCameras.Rows)
                        {
                            if (row.Cells["Selected"].Value != null && (bool)row.Cells["Selected"].Value)
                            {
                                var cmd = new SqlCommand(@"
                                    INSERT INTO TransitionGroupCameras (GroupId, CameraId, IsActive, CreatedDate)
                                    VALUES (@gid, @cid, 1, GETDATE())", conn, tx);
                                cmd.Parameters.AddWithValue("@gid", groupId);
                                cmd.Parameters.AddWithValue("@cid", (int)row.Cells["ID"].Value);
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
            catch (SqlException ex)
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
                        var cmd = new SqlCommand("DELETE FROM TransitionGroups WHERE Id = @id", conn);
                        cmd.Parameters.AddWithValue("@id", (int)row.Cells["ID"].Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Silindi!", "Başarılı");
                LoadGroups();
                BtnNew_Click(null, null);
            }
            catch (SqlException ex)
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
