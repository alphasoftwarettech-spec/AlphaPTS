using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.UI.Services;
using AlphaPTS.UI.Utils;

namespace AlphaPTS.UI.Forms
{
    public partial class BlacklistVehicleReportForm : Form
    {
        private readonly DatabaseHelper _db;
        private const string PlateImageColumnName = "PlateImagePath";

        private Label lblKayitSayisi;
        private DateTimePicker dtpBaslangic;
        private DateTimePicker dtpBitis;
        private DateTimePicker dtpBaslangicTime;
        private DateTimePicker dtpBitisTime;
        private CheckBox chkFilterleriTemizle;
        private CheckBox chkDuzeyRenklendir;
        private CheckBox chkResimliRapor;
        private Button btnRaporla;
        private Button btnDisariAktar;
        private Button btnYazdir;
        private TextBox txtAra;
        private Button btnAra;
        private DataGridView dgvReport;
        private PictureBox picVehicle;
        private PictureBox picPrevVehicle;
        private SplitContainer splitContainer;
        private SplitContainer splitContainerImages;

        public BlacklistVehicleReportForm(DatabaseHelper db)
        {
            InitializeComponent();
            _db = db;
            InitializeComponentCustom();
            dgvReport.SelectionChanged += DgvReport_SelectionChanged;

            this.Shown += (s, e) =>
            {
                splitContainer.SplitterDistance = splitContainer.Width / 2;
                splitContainerImages.SplitterDistance = splitContainerImages.Width / 2;

                if (dgvReport.Rows.Count > 0)
                {
                    dgvReport.ClearSelection();
                    dgvReport.Rows[0].Selected = true;
                }
            };

            LoadReport();
        }

        private void InitializeComponentCustom()
        {
            Text = "🚫 Kara Liste Araç Hareket Raporu";
            Size = new Size(1600, 900);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = Color.White;
            // ✅ Icon: Kara Liste simgesi
            this.Icon = SystemIcons.Warning;

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                RowCount = 3,
                ColumnCount = 1,
                AutoSize = false
            };
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 125f));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50f));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // ========== HEADER PANEL ==========
            var headerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(10, 5, 10, 5)
            };

            var filterLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.White
            };

            var bold11 = new Font("Segoe UI", 11f, FontStyle.Bold);
            var bold10 = new Font("Segoe UI", 10f, FontStyle.Bold);

            // Sol panel - Başlık ve Tarihler
            var leftPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.White,
                Margin = new Padding(10, 5, 30, 0)
            };

            var lblTitle = new Label
            {
                Text = "📋 Kara Liste Araç Hareket Raporu",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 12)
            };
            leftPanel.Controls.Add(lblTitle);

            // Tarih paneli (alt alta)
            var datePanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.White,
                Padding = new Padding(0)
            };

            var row1 = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            var lblBaslangic = new Label { Text = "Başlangıç Tarihi :", Font = bold10, Width = 120, Margin = new Padding(0, 5, 5, 0) };
            dtpBaslangic = new DateTimePicker { Format = DateTimePickerFormat.Short, Font = bold10, Width = 110 };
            dtpBaslangicTime = new DateTimePicker { Format = DateTimePickerFormat.Time, ShowUpDown = true, Font = bold10, Width = 80 };
            dtpBaslangic.Value = DateTime.Today;
            dtpBaslangicTime.Value = DateTime.Today;

            row1.Controls.Add(lblBaslangic);
            row1.Controls.Add(dtpBaslangic);
            row1.Controls.Add(dtpBaslangicTime);

            var row2 = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true };
            var lblBitis = new Label { Text = "Bitiş Tarihi :", Font = bold10, Width = 120, Margin = new Padding(0, 5, 5, 0) };
            dtpBitis = new DateTimePicker { Format = DateTimePickerFormat.Short, Font = bold10, Width = 110 };
            dtpBitisTime = new DateTimePicker { Format = DateTimePickerFormat.Time, ShowUpDown = true, Font = bold10, Width = 80 };
            dtpBitis.Value = DateTime.Today;
            dtpBitisTime.Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);

            row2.Controls.Add(lblBitis);
            row2.Controls.Add(dtpBitis);
            row2.Controls.Add(dtpBitisTime);

            datePanel.Controls.Add(row1);
            datePanel.Controls.Add(row2);

            leftPanel.Controls.Add(datePanel);
            filterLayout.Controls.Add(leftPanel);

            // Butonlar
            var buttonPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(30, 20, 30, 0)
            };

            btnRaporla = CreateButton("🔍 Raporla", 100);
            btnDisariAktar = CreateButton("📥 Dışa Aktar", 115);
            btnYazdir = CreateButton("🖨️ Yazdır", 95);

            btnRaporla.Click += BtnRaporla_Click;
            btnDisariAktar.Click += BtnDisariAktar_Click;
            btnYazdir.Click += BtnYazdir_Click;

            buttonPanel.Controls.Add(btnRaporla);
            buttonPanel.Controls.Add(btnDisariAktar);
            buttonPanel.Controls.Add(btnYazdir);

            filterLayout.Controls.Add(buttonPanel);

            // Sağ panel - Kayıt sayısı ve Checkboxlar
            var rightPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(20, 5, 0, 0)
            };

            lblKayitSayisi = new Label
            {
                Text = "Kayıt Sayısı : 0",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.MidnightBlue,
                AutoSize = true
            };

            chkFilterleriTemizle = new CheckBox
            {
                Text = "Filtreleri Temizle",
                Font = bold10,
                AutoSize = true,
                Margin = new Padding(0, 3, 0, 0)
            };
            chkFilterleriTemizle.CheckedChanged += (s, e) =>
            {
                if (chkFilterleriTemizle.Checked)
                {
                    chkFilterleriTemizle.Checked = false;
                    txtAra.Text = "";
                    LoadReport();
                }
            };

            chkDuzeyRenklendir = new CheckBox
            {
                Text = "Düzey Bazında Renklendir",
                Font = bold10,
                AutoSize = true,
                Checked = true,
                Margin = new Padding(0, 3, 0, 0)
            };
            chkDuzeyRenklendir.CheckedChanged += (s, e) => ApplyRowColors();

            chkResimliRapor = new CheckBox
            {
                Text = "Raporu Resimli Oluştur",
                Font = bold10,
                AutoSize = true,
                Checked = true,
                Margin = new Padding(0, 3, 0, 0)
            };

            rightPanel.Controls.Add(lblKayitSayisi);
            rightPanel.Controls.Add(chkFilterleriTemizle);
            rightPanel.Controls.Add(chkDuzeyRenklendir);
            rightPanel.Controls.Add(chkResimliRapor);

            filterLayout.Controls.Add(rightPanel);

            headerPanel.Controls.Add(filterLayout);

            // ========== SEARCH PANEL ==========
            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(10, 8, 10, 8),
                BackColor = Color.White
            };

            txtAra = new TextBox
            {
                Width = 300,
                Font = new Font("Segoe UI", 11f),
                Margin = new Padding(0, 3, 10, 0)
            };
            txtAra.Text = "Tüm Alanlarda Ara";
            txtAra.ForeColor = Color.Gray;
            txtAra.GotFocus += (s, e) =>
            {
                if (txtAra.Text == "Tüm Alanlarda Ara")
                {
                    txtAra.Text = "";
                    txtAra.ForeColor = Color.Black;
                }
            };
            txtAra.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtAra.Text))
                {
                    txtAra.Text = "Tüm Alanlarda Ara";
                    txtAra.ForeColor = Color.Gray;
                }
            };
            txtAra.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    BtnAra_Click(s, e);
                }
            };

            btnAra = new Button
            {
                Text = "Ara",
                Width = 80,
                Height = 30,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            btnAra.Click += BtnAra_Click;

            searchPanel.Controls.Add(txtAra);
            searchPanel.Controls.Add(btnAra);

            // ========== SPLIT CONTAINER ==========
            splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                BackColor = Color.White
            };

            // Left - DataGridView
            dgvReport = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Color.Gainsboro,
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold)
                },
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold)
                },
                RowHeadersVisible = false
            };

            dgvReport.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "Plaka", DataPropertyName = "PlateNumber", FillWeight = 80, MinimumWidth = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "Adı", DataPropertyName = "OwnerName", FillWeight = 80, MinimumWidth = 70 },
                new DataGridViewTextBoxColumn { HeaderText = "Soyadı", DataPropertyName = "OwnerSurname", FillWeight = 80, MinimumWidth = 70 },
                new DataGridViewTextBoxColumn { HeaderText = "Sebep", DataPropertyName = "Reason", FillWeight = 100, MinimumWidth = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "Senaryo", DataPropertyName = "Scenario", FillWeight = 80, MinimumWidth = 70 },
                new DataGridViewTextBoxColumn { HeaderText = "Tarih Saat", DataPropertyName = "EventTimeText", FillWeight = 120, MinimumWidth = 100 },
                new DataGridViewTextBoxColumn { HeaderText = "Geçiş Noktası", DataPropertyName = "Location", FillWeight = 100, MinimumWidth = 80 },
                new DataGridViewTextBoxColumn { HeaderText = "Giriş/Çıkış", DataPropertyName = "EventType", FillWeight = 70, MinimumWidth = 60 },
                new DataGridViewTextBoxColumn { HeaderText = "Ses Çaldı", DataPropertyName = "SoundPlayed", FillWeight = 60, MinimumWidth = 50 },
                new DataGridViewTextBoxColumn { HeaderText = "Düzey", DataPropertyName = "Level", FillWeight = 50, MinimumWidth = 40 },
                new DataGridViewTextBoxColumn { HeaderText = "Kamera ID", DataPropertyName = "CameraId", FillWeight = 70, MinimumWidth = 60 },
                new DataGridViewTextBoxColumn { HeaderText = PlateImageColumnName, DataPropertyName = PlateImageColumnName, Visible = false }
            );

            splitContainer.Panel1.Controls.Add(dgvReport);

            // Right - Two PictureBoxes
            splitContainerImages = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                BackColor = Color.White
            };

            // Left Image - Current
            var leftImagePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var lblLeftImage = new Label
            {
                Text = "Seçilen Kayıt Resmi",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 25,
                BackColor = Color.WhiteSmoke
            };
            picVehicle = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.FixedSingle
            };
            leftImagePanel.Controls.Add(picVehicle);
            leftImagePanel.Controls.Add(lblLeftImage);
            splitContainerImages.Panel1.Controls.Add(leftImagePanel);

            // Right Image - Previous
            var rightImagePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var lblRightImage = new Label
            {
                Text = "Seçilen Kaydın Bir Önceki Resmi",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 25,
                BackColor = Color.WhiteSmoke
            };
            picPrevVehicle = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.FixedSingle
            };
            rightImagePanel.Controls.Add(picPrevVehicle);
            rightImagePanel.Controls.Add(lblRightImage);
            splitContainerImages.Panel2.Controls.Add(rightImagePanel);

            splitContainer.Panel2.Controls.Add(splitContainerImages);

            // Add to main panel
            mainPanel.Controls.Add(headerPanel, 0, 0);
            mainPanel.Controls.Add(searchPanel, 0, 1);
            mainPanel.Controls.Add(splitContainer, 0, 2);

            Controls.Add(mainPanel);
        }

        private Button CreateButton(string text, int width)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = 35,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(5),
                BackColor = Color.White
            };
            btn.FlatAppearance.BorderColor = Color.Gray;
            return btn;
        }

        private async void DgvReport_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvReport.SelectedRows.Count == 0)
            {
                picVehicle.Image = null;
                picPrevVehicle.Image = null;
                return;
            }

            var row = dgvReport.SelectedRows[0];
            var imagePath = row.Cells[PlateImageColumnName]?.Value?.ToString();

            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                await ImageLoadingService.LoadImageAsync(picVehicle, imagePath, ex =>
                {
                    picVehicle.Image = null;
                });
            }
            else
            {
                picVehicle.Image = null;
            }

            await LoadPreviousImageAsync(row);
        }

        private async Task LoadPreviousImageAsync(DataGridViewRow currentRow)
        {
            var currentIndex = currentRow.Index;
            if (currentIndex + 1 < dgvReport.Rows.Count)
            {
                var prevRow = dgvReport.Rows[currentIndex + 1];
                var prevImagePath = prevRow.Cells[PlateImageColumnName]?.Value?.ToString();

                if (!string.IsNullOrEmpty(prevImagePath) && File.Exists(prevImagePath))
                {
                    await ImageLoadingService.LoadImageAsync(picPrevVehicle, prevImagePath, ex =>
                    {
                        picPrevVehicle.Image = null;
                    });
                }
                else
                {
                    picPrevVehicle.Image = null;
                }
            }
            else
            {
                picPrevVehicle.Image = null;
            }
        }

        private void LoadReport()
        {
            try
            {
                var startDate = dtpBaslangic.Value.Date.Add(dtpBaslangicTime.Value.TimeOfDay);
                var endDate = dtpBitis.Value.Date.Add(dtpBitisTime.Value.TimeOfDay);

                var query = BuildReportQuery();
                var parameters = new[]
                {
                    new SqlParameter("@Start", startDate),
                    new SqlParameter("@End", endDate)
                };

                var dt = _db.ExecuteQuery(query, parameters);
                var list = ConvertToList(dt);

                dgvReport.DataSource = list;
                lblKayitSayisi.Text = $"Kayıt Sayısı : {list.Count}";

                ApplyRowColors();

                if (dgvReport.Rows.Count > 0)
                {
                    dgvReport.ClearSelection();
                    dgvReport.Rows[0].Selected = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Rapor yüklenirken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string BuildReportQuery(string additionalFilter = "")
        {
            return $@"
                SELECT TOP 500
                    al.Plaka AS PlateNumber,
                    ISNULL(a.Adi, '') AS OwnerName,
                    '' AS OwnerSurname,
                    ISNULL(b.Neden, '') AS Reason,
                    'Kara Liste' AS Scenario,
                    al.Tarihsaat AS EventTime,
                    ISNULL(c.Lokasyon, N'Bilinmiyor') AS Location,
                    ISNULL(al.Yon, 'Giriş') AS EventType,
                    CASE WHEN ISNULL(b.TespitteUyar, 0) = 1 THEN N'Evet' ELSE N'Hayır' END AS SoundPlayed,
                    1 AS Level,
                    al.Kameraid AS CameraId,
                    '' AS PlateImagePath
                FROM TabloGecis al
                LEFT JOIN TabloAbone a ON al.Plaka = a.Plaka
                LEFT JOIN TabloKaraListe b ON al.Plaka = b.Plaka
                LEFT JOIN TabloKamera c ON al.Kameraid = c.Channel
                WHERE b.Plaka IS NOT NULL  -- Sadece kara listede olanlar
                  AND al.Tarihsaat BETWEEN @Start AND @End
                  {additionalFilter}
                ORDER BY al.Tarihsaat DESC";
        }

        private List<BlacklistReportRow> ConvertToList(DataTable dt)
        {
            var list = new List<BlacklistReportRow>();

            foreach (DataRow row in dt.Rows)
            {
                var eventTime = row["EventTime"] != DBNull.Value ? (DateTime)row["EventTime"] : DateTime.MinValue;

                list.Add(new BlacklistReportRow
                {
                    PlateNumber = row["PlateNumber"]?.ToString() ?? "",
                    OwnerName = row["OwnerName"]?.ToString() ?? "",
                    OwnerSurname = row["OwnerSurname"]?.ToString() ?? "",
                    Reason = row["Reason"]?.ToString() ?? "",
                    Scenario = row["Scenario"]?.ToString() ?? "",
                    EventTime = eventTime,
                    EventTimeText = eventTime != DateTime.MinValue ? eventTime.ToString("dd.MM.yyyy HH:mm:ss") : "",
                    Location = row["Location"]?.ToString() ?? "",
                    EventType = row["EventType"]?.ToString() ?? "",
                    SoundPlayed = row["SoundPlayed"]?.ToString() ?? "",
                    Level = Convert.ToInt32(row["Level"] ?? 0),
                    CameraId = Convert.ToInt32(row["CameraId"] ?? 0),
                    PlateImagePath = row["PlateImagePath"]?.ToString() ?? ""
                });
            }

            return list;
        }

        private void ApplyRowColors()
        {
            if (!chkDuzeyRenklendir.Checked)
            {
                foreach (DataGridViewRow row in dgvReport.Rows)
                {
                    row.DefaultCellStyle.BackColor = Color.White;
                    row.DefaultCellStyle.ForeColor = Color.Black;
                }
                return;
            }

            foreach (DataGridViewRow row in dgvReport.Rows)
            {
                var item = row.DataBoundItem as BlacklistReportRow;
                if (item == null) continue;

                switch (item.Level)
                {
                    case 0:
                        row.DefaultCellStyle.BackColor = Color.LightGray;
                        row.DefaultCellStyle.ForeColor = Color.Black;
                        break;
                    case 1:
                        row.DefaultCellStyle.BackColor = Color.LightYellow;
                        row.DefaultCellStyle.ForeColor = Color.Black;
                        break;
                    case 2:
                        row.DefaultCellStyle.BackColor = Color.Orange;
                        row.DefaultCellStyle.ForeColor = Color.Black;
                        break;
                    case 3:
                        row.DefaultCellStyle.BackColor = Color.OrangeRed;
                        row.DefaultCellStyle.ForeColor = Color.White;
                        break;
                    default:
                        row.DefaultCellStyle.BackColor = Color.DarkRed;
                        row.DefaultCellStyle.ForeColor = Color.White;
                        break;
                }
            }
        }

        private void BtnRaporla_Click(object sender, EventArgs e)
        {
            LoadReport();
        }

        private void BtnAra_Click(object sender, EventArgs e)
        {
            var term = txtAra.Text?.Trim();
            if (string.IsNullOrWhiteSpace(term))
            {
                LoadReport();
                return;
            }

            try
            {
                var startDate = dtpBaslangic.Value.Date.Add(dtpBaslangicTime.Value.TimeOfDay);
                var endDate = dtpBitis.Value.Date.Add(dtpBitisTime.Value.TimeOfDay);

                var filter = @" AND (
                    al.PlateNumber LIKE @Search
                    OR ISNULL(b.OwnerName, ISNULL(p.OwnerName, '')) LIKE @Search
                    OR ISNULL(b.OwnerSurname, ISNULL(p.OwnerSurname, '')) LIKE @Search
                    OR ISNULL(b.Reason, '') LIKE @Search
                    OR ISNULL(c.Location, '') LIKE @Search
                )";

                var query = BuildReportQuery(filter);
                var parameters = new[]
                {
                    new SqlParameter("@Start", startDate),
                    new SqlParameter("@End", endDate),
                    new SqlParameter("@Search", $"%{term}%")
                };

                var dt = _db.ExecuteQuery(query, parameters);
                var list = ConvertToList(dt);

                dgvReport.DataSource = list;
                lblKayitSayisi.Text = $"Kayıt Sayısı : {list.Count}";

                ApplyRowColors();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Arama hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDisariAktar_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgvReport.DataSource == null || !(dgvReport.DataSource is List<BlacklistReportRow> list) || list.Count == 0)
                {
                    MessageBox.Show("Dışa aktaracak veri yok", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (var saveDialog = new SaveFileDialog
                {
                    Title = "Raporu Kaydet",
                    Filter = "Excel Dosyası|*.xlsx|PDF Dosyası|*.pdf",
                    DefaultExt = "xlsx"
                })
                {
                    if (saveDialog.ShowDialog() != DialogResult.OK)
                        return;

                    var headers = new List<string>
                    {
                        "Plaka", "Adı", "Soyadı", "Sebep", "Senaryo", "Tarih Saat",
                        "Geçiş Noktası", "Giriş/Çıkış", "Ses Çaldı", "Düzey", "Kamera ID"
                    };

                    var rows = new List<IList<string>>();
                    foreach (var item in list)
                    {
                        rows.Add(new List<string>
                        {
                            item.PlateNumber,
                            item.OwnerName,
                            item.OwnerSurname,
                            item.Reason,
                            item.Scenario,
                            item.EventTimeText,
                            item.Location,
                            item.EventType,
                            item.SoundPlayed,
                            item.Level.ToString(),
                            item.CameraId.ToString()
                        });
                    }

                    var ext = Path.GetExtension(saveDialog.FileName)?.ToLowerInvariant();
                    if (ext == ".pdf")
                        PdfReportExporter.ExportTable(saveDialog.FileName, "Kara Liste Araç Hareket Raporu", headers, rows);
                    else
                        ExcelReportExporter.ExportTable(saveDialog.FileName, "Rapor", "Kara Liste Araç Hareket Raporu", headers, rows);

                    MessageBox.Show($"Rapor başarıyla dışa aktarıldı:\n{saveDialog.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dışa aktarma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnYazdir_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Yazdırma işlemi henüz uygulanmadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private class BlacklistReportRow
        {
            public string PlateNumber { get; set; }
            public string OwnerName { get; set; }
            public string OwnerSurname { get; set; }
            public string Reason { get; set; }
            public string Scenario { get; set; }
            public DateTime EventTime { get; set; }
            public string EventTimeText { get; set; }
            public string Location { get; set; }
            public string EventType { get; set; }
            public string SoundPlayed { get; set; }
            public int Level { get; set; }
            public int CameraId { get; set; }
            public string PlateImagePath { get; set; }
        }
    }
}
