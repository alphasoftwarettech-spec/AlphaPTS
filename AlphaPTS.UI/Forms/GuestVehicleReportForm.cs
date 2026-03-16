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
using AlphaPTS.UI.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class GuestVehicleReportForm : Form
    {
        private readonly DatabaseHelper _db;
        private const string PlateImageColumnName = "PlateImagePath";

        private Label lblKayitSayisi;
        private DateTimePicker dtpBaslangic;
        private DateTimePicker dtpBitis;
        private CheckBox chkFilterleriTemizle;
        private CheckBox chkResimliRapor;
        private Button btnRaporla;
        private Button btnDisariAktar;
        private Button btnYazdir;
        private TextBox txtAra;
        private Button btnAra;
        private DataGridView dgvReport;
        private PictureBox picVehicle;
        private SplitContainer splitContainer;
        private RadioButton rbGirisTarihine;
        private RadioButton rbCikisTarihine;
        private RadioButton rbCikisYapmayan;
        private ComboBox cmbYon;  // ✅ Giriş/Çıkış filtresi

        public GuestVehicleReportForm(DatabaseHelper db)
        {
            InitializeComponent();
            _db = db;
            InitializeComponentCustom();
            dgvReport.SelectionChanged += DgvReport_SelectionChanged;

            this.Shown += (s, e) =>
            {
                splitContainer.SplitterDistance = splitContainer.Width / 2;

                if (dgvReport.Rows.Count > 0)
                {
                    dgvReport.ClearSelection();
                    dgvReport.Rows[0].Selected = true;
                }
            };

            // ✅ Otomatik arama: txtAra'ya metin yazıldığında/silindiğinde
            txtAra.TextChanged += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(txtAra.Text))
                {
                    LoadReport();
                }
                else if (string.IsNullOrWhiteSpace(txtAra.Text))
                {
                    // Boş yazıldığında da yükleme yap (normal listeyi göster)
                    LoadReport();
                }
            };

            LoadReport();
        }

        private void InitializeComponentCustom()
        {
            Text = "Misafir Araç Hareket Raporlama Formu";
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
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 140f));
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

            // Sol panel - Filtre seçenekleri
            var filterPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.White
            };

            var lblTitle = new Label
            {
                Text = "📋 Misafir Araç Geçiş Raporu",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 5)
            };

            rbGirisTarihine = new RadioButton { Text = "Giriş Tarihine Göre Ara", Font = bold10, AutoSize = true, Checked = true, ForeColor = Color.Blue, Appearance = Appearance.Normal };
            rbCikisTarihine = new RadioButton { Text = "Çıkış Tarihine Göre Ara", Font = bold10, AutoSize = true, ForeColor = Color.Blue, Appearance = Appearance.Normal };
            rbCikisYapmayan = new RadioButton { Text = "Çıkış Yapmayan Misafirler", Font = bold10, AutoSize = true, ForeColor = Color.Blue, Appearance = Appearance.Normal };

            filterPanel.Controls.Add(lblTitle);
            filterPanel.Controls.Add(rbGirisTarihine);
            filterPanel.Controls.Add(rbCikisTarihine);
            filterPanel.Controls.Add(rbCikisYapmayan);

            filterLayout.Controls.Add(filterPanel);

            // Tarih paneli
            var datePanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = Color.White,
                Margin = new Padding(30, 0, 0, 0)
            };

            var row1 = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, Margin = new Padding(0, 0, 0, 5) };
            var lblBaslangic = new Label { Text = "Başlangıç Tarihi :", Font = bold11, AutoSize = false, Width = 130, Margin = new Padding(0, 6, 5, 0) };
            dtpBaslangic = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy",
                Font = bold11,
                Width = 130
            };
            dtpBaslangic.Value = DateTime.Today.AddDays(-30);
            row1.Controls.Add(lblBaslangic);
            row1.Controls.Add(dtpBaslangic);

            var row2 = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true };
            var lblBitis = new Label { Text = "Bitiş Tarihi :", Font = bold11, AutoSize = false, Width = 130, Margin = new Padding(0, 6, 5, 0) };
            dtpBitis = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy",
                Font = bold11,
                Width = 130
            };
            dtpBitis.Value = DateTime.Today;
            row2.Controls.Add(lblBitis);
            row2.Controls.Add(dtpBitis);

            datePanel.Controls.Add(row1);
            datePanel.Controls.Add(row2);

            // ✅ Giriş/Çıkış filtresi
            var row3 = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, Margin = new Padding(0, 5, 0, 0) };
            var lblYon = new Label { Text = "Giriş/Çıkış :", Font = bold11, AutoSize = false, Width = 130, Margin = new Padding(0, 6, 5, 0) };
            cmbYon = new ComboBox
            {
                Font = bold11,
                Width = 130,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbYon.Items.AddRange(new[] { "▶ Tümü", "🟢 Giriş", "🔴 Çıkış" });
            cmbYon.SelectedIndex = 0;
            cmbYon.SelectedIndexChanged += (s, e) => { if (dgvReport.Rows.Count > 0) LoadReport(); };
            row3.Controls.Add(lblYon);
            row3.Controls.Add(cmbYon);
            datePanel.Controls.Add(row3);

            filterLayout.Controls.Add(datePanel);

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
                    cmbYon.SelectedIndex = 0;  // Tümü
                    LoadReport();
                }
            };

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
                new DataGridViewTextBoxColumn { HeaderText = "Plaka", DataPropertyName = "PlateNumber", FillWeight = 80, MinimumWidth = 80, Name = "PlateNumberColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Adı", DataPropertyName = "GuestName", FillWeight = 80, MinimumWidth = 70, Name = "GuestNameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Soyadı", DataPropertyName = "GuestSurname", FillWeight = 80, MinimumWidth = 70, Name = "GuestSurnameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Geçiş Tipi", DataPropertyName = "PassType", FillWeight = 70, MinimumWidth = 60, Name = "PassTypeColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "TC Kimlik", DataPropertyName = "TcNo", FillWeight = 90, MinimumWidth = 80, Name = "TcNoColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Bilgi", DataPropertyName = "Notes", FillWeight = 80, MinimumWidth = 70, Name = "NotesColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Renk", DataPropertyName = "VehicleColor", FillWeight = 60, MinimumWidth = 50, Name = "ColorColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Giriş/Çıkış", DataPropertyName = "EventType", FillWeight = 70, MinimumWidth = 60, Name = "EventTypeColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Tarih Saat", DataPropertyName = "EventTimeText", FillWeight = 110, MinimumWidth = 100, Name = "EventTimeColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Çıkış Saati", DataPropertyName = "ExitTimeText", FillWeight = 110, MinimumWidth = 100, Name = "ExitTimeColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Gelinen Adı", DataPropertyName = "VisitedName", FillWeight = 80, MinimumWidth = 70, Name = "VisitedNameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Gelinen Soyadı", DataPropertyName = "VisitedSurname", FillWeight = 80, MinimumWidth = 70, Name = "VisitedSurnameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Gelinen Blok", DataPropertyName = "VisitedBlock", FillWeight = 60, MinimumWidth = 50, Name = "VisitedBlockColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Gelinen Daire", DataPropertyName = "VisitedApartment", FillWeight = 60, MinimumWidth = 50, Name = "VisitedApartmentColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Bariyer", DataPropertyName = "BarrierStatus", FillWeight = 60, MinimumWidth = 50, Name = "BarrierColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Kayıt Yapan", DataPropertyName = "CreatedBy", FillWeight = 80, MinimumWidth = 70, Name = "CreatedByColumn" },
                new DataGridViewTextBoxColumn { HeaderText = PlateImageColumnName, DataPropertyName = PlateImageColumnName, Name = PlateImageColumnName, Visible = false }
            );

            splitContainer.Panel1.Controls.Add(dgvReport);

            // Right - PictureBox
            picVehicle = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.FixedSingle
            };

            splitContainer.Panel2.Controls.Add(picVehicle);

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

        private void DgvReport_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvReport.SelectedRows.Count == 0)
            {
                picVehicle.Image = null;
                return;
            }

            try
            {
                var row = dgvReport.SelectedRows[0];
                string imagePath = null;

                if (row.Cells[PlateImageColumnName]?.Value != null)
                    imagePath = row.Cells[PlateImageColumnName].Value.ToString();

                if (!string.IsNullOrEmpty(imagePath))
                {
                    var resolvedPath = ImagePathHelper.ResolveExistingPath(imagePath);
                    if (!string.IsNullOrEmpty(resolvedPath))
                    {
                        // Load image asynchronously to avoid UI blocking
                        _ = ImageLoadingService.LoadImageAsync(picVehicle, resolvedPath);
                    }
                    else
                    {
                        picVehicle.Image = null;
                    }
                }
                else
                {
                    picVehicle.Image = null;
                }
            }
            catch (System.IO.FileNotFoundException fileEx)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.DgvReport_SelectionChanged] File Not Found: {fileEx.Message}");
            }
            catch (System.IO.IOException ioEx)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.DgvReport_SelectionChanged] IO Error: {ioEx.Message}");
            }
            catch (ArgumentException argEx)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.DgvReport_SelectionChanged] Argument Error: {argEx.Message}");
            }
            catch (Exception ex)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.DgvReport_SelectionChanged] Exception: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.LoadReport] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Rapor yükleme işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.LoadReport] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Rapor yüklenirken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.LoadReport] Exception: {ex}");
            }
        }

        private string BuildReportQuery(string additionalFilter = "")
        {
            string dateFilter;
            if (rbCikisTarihine.Checked)
                dateFilter = "gv.CikisSaati BETWEEN @Start AND @End";
            else if (rbCikisYapmayan.Checked)
                dateFilter = "gv.CikisSaati IS NULL";
            else
                dateFilter = "gv.GirisTarihSaat BETWEEN @Start AND @End";

            // ✅ Giriş/Çıkış filtresi
            string yonFilter = "";
            if (cmbYon != null && cmbYon.SelectedIndex > 0)
            {
                if (cmbYon.SelectedIndex == 1)
                    yonFilter = "AND gv.CikisSaati IS NULL";  // Giriş: çıkış yapılmamış
                else if (cmbYon.SelectedIndex == 2)
                    yonFilter = "AND gv.CikisSaati IS NOT NULL";  // Çıkış: çıkış yapılmış
            }

            return $@"
                SELECT TOP 500
                    gv.Plaka AS PlateNumber,
                    ISNULL(gv.MisafirAdi, '') AS GuestName,
                    ISNULL(gv.MisafirSoyadi, '') AS GuestSurname,
                    ISNULL(gv.GecisTipi, '') AS PassType,
                    ISNULL(gv.TcNo, '') AS TcNo,
                    ISNULL(gv.Notlar, '') AS Notes,
                    ISNULL(gv.AracRengi, '') AS VehicleColor,
                    CASE WHEN gv.CikisSaati IS NULL THEN N'Giriş' ELSE N'Çıkış' END AS EventType,
                    gv.GirisTarihSaat AS EntryTime,
                    gv.CikisSaati AS ExitTime,
                    ISNULL(gv.SakinAdi, '') AS VisitedName,
                    ISNULL(gv.SakinSoyadi, '') AS VisitedSurname,
                    ISNULL(gv.Blok, '') AS VisitedBlock,
                    ISNULL(gv.Daire, '') AS VisitedApartment,
                    CASE WHEN gv.BariyerAcildi = 1 THEN N'Açıldı' ELSE N'-' END AS BarrierStatus,
                    'Sistem' AS CreatedBy,
                    ISNULL(gv.PlakaResimYolu, '') AS PlateImagePath
                FROM TabloMisafirAraclar gv
                WHERE {dateFilter}
                  {yonFilter}
                  {additionalFilter}
                ORDER BY gv.GirisTarihSaat DESC";
        }

        private List<GuestVehicleReportRow> ConvertToList(DataTable dt)
        {
            var list = new List<GuestVehicleReportRow>();

            foreach (DataRow row in dt.Rows)
            {
                var entryTime = row["EntryTime"] != DBNull.Value ? (DateTime)row["EntryTime"] : DateTime.MinValue;
                var exitTime = row["ExitTime"] != DBNull.Value ? (DateTime?)row["ExitTime"] : null;

                list.Add(new GuestVehicleReportRow
                {
                    PlateNumber = row["PlateNumber"]?.ToString() ?? "",
                    GuestName = row["GuestName"]?.ToString() ?? "",
                    GuestSurname = row["GuestSurname"]?.ToString() ?? "",
                    PassType = row["PassType"]?.ToString() ?? "",
                    TcNo = row["TcNo"]?.ToString() ?? "",
                    Notes = row["Notes"]?.ToString() ?? "",
                    VehicleColor = row["VehicleColor"]?.ToString() ?? "",
                    EventType = row["EventType"]?.ToString() ?? "",
                    EntryTime = entryTime,
                    ExitTime = exitTime,
                    EventTimeText = entryTime != DateTime.MinValue ? entryTime.ToString("dd.MM.yyyy HH:mm:ss") : "",
                    ExitTimeText = exitTime.HasValue ? exitTime.Value.ToString("dd.MM.yyyy HH:mm:ss") : "-",
                    VisitedName = row["VisitedName"]?.ToString() ?? "",
                    VisitedSurname = row["VisitedSurname"]?.ToString() ?? "",
                    VisitedBlock = row["VisitedBlock"]?.ToString() ?? "",
                    VisitedApartment = row["VisitedApartment"]?.ToString() ?? "",
                    BarrierStatus = row["BarrierStatus"]?.ToString() ?? "",
                    CreatedBy = row["CreatedBy"]?.ToString() ?? "",
                    PlateImagePath = row["PlateImagePath"]?.ToString() ?? ""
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
                    gv.PlateNumber LIKE @Search
                    OR ISNULL(gv.GuestName, '') LIKE @Search
                    OR ISNULL(gv.GuestSurname, '') LIKE @Search
                    OR ISNULL(gv.TcNo, '') LIKE @Search
                    OR ISNULL(gv.Notes, '') LIKE @Search
                    OR ISNULL(gv.VisitedName, '') LIKE @Search
                    OR ISNULL(gv.VisitedSurname, '') LIKE @Search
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
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnAra_Click] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Arama işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnAra_Click] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Arama hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnAra_Click] Exception: {ex}");
            }
        }

        private void BtnDisariAktar_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgvReport.DataSource == null || !(dgvReport.DataSource is List<GuestVehicleReportRow> list) || list.Count == 0)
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
                        "Plaka", "Adı", "Soyadı", "Geçiş Tipi", "TC Kimlik", "Bilgi", "Renk",
                        "Giriş/Çıkış", "Tarih Saat", "Çıkış Saati", "Gelinen Adı", "Gelinen Soyadı",
                        "Gelinen Blok", "Gelinen Daire", "Bariyer", "Kayıt Yapan"
                    };

                    var rows = new List<IList<string>>();
                    foreach (var item in list)
                    {
                        rows.Add(new List<string>
                        {
                            item.PlateNumber,
                            item.GuestName,
                            item.GuestSurname,
                            item.PassType,
                            item.TcNo,
                            item.Notes,
                            item.VehicleColor,
                            item.EventType,
                            item.EventTimeText,
                            item.ExitTimeText,
                            item.VisitedName,
                            item.VisitedSurname,
                            item.VisitedBlock,
                            item.VisitedApartment,
                            item.BarrierStatus,
                            item.CreatedBy
                        });
                    }

                    var ext = Path.GetExtension(saveDialog.FileName)?.ToLowerInvariant();
                    if (ext == ".pdf")
                        PdfReportExporter.ExportTable(saveDialog.FileName, "Misafir Araç Geçiş Raporu", headers, rows);
                    else
                        ExcelReportExporter.ExportTable(saveDialog.FileName, "Rapor", "Misafir Araç Geçiş Raporu", headers, rows);

                    MessageBox.Show($"Rapor başarıyla dışa aktarıldı:\n{saveDialog.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (System.IO.DirectoryNotFoundException dirEx)
            {
                MessageBox.Show($"Dizin bulunamadı: {dirEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnDisariAktar_Click] Dir Not Found: {dirEx}");
            }
            catch (System.IO.IOException ioEx)
            {
                MessageBox.Show($"Dosya yazma hatası: {ioEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnDisariAktar_Click] IO Error: {ioEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dışa aktarma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnDisariAktar_Click] Exception: {ex}");
            }
        }

        private void BtnYazdir_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Yazdırma işlemi henüz uygulanmadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnCikisYap_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgvReport.SelectedRows.Count == 0)
                {
                    MessageBox.Show("Lütfen çıkış yapmak için bir kayıt seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var selectedRow = dgvReport.SelectedRows[0].DataBoundItem as GuestVehicleReportRow;
                if (selectedRow == null)
                {
                    MessageBox.Show("Seçilen kayıt okunamadı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (selectedRow.ExitTime.HasValue)
                {
                    MessageBox.Show($"Bu araç zaten çıkış yapmış.\nÇıkış Zamanı: {selectedRow.ExitTimeText}", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var result = MessageBox.Show(
                    $"'{selectedRow.PlateNumber}' plakalı aracın çıkışı kaydedilsin mi?\n\nMisafir: {selectedRow.GuestName} {selectedRow.GuestSurname}\nGiriş: {selectedRow.EventTimeText}",
                    "Çıkış Onayı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes)
                    return;

                var updateQuery = @"
                    UPDATE TabloMisafirAraclar
                    SET CikisSaati = @ExitTime 
                    WHERE Plaka = @PlateNumber 
                      AND GirisTarihSaat = @EntryTime 
                      AND CikisSaati IS NULL";

                var parameters = new[]
                {
                    new SqlParameter("@ExitTime", DateTime.Now),
                    new SqlParameter("@PlateNumber", selectedRow.PlateNumber),
                    new SqlParameter("@EntryTime", selectedRow.EntryTime)
                };

                _db.ExecuteNonQuery(updateQuery, parameters);

                MessageBox.Show($"'{selectedRow.PlateNumber}' plakalı aracın çıkışı başarıyla kaydedildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadReport();
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Çıkış kaydı veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnCikisYap_Click] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Çıkış kaydı işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnCikisYap_Click] InvalidOp: {opEx}");
            }
            catch (ArgumentException argEx)
            {
                MessageBox.Show($"Çıkış kaydı parametre hatası: {argEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnCikisYap_Click] Argument Error: {argEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Çıkış kaydı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[GuestVehicleReportForm.BtnCikisYap_Click] Exception: {ex}");
            }
        }

        private class GuestVehicleReportRow
        {
            public string PlateNumber { get; set; }
            public string GuestName { get; set; }
            public string GuestSurname { get; set; }
            public string PassType { get; set; }
            public string TcNo { get; set; }
            public string Notes { get; set; }
            public string VehicleColor { get; set; }
            public string EventType { get; set; }
            public DateTime EntryTime { get; set; }
            public DateTime? ExitTime { get; set; }
            public string EventTimeText { get; set; }
            public string ExitTimeText { get; set; }
            public string VisitedName { get; set; }
            public string VisitedSurname { get; set; }
            public string VisitedBlock { get; set; }
            public string VisitedApartment { get; set; }
            public string BarrierStatus { get; set; }
            public string CreatedBy { get; set; }
            public string PlateImagePath { get; set; }
        }
    }
}

