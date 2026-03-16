using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class CapacitySettingsForm : Form
    {
        private readonly string _connectionString;

        private ComboBox cmbGroupId;
        private TextBox txtGroupName;
        private NumericUpDown numCapacity;
        private Label lblVehicleCount;
        private Button btnSave;
        private Button btnNewGroup;
        private Button btnDeleteGroup;
        private ListView lstCameras;
        private CheckBox chkCapacityEnabled;

        public CapacitySettingsForm()
        {
            _connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
            InitializeComponent();
            EnsureTablesExist();
            LoadCapacityGroups();
        }

        private void InitializeComponent()
        {
            this.Text = "🅿️ Kapasite Düzeltme Formu";
            this.Size = new Size(500, 490);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.White;
            // ✅ Icon: Kapasite/Parking simgesi
            this.Icon = SystemIcons.Information;

            // GroupBox
            var grpMain = new GroupBox
            {
                Text = "🅿️ Kapasite Değiştirme İşlemleri",
                Location = new Point(15, 10),
                Size = new Size(455, 340),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 62, 80)
            };
            this.Controls.Add(grpMain);

            int labelX = 20;
            int controlX = 160;
            int y = 35;
            int rowHeight = 40;

            // Kapasite Grup ID
            var lblGroupId = new Label
            {
                Text = "Kapasite Grup ID :",
                Location = new Point(labelX, y + 3),
                Size = new Size(130, 25),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            };
            grpMain.Controls.Add(lblGroupId);

            cmbGroupId = new ComboBox
            {
                Location = new Point(controlX, y),
                Size = new Size(200, 28),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbGroupId.SelectedIndexChanged += CmbGroupId_SelectedIndexChanged;
            grpMain.Controls.Add(cmbGroupId);

            // Yeni Grup butonu
            btnNewGroup = new Button
            {
                Text = "+",
                Location = new Point(370, y),
                Size = new Size(35, 28),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnNewGroup.FlatAppearance.BorderSize = 0;
            btnNewGroup.Click += BtnNewGroup_Click;
            grpMain.Controls.Add(btnNewGroup);

            // Sil butonu
            btnDeleteGroup = new Button
            {
                Text = "X",
                Location = new Point(410, y),
                Size = new Size(35, 28),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = Color.FromArgb(231, 76, 60),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDeleteGroup.FlatAppearance.BorderSize = 0;
            btnDeleteGroup.Click += BtnDeleteGroup_Click;
            grpMain.Controls.Add(btnDeleteGroup);

            y += rowHeight;

            // Kapasite Grup Adı
            var lblGroupName = new Label
            {
                Text = "Kapasite Grup Adı :",
                Location = new Point(labelX, y + 3),
                Size = new Size(130, 25),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            };
            grpMain.Controls.Add(lblGroupName);

            txtGroupName = new TextBox
            {
                Location = new Point(controlX, y),
                Size = new Size(280, 28),
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            grpMain.Controls.Add(txtGroupName);

            y += rowHeight;

            // Toplam Kapasite
            var lblCapacity = new Label
            {
                Text = "Toplam Kapasite :",
                Location = new Point(labelX, y + 3),
                Size = new Size(130, 25),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            };
            grpMain.Controls.Add(lblCapacity);

            numCapacity = new NumericUpDown
            {
                Location = new Point(controlX, y),
                Size = new Size(120, 28),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Minimum = 1,
                Maximum = 10000,
                Value = 300
            };
            grpMain.Controls.Add(numCapacity);

            y += rowHeight;

            // İçerdeki Araç Sayısı
            var lblVehicleCountLabel = new Label
            {
                Text = "İçerdeki Araç Sayısı :",
                Location = new Point(labelX, y + 3),
                Size = new Size(130, 25),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            };
            grpMain.Controls.Add(lblVehicleCountLabel);

            lblVehicleCount = new Label
            {
                Text = "0",
                Location = new Point(controlX, y + 3),
                Size = new Size(100, 25),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(41, 128, 185)
            };
            grpMain.Controls.Add(lblVehicleCount);

            y += rowHeight + 10;

            // Kameralar Listesi
            var lblCameras = new Label
            {
                Text = "Bu Gruptaki Kameralar:",
                Location = new Point(labelX, y),
                Size = new Size(200, 25),
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            grpMain.Controls.Add(lblCameras);

            y += 25;

            lstCameras = new ListView
            {
                Location = new Point(labelX, y),
                Size = new Size(420, 100),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                CheckBoxes = false
            };
            lstCameras.Columns.Add("ID", 50);
            lstCameras.Columns.Add("Kamera Adı", 200);
            lstCameras.Columns.Add("Tip", 80);
            lstCameras.Columns.Add("Kanal", 70);
            grpMain.Controls.Add(lstCameras);

            // Kapasite Kontrolü Aktif/Pasif checkbox
            chkCapacityEnabled = new CheckBox
            {
                Text = "Kapasite Kontrolü Aktif",
                Location = new Point(15, 360),
                Size = new Size(250, 30),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 62, 80),
                Checked = false
            };
            chkCapacityEnabled.CheckedChanged += ChkCapacityEnabled_CheckedChanged;
            this.Controls.Add(chkCapacityEnabled);

            // Ayarları Kaydet butonu
            btnSave = new Button
            {
                Text = "✔ Ayarları Kaydet",
                Location = new Point(15, 395),
                Size = new Size(455, 45),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                ImageAlign = ContentAlignment.MiddleLeft
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;
            this.Controls.Add(btnSave);
        }

        private void ChkCapacityEnabled_CheckedChanged(object sender, EventArgs e)
        {
            if (chkCapacityEnabled.Checked)
            {
                chkCapacityEnabled.ForeColor = Color.FromArgb(46, 204, 113);
                chkCapacityEnabled.Text = "✅ Kapasite Kontrolü Aktif";
            }
            else
            {
                chkCapacityEnabled.ForeColor = Color.FromArgb(231, 76, 60);
                chkCapacityEnabled.Text = "❌ Kapasite Kontrolü Pasif";
            }
        }

        private void EnsureTablesExist()
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // CapacityGroups tablosu var mı kontrol et
                    string checkTable = @"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CapacityGroups')
                        BEGIN
                            CREATE TABLE CapacityGroups (
                                Id INT IDENTITY(1,1) PRIMARY KEY,
                                GroupName NVARCHAR(100) NOT NULL,
                                TotalCapacity INT DEFAULT 300,
                                IsActive BIT DEFAULT 1,
                                CreatedDate DATETIME DEFAULT GETDATE(),
                                UpdatedDate DATETIME DEFAULT GETDATE()
                            )
                            INSERT INTO CapacityGroups (GroupName, TotalCapacity, IsActive)
                            VALUES (N'Ana Otopark', 300, 1)
                        END";

                    using (var cmd = new SqlCommand(checkTable, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    // Cameras tablosuna CapacityGroupId sütunu ekle
                    string addColumn = @"
                        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Cameras') AND name = 'CapacityGroupId')
                        BEGIN
                            ALTER TABLE Cameras ADD CapacityGroupId INT NULL
                            UPDATE Cameras SET CapacityGroupId = 1 WHERE CapacityGroupId IS NULL
                        END";

                    using (var cmd = new SqlCommand(addColumn, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    // CapacityGroups tablosuna IsCapacityEnabled sütunu ekle
                    string addEnabledColumn = @"
                        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('CapacityGroups') AND name = 'IsCapacityEnabled')
                        BEGIN
                            ALTER TABLE CapacityGroups ADD IsCapacityEnabled BIT DEFAULT 0
                            UPDATE CapacityGroups SET IsCapacityEnabled = 0 WHERE IsCapacityEnabled IS NULL
                        END";

                    using (var cmd = new SqlCommand(addEnabledColumn, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                // Schema initialization failed - non-critical
            }
            catch (InvalidOperationException ex)
            {
                // Connection issue - non-critical
            }
        }

        private void LoadCapacityGroups()
        {
            try
            {
                cmbGroupId.Items.Clear();

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string sql = "SELECT Id, GroupName FROM CapacityGroups WHERE IsActive = 1 ORDER BY Id";
                    using (var cmd = new SqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var item = new CapacityGroupItem
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1)
                            };
                            cmbGroupId.Items.Add(item);
                        }
                    }
                }

                if (cmbGroupId.Items.Count > 0)
                {
                    cmbGroupId.SelectedIndex = 0;
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Gruplar yükleme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Gruplar yükleme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CmbGroupId_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbGroupId.SelectedItem == null) return;

            var selectedGroup = (CapacityGroupItem)cmbGroupId.SelectedItem;
            LoadGroupDetails(selectedGroup.Id);
        }

        private void LoadGroupDetails(int groupId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Grup bilgilerini al
                    string sql = "SELECT GroupName, TotalCapacity FROM CapacityGroups WHERE Id = @Id";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", groupId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtGroupName.Text = reader.GetString(0);
                                numCapacity.Value = reader.GetInt32(1);
                            }
                        }
                    }

                    // IsCapacityEnabled sütununu ayrı sorgula (sütun yoksa hata vermez)
                     // KapasiteAktifMi = Turkish column name for IsCapacityEnabled
                     try
                     {
                         string sqlEnabled = "SELECT ISNULL(KapasiteAktifMi, 0) FROM CapacityGroups WHERE Id = @Id";
                         using (var cmd = new SqlCommand(sqlEnabled, conn))
                         {
                             cmd.Parameters.AddWithValue("@Id", groupId);
                             var result = cmd.ExecuteScalar();
                             chkCapacityEnabled.Checked = result != null && Convert.ToBoolean(result);
                         }
                     }
                     catch (System.Data.SqlClient.SqlException sqlEx)
                     {
                         System.Diagnostics.Debug.WriteLine($"[LoadGroupDetails-IsCapacityEnabled] SQL Error: {sqlEx.Message}");
                         chkCapacityEnabled.Checked = false;
                     }
                     catch (InvalidOperationException opEx)
                     {
                         System.Diagnostics.Debug.WriteLine($"[LoadGroupDetails-IsCapacityEnabled] Operation Error: {opEx.Message}");
                         chkCapacityEnabled.Checked = false;
                     }

                    // İçerdeki araç sayısını hesapla
                    int vehicleCount = GetVehicleCountByGroup(groupId, conn);
                    lblVehicleCount.Text = vehicleCount.ToString();

                    // Bu gruptaki kameraları listele
                    LoadGroupCameras(groupId, conn);
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Grup bilgileri yükleme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Grup bilgileri yükleme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int GetVehicleCountByGroup(int groupId, SqlConnection conn)
        {
            try
            {
                // Bu gruptaki kameraların channel'larını al
                var channels = new List<int>();
                // ✅ DÜZELTME: TabloKamera (Turkish)
                string channelSql = "SELECT Channel FROM TabloKamera WHERE CapacityGroupId = @GroupId AND Aktif = 1";
                using (var cmd = new SqlCommand(channelSql, conn))
                {
                    cmd.Parameters.AddWithValue("@GroupId", groupId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            channels.Add(reader.GetInt32(0));
                        }
                    }
                }

                if (channels.Count == 0) return 0;

                // Bu kanallardaki son 30 günlük Entry olan araç sayısı
                string channelList = string.Join(",", channels);
                string sql = $@"
                    SELECT COUNT(*) FROM (
                        SELECT PlateNumber, 
                               (SELECT TOP 1 EventType FROM AccessLogs a2 
                                WHERE a2.PlateNumber = a1.PlateNumber 
                                AND a2.CameraChannel IN ({channelList})
                                ORDER BY EventTime DESC) as LastEvent
                        FROM AccessLogs a1
                        WHERE EventTime >= DATEADD(DAY, -30, GETDATE())
                        AND CameraChannel IN ({channelList})
                        GROUP BY PlateNumber
                    ) sub
                    WHERE LastEvent = 'Entry'";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    var result = cmd.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : 0;
                }
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[GetVehicleCount] SQL Error: {sqlEx.Message}");
                return 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[GetVehicleCount] Unexpected Error: {ex.Message}");
                return 0;
            }
        }

        private void LoadGroupCameras(int groupId, SqlConnection conn)
        {
            lstCameras.Items.Clear();

            try
            {
                // ✅ DÜZELTME: TabloKamera (Turkish)
                string sql = @"SELECT ID, Adi, Type, Channel 
                               FROM TabloKamera 
                               WHERE CapacityGroupId = @GroupId AND Aktif = 1
                               ORDER BY Channel";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@GroupId", groupId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var item = new ListViewItem(reader.GetInt32(0).ToString());
                            item.SubItems.Add(reader.IsDBNull(1) ? "Kamera " + reader.GetInt32(0) : reader.GetString(1));
                            item.SubItems.Add(reader.IsDBNull(2) ? "Entry" : reader.GetString(2));
                            item.SubItems.Add(reader.GetInt32(3).ToString());
                            lstCameras.Items.Add(item);
                        }
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                // Kamera yükleme başarısız - liste boş kalır
            }
            catch (InvalidOperationException ex)
            {
                // Kamera yükleme işlemi hatası
            }
        }

        private void BtnNewGroup_Click(object sender, EventArgs e)
        {
            try
            {
                string groupName = ShowInputDialog(
                    "Yeni kapasite grubu adını girin:",
                    "Yeni Kapasite Grubu",
                    "Otopark " + (cmbGroupId.Items.Count + 1));

                if (string.IsNullOrWhiteSpace(groupName)) return;

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string sql = @"INSERT INTO CapacityGroups (GroupName, TotalCapacity, IsActive)
                                   VALUES (@Name, 300, 1);
                                   SELECT SCOPE_IDENTITY();";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", groupName);
                        var newId = Convert.ToInt32(cmd.ExecuteScalar());

                        MessageBox.Show($"Yeni kapasite grubu oluşturuldu: {groupName} (ID: {newId})",
                            "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }

                LoadCapacityGroups();
                cmbGroupId.SelectedIndex = cmbGroupId.Items.Count - 1;
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Grup oluşturma veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Grup oluşturma işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDeleteGroup_Click(object sender, EventArgs e)
        {
            if (cmbGroupId.SelectedItem == null) return;

            var selectedGroup = (CapacityGroupItem)cmbGroupId.SelectedItem;

            if (cmbGroupId.Items.Count <= 1)
            {
                MessageBox.Show("En az bir kapasite grubu olmalıdır!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"'{selectedGroup.Name}' grubunu silmek istediğinize emin misiniz?\n\nBu gruptaki kameralar varsayılan gruba taşınacaktır.",
                "Grup Sil",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Kameraları varsayılan gruba taşı
                    string moveCameras = "UPDATE Cameras SET CapacityGroupId = 1 WHERE CapacityGroupId = @Id";
                    using (var cmd = new SqlCommand(moveCameras, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", selectedGroup.Id);
                        cmd.ExecuteNonQuery();
                    }

                    // Grubu pasif yap
                    string deleteGroup = "UPDATE CapacityGroups SET IsActive = 0 WHERE Id = @Id";
                    using (var cmd = new SqlCommand(deleteGroup, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", selectedGroup.Id);
                        cmd.ExecuteNonQuery();
                    }

                    MessageBox.Show("Grup silindi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                LoadCapacityGroups();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Grup silme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Grup silme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (cmbGroupId.SelectedItem == null)
            {
                MessageBox.Show("Lütfen bir grup seçin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtGroupName.Text))
            {
                MessageBox.Show("Grup adı boş olamaz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedGroup = (CapacityGroupItem)cmbGroupId.SelectedItem;

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Temel bilgileri güncelle
                    string sql = @"UPDATE CapacityGroups 
                                   SET GroupName = @Name, TotalCapacity = @Capacity, UpdatedDate = GETDATE()
                                   WHERE Id = @Id";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", selectedGroup.Id);
                        cmd.Parameters.AddWithValue("@Name", txtGroupName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Capacity", (int)numCapacity.Value);
                        cmd.ExecuteNonQuery();
                    }

                    // IsCapacityEnabled sütununu güncelle
                     // KapasiteAktifMi = Turkish column name for IsCapacityEnabled
                     try
                     {
                         string sqlEnabled = "UPDATE CapacityGroups SET KapasiteAktifMi = @Enabled WHERE Id = @Id";
                         using (var cmd = new SqlCommand(sqlEnabled, conn))
                         {
                             cmd.Parameters.AddWithValue("@Id", selectedGroup.Id);
                             cmd.Parameters.AddWithValue("@Enabled", chkCapacityEnabled.Checked ? 1 : 0);
                             cmd.ExecuteNonQuery();
                         }
                     }
                     catch (System.Data.SqlClient.SqlException ex)
                     {
                         MessageBox.Show($"KapasiteAktifMi kaydedilemedi: {ex.Message}", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                MessageBox.Show("Ayarlar kaydedildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadCapacityGroups();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Kaydetme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Kaydetme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private class CapacityGroupItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public override string ToString() => $"{Id} - {Name}";
        }

        private string ShowInputDialog(string prompt, string title, string defaultValue)
        {
            Form inputForm = new Form
            {
                Width = 400,
                Height = 150,
                Text = title,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            Label lblPrompt = new Label { Left = 20, Top = 15, Width = 350, Text = prompt, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            TextBox txtInput = new TextBox { Left = 20, Top = 45, Width = 340, Text = defaultValue, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnOk = new Button { Text = "Tamam", Left = 180, Top = 80, Width = 80, DialogResult = DialogResult.OK };
            Button btnCancel = new Button { Text = "İptal", Left = 280, Top = 80, Width = 80, DialogResult = DialogResult.Cancel };

            inputForm.Controls.Add(lblPrompt);
            inputForm.Controls.Add(txtInput);
            inputForm.Controls.Add(btnOk);
            inputForm.Controls.Add(btnCancel);
            inputForm.AcceptButton = btnOk;
            inputForm.CancelButton = btnCancel;

            return inputForm.ShowDialog() == DialogResult.OK ? txtInput.Text : "";
        }
    }
}

