using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.UI.Utils;

namespace AlphaPTS.UI.Forms
{
    public partial class SubscriberRegistrationReportForm : Form
    {
        private readonly DatabaseHelper _db;

        private Label lblKayitSayisi;
        private DateTimePicker dtpBaslangic;
        private DateTimePicker dtpBitis;
        private CheckBox chkFilterleriTemizle;
        private Button btnRaporla;
        private Button btnDisariAktar;
        private Button btnYazdir;
        private TextBox txtAra;
        private Button btnAra;
        private DataGridView dgvReport;

        public SubscriberRegistrationReportForm(DatabaseHelper db)
        {
            InitializeComponent();
            _db = db;
            InitializeComponentCustom();
            LoadReport();
        }

        private void InitializeComponentCustom()
        {
            Text = "Abone Kayıt ve Hareketsiz Araçları Görüntüleme İşlemleri";
            Size = new Size(1600, 900);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = Color.White;

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                RowCount = 3,
                ColumnCount = 1,
                AutoSize = false
            };
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 90f));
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

            var bold12 = new Font("Segoe UI", 11f, FontStyle.Bold);

            // Sol panel - Tarih seçimi
            var datePanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.White
            };

            // Başlangıç satırı
            var row1 = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, Margin = new Padding(0, 0, 0, 5) };
            var lblBaslangic = new Label { Text = "Başlangıç Tarihi :", Font = bold12, AutoSize = false, Width = 130, Margin = new Padding(0, 6, 5, 0) };
            dtpBaslangic = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy",
                Font = bold12,
                Width = 130
            };
            dtpBaslangic.Value = DateTime.Today.AddDays(-30);
            var dtpBaslangicTime = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm:ss",
                Font = bold12,
                Width = 95,
                ShowUpDown = true
            };
            dtpBaslangicTime.Value = DateTime.Today;
            row1.Controls.Add(lblBaslangic);
            row1.Controls.Add(dtpBaslangic);
            row1.Controls.Add(dtpBaslangicTime);

            // Bitiş satırı
            var row2 = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true };
            var lblBitis = new Label { Text = "Bitiş Tarihi :", Font = bold12, AutoSize = false, Width = 130, Margin = new Padding(0, 6, 5, 0) };
            dtpBitis = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy",
                Font = bold12,
                Width = 130
            };
            dtpBitis.Value = DateTime.Today;
            var dtpBitisTime = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm:ss",
                Font = bold12,
                Width = 95,
                ShowUpDown = true
            };
            dtpBitisTime.Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);
            row2.Controls.Add(lblBitis);
            row2.Controls.Add(dtpBitis);
            row2.Controls.Add(dtpBitisTime);

            datePanel.Controls.Add(row1);
            datePanel.Controls.Add(row2);

            filterLayout.Controls.Add(datePanel);

            // Orta panel - Butonlar
            var buttonPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(30, 15, 30, 0)
            };

            btnRaporla = CreateButton("Raporla", 85);
            btnDisariAktar = CreateButton("Dışa Aktar", 95);
            btnYazdir = CreateButton("Yazdır", 75);

            btnRaporla.Click += BtnRaporla_Click;
            btnDisariAktar.Click += BtnDisariAktar_Click;
            btnYazdir.Click += BtnYazdir_Click;

            buttonPanel.Controls.Add(btnRaporla);
            buttonPanel.Controls.Add(btnDisariAktar);
            buttonPanel.Controls.Add(btnYazdir);

            filterLayout.Controls.Add(buttonPanel);

            // Sağ panel - Kayıt sayısı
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
                Font = bold12,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0)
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

            rightPanel.Controls.Add(lblKayitSayisi);
            rightPanel.Controls.Add(chkFilterleriTemizle);

            filterLayout.Controls.Add(rightPanel);

            headerPanel.Controls.Add(filterLayout);

            // ========== SEARCH PANEL ==========
            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(10, 5, 10, 5),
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

            // ========== DATA GRID ==========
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
                new DataGridViewTextBoxColumn { HeaderText = "Plaka", DataPropertyName = "PlateNumber", FillWeight = 80, MinimumWidth = 80, Name = "PlateNumberColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Adı", DataPropertyName = "OwnerName", FillWeight = 90, MinimumWidth = 80, Name = "OwnerNameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Soyadı", DataPropertyName = "OwnerSurname", FillWeight = 90, MinimumWidth = 80, Name = "OwnerSurnameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Gsm", DataPropertyName = "OwnerPhone", FillWeight = 100, MinimumWidth = 90, Name = "OwnerPhoneColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Marka", DataPropertyName = "VehicleBrand", FillWeight = 80, MinimumWidth = 70, Name = "VehicleBrandColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Model", DataPropertyName = "VehicleModel", FillWeight = 80, MinimumWidth = 70, Name = "VehicleModelColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Renk", DataPropertyName = "VehicleColor", FillWeight = 70, MinimumWidth = 60, Name = "VehicleColorColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Grup Adı", DataPropertyName = "GroupName", FillWeight = 90, MinimumWidth = 80, Name = "GroupNameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Blok", DataPropertyName = "BlockName", FillWeight = 60, MinimumWidth = 50, Name = "BlockColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Daire", DataPropertyName = "ApartmentNumber", FillWeight = 60, MinimumWidth = 50, Name = "ApartmentColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Cinsiyet", DataPropertyName = "Gender", FillWeight = 70, MinimumWidth = 60, Name = "GenderColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Bilgi", DataPropertyName = "Notes", FillWeight = 100, MinimumWidth = 80, Name = "NotesColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Kayıt Eden", DataPropertyName = "CreatedByName", FillWeight = 90, MinimumWidth = 80, Name = "CreatedByColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Tarih Saat", DataPropertyName = "CreatedDateText", FillWeight = 120, MinimumWidth = 110, Name = "CreatedDateColumn" }
            );

            dgvReport.CellFormatting += DgvReport_CellFormatting;

            // Add to main panel
            mainPanel.Controls.Add(headerPanel, 0, 0);
            mainPanel.Controls.Add(searchPanel, 0, 1);
            mainPanel.Controls.Add(dgvReport, 0, 2);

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

        private void DgvReport_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value == null)
                    return;

                var colName = dgvReport.Columns[e.ColumnIndex]?.Name;

                if (string.Equals(colName, "VehicleBrandColumn", StringComparison.OrdinalIgnoreCase))
                {
                    e.Value = VehicleLocalizationHelper.TranslateVehicleType(e.Value.ToString());
                    e.FormattingApplied = true;
                }
                else if (string.Equals(colName, "VehicleColorColumn", StringComparison.OrdinalIgnoreCase))
                {
                    e.Value = VehicleLocalizationHelper.TranslateColor(e.Value.ToString());
                    e.FormattingApplied = true;
                }
            }
            catch (Exception)
            {
                // Formatlama hatası - varsayılan değer kullanılır
            }
        }

        private void LoadReport()
        {
            try
            {
                var startDate = dtpBaslangic.Value.Date;
                var endDate = dtpBitis.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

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
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Rapor yükleme veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.LoadReport] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Rapor yükleme işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.LoadReport] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Rapor yüklenirken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.LoadReport] Exception: {ex}");
            }
        }

        private string BuildReportQuery(string additionalFilter = "")
        {
            return $@"
                SELECT 
                    p.Plaka AS PlateNumber,
                    ISNULL(p.Adi, '') AS OwnerName,
                    ISNULL(p.Soyadi, '') AS OwnerSurname,
                    ISNULL(p.Gsm, '') AS OwnerPhone,
                    ISNULL(p.Marka, '') AS VehicleBrand,
                    ISNULL(p.Model, '') AS VehicleModel,
                    ISNULL(p.Renk, '') AS VehicleColor,
                    ISNULL(tg.Adi, '') AS GroupName,
                    ISNULL(p.Blok, '') AS BlockName,
                    ISNULL(p.Daire, '') AS ApartmentNumber,
                    ISNULL(p.Cinsiyet, '') AS Gender,
                    ISNULL(p.Bilgi, '') AS Notes,
                    'Sistem' AS CreatedByName,
                    p.Tarihsaat AS CreatedDate
                FROM TabloAbone p
                OUTER APPLY (
                    SELECT TOP 1 tg.Adi
                    FROM TabloplakaGecisGruplari ptg
                    INNER JOIN TabloGecisGruplari tg ON ptg.GrupID = tg.ID
                    WHERE ptg.PlakaID = p.ID
                    ORDER BY ptg.ID DESC
                ) tg
                WHERE p.Tarihsaat BETWEEN @Start AND @End
                  {additionalFilter}
                ORDER BY p.Tarihsaat DESC";
        }

        private List<SubscriberRegistrationRow> ConvertToList(DataTable dt)
        {
            var list = new List<SubscriberRegistrationRow>();

            foreach (DataRow row in dt.Rows)
            {
                var createdDate = row["CreatedDate"] != DBNull.Value
                    ? (DateTime)row["CreatedDate"]
                    : DateTime.MinValue;

                list.Add(new SubscriberRegistrationRow
                {
                    PlateNumber = row["PlateNumber"]?.ToString() ?? "",
                    OwnerName = row["OwnerName"]?.ToString() ?? "",
                    OwnerSurname = row["OwnerSurname"]?.ToString() ?? "",
                    OwnerPhone = row["OwnerPhone"]?.ToString() ?? "",
                    VehicleBrand = row["VehicleBrand"]?.ToString() ?? "",
                    VehicleModel = row["VehicleModel"]?.ToString() ?? "",
                    VehicleColor = row["VehicleColor"]?.ToString() ?? "",
                    GroupName = row["GroupName"]?.ToString() ?? "",
                    BlockName = row["BlockName"]?.ToString() ?? "",
                    ApartmentNumber = row["ApartmentNumber"]?.ToString() ?? "",
                    Gender = row["Gender"]?.ToString() ?? "",
                    Notes = row["Notes"]?.ToString() ?? "",
                    CreatedByName = row["CreatedByName"]?.ToString() ?? "Sistem",
                    CreatedDate = createdDate,
                    CreatedDateText = createdDate != DateTime.MinValue
                        ? createdDate.ToString("dd.MM.yyyy HH:mm:ss")
                        : ""
                });
            }

            return list;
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
                var startDate = dtpBaslangic.Value.Date;
                var endDate = dtpBitis.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

                var filter = @" AND (
                    p.PlateNumber LIKE @Search
                    OR ISNULL(p.OwnerName, '') LIKE @Search
                    OR ISNULL(p.OwnerResidentName, '') LIKE @Search
                    OR ISNULL(p.OwnerPhone, '') LIKE @Search
                    OR ISNULL(p.VehicleBrand, '') LIKE @Search
                    OR ISNULL(p.VehicleModel, '') LIKE @Search
                    OR ISNULL(p.VehicleColor, '') LIKE @Search
                    OR ISNULL(p.Notes, '') LIKE @Search
                    OR ISNULL(u.Username, '') LIKE @Search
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
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Arama veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.BtnAra_Click] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Arama işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.BtnAra_Click] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Arama hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.BtnAra_Click] Exception: {ex}");
            }
        }

        private void BtnDisariAktar_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgvReport.DataSource == null || !(dgvReport.DataSource is List<SubscriberRegistrationRow> list) || list.Count == 0)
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
                        "Plaka", "Adı", "Soyadı", "GSM", "Marka", "Model", "Renk",
                        "Grup Adı", "Blok", "Daire", "Cinsiyet", "Bilgi", "Kayıt Eden", "Tarih Saat"
                    };

                    var rows = new List<IList<string>>();
                    foreach (var item in list)
                    {
                        rows.Add(new List<string>
                        {
                            item.PlateNumber,
                            item.OwnerName,
                            item.OwnerSurname,
                            item.OwnerPhone,
                            VehicleLocalizationHelper.TranslateVehicleType(item.VehicleBrand),
                            item.VehicleModel,
                            VehicleLocalizationHelper.TranslateColor(item.VehicleColor),
                            item.GroupName,
                            item.BlockName,
                            item.ApartmentNumber,
                            item.Gender,
                            item.Notes,
                            item.CreatedByName,
                            item.CreatedDateText
                        });
                    }

                    var ext = Path.GetExtension(saveDialog.FileName)?.ToLowerInvariant();
                    if (ext == ".pdf")
                        PdfReportExporter.ExportTable(saveDialog.FileName, "Abone Kayıt Raporu", headers, rows);
                    else
                        ExcelReportExporter.ExportTable(saveDialog.FileName, "Rapor", "Abone Kayıt Raporu", headers, rows);

                    MessageBox.Show($"Rapor başarıyla dışa aktarıldı:\n{saveDialog.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (System.IO.DirectoryNotFoundException dirEx)
            {
                MessageBox.Show($"Dizin bulunamadı: {dirEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.BtnDisariAktar_Click] Dir Not Found: {dirEx}");
            }
            catch (System.IO.IOException ioEx)
            {
                MessageBox.Show($"Dosya yazma hatası: {ioEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.BtnDisariAktar_Click] IO Error: {ioEx}");
            }
            catch (UnauthorizedAccessException uaEx)
            {
                MessageBox.Show($"Erişim engellendi: {uaEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.BtnDisariAktar_Click] Unauthorized: {uaEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dışa aktarma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriberRegistrationReportForm.BtnDisariAktar_Click] Exception: {ex}");
            }
        }

        private void BtnYazdir_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Yazdırma işlemi henüz uygulanmadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private class SubscriberRegistrationRow
        {
            public string PlateNumber { get; set; }
            public string OwnerName { get; set; }
            public string OwnerSurname { get; set; }
            public string OwnerPhone { get; set; }
            public string VehicleBrand { get; set; }
            public string VehicleModel { get; set; }
            public string VehicleColor { get; set; }
            public string GroupName { get; set; }
            public string BlockName { get; set; }
            public string ApartmentNumber { get; set; }
            public string Gender { get; set; }
            public string Notes { get; set; }
            public string CreatedByName { get; set; }
            public DateTime CreatedDate { get; set; }
            public string CreatedDateText { get; set; }
        }
    }
}
