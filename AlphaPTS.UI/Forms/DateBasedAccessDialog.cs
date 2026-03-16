using System;
using System.Drawing;
using System.Windows.Forms;
using System.Data.SqlClient;
using AlphaPTS.Data;

namespace AlphaPTS.UI.Forms
{
    public class DateBasedAccessDialog : Form
    {
        private readonly DatabaseHelper _db;
        private readonly int _plateId;
        private readonly string _plateNumber;

        private CheckBox chkEnabled;
        private DateTimePicker dtpStartDate;
        private DateTimePicker dtpEndDate;
        private Button btnSave;

        public DateBasedAccessDialog(int plateId, string plateNumber)
        {
            _db = new DatabaseHelper();
            _plateId = plateId;
            _plateNumber = plateNumber;
            
            EnsureColumns();
            InitializeComponent();
            LoadCurrentSettings();
        }

        private void EnsureColumns()
        {
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    
                    try 
                    { 
                        new SqlCommand("ALTER TABLE Plates ADD HasDateBasedAccess BIT DEFAULT 0", conn).ExecuteNonQuery(); 
                    } 
                    catch (System.Data.SqlClient.SqlException sqlEx)
                    {
                        // Column already exists (expected)
                        System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] HasDateBasedAccess column error: {sqlEx.Number}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] HasDateBasedAccess error: {ex.Message}");
                    }
                    
                    try 
                    { 
                        new SqlCommand("ALTER TABLE Plates ADD AccessStartDate DATETIME", conn).ExecuteNonQuery(); 
                    } 
                    catch (System.Data.SqlClient.SqlException sqlEx)
                    {
                        // Column already exists (expected)
                        System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] AccessStartDate column error: {sqlEx.Number}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] AccessStartDate error: {ex.Message}");
                    }
                    
                    try 
                    { 
                        new SqlCommand("ALTER TABLE Plates ADD AccessEndDate DATETIME", conn).ExecuteNonQuery(); 
                    } 
                    catch (System.Data.SqlClient.SqlException sqlEx)
                    {
                        // Column already exists (expected)
                        System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] AccessEndDate column error: {sqlEx.Number}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] AccessEndDate error: {ex.Message}");
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] Connection SQL error: {sqlEx.Message}");
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] Connection InvalidOp: {opEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DateBasedAccessDialog.EnsureColumns] Connection error: {ex.Message}");
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Tarih Bazlı Abonelik İşlemi";
            this.Size = new Size(400, 320);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.White;

            var font = new Font("Segoe UI", 10, FontStyle.Bold);

            // Başlık
            var lblTitle = new Label
            {
                Text = $"📋 Tarih Bazlı Geçiş İşlemleri",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 100, 180),
                Location = new Point(20, 15),
                AutoSize = true
            };

            var lblPlate = new Label
            {
                Text = $"Plaka: {_plateNumber}",
                Font = font,
                Location = new Point(20, 45),
                AutoSize = true
            };

            // Tarihli Geçiş Toggle
            var lblEnabled = new Label
            {
                Text = "Tarihli Geçiş :",
                Font = font,
                Location = new Point(20, 85),
                AutoSize = true
            };

            chkEnabled = new CheckBox
            {
                Text = "Kapalı",
                Font = font,
                Location = new Point(150, 82),
                AutoSize = true,
                Appearance = Appearance.Button,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.LightGray
            };
            chkEnabled.CheckedChanged += ChkEnabled_CheckedChanged;

            // Başlangıç Tarihi
            var lblStart = new Label
            {
                Text = "Baş. Tarihi :",
                Font = font,
                Location = new Point(20, 125),
                AutoSize = true
            };

            dtpStartDate = new DateTimePicker
            {
                Font = font,
                Location = new Point(150, 122),
                Size = new Size(200, 28),
                Format = DateTimePickerFormat.Short
            };

            // Bitiş Tarihi
            var lblEnd = new Label
            {
                Text = "Bitiş Tarihi :",
                Font = font,
                Location = new Point(20, 165),
                AutoSize = true
            };

            dtpEndDate = new DateTimePicker
            {
                Font = font,
                Location = new Point(150, 162),
                Size = new Size(200, 28),
                Format = DateTimePickerFormat.Short
            };

            // Kaydet Butonu
            btnSave = new Button
            {
                Text = "✔  İşlemi Tamamla",
                Font = font,
                Size = new Size(340, 40),
                Location = new Point(20, 205),
                BackColor = Color.FromArgb(76, 175, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            this.Controls.AddRange(new Control[] {
                lblTitle, lblPlate, lblEnabled, chkEnabled,
                lblStart, dtpStartDate, lblEnd, dtpEndDate, btnSave
            });
        }

        private void ChkEnabled_CheckedChanged(object sender, EventArgs e)
        {
            if (chkEnabled.Checked)
            {
                chkEnabled.Text = "Açık";
                chkEnabled.BackColor = Color.FromArgb(76, 175, 80);
                chkEnabled.ForeColor = Color.White;
            }
            else
            {
                chkEnabled.Text = "Kapalı";
                chkEnabled.BackColor = Color.LightGray;
                chkEnabled.ForeColor = Color.Black;
            }

            dtpStartDate.Enabled = chkEnabled.Checked;
            dtpEndDate.Enabled = chkEnabled.Checked;
        }

        private void LoadCurrentSettings()
        {
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(
                        "SELECT HasDateBasedAccess, AccessStartDate, AccessEndDate FROM Plates WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", _plateId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                bool hasAccess = !reader.IsDBNull(0) && reader.GetBoolean(0);
                                chkEnabled.Checked = hasAccess;

                                if (!reader.IsDBNull(1))
                                    dtpStartDate.Value = reader.GetDateTime(1);

                                if (!reader.IsDBNull(2))
                                    dtpEndDate.Value = reader.GetDateTime(2);
                            }
                        }
                    }
                }

                ChkEnabled_CheckedChanged(null, null);
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DATE_ACCESS_LOAD] SQL error: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DATE_ACCESS_LOAD] Invalid operation: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DATE_ACCESS_LOAD] Error: {ex.Message}");
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (chkEnabled.Checked && dtpEndDate.Value < dtpStartDate.Value)
            {
                MessageBox.Show("Bitiş tarihi, başlangıç tarihinden önce olamaz!", "Uyarı", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(@"
                        UPDATE Plates SET 
                            HasDateBasedAccess = @HasAccess,
                            AccessStartDate = @StartDate,
                            AccessEndDate = @EndDate
                        WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@HasAccess", chkEnabled.Checked);
                        cmd.Parameters.AddWithValue("@StartDate", chkEnabled.Checked ? (object)dtpStartDate.Value.Date : DBNull.Value);
                        cmd.Parameters.AddWithValue("@EndDate", chkEnabled.Checked ? (object)dtpEndDate.Value.Date.AddDays(1).AddSeconds(-1) : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Id", _plateId);
                        cmd.ExecuteNonQuery();
                    }
                }

                string status = chkEnabled.Checked 
                    ? $"Tarih bazlı geçiş AKTİF\n{dtpStartDate.Value:dd.MM.yyyy} - {dtpEndDate.Value:dd.MM.yyyy}" 
                    : "Tarih bazlı geçiş KAPALI";

                MessageBox.Show($"İşlem tamamlandı!\n\n{status}", "Bilgi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kayıt hatası: {ex.Message}", "Hata", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

