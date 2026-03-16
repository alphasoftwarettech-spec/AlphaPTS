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
    public partial class SubscriptionTransitReportForm : Form
    {
        private readonly DatabaseHelper _db;
        private const string PlateImageColumnName = "PlateImagePath";

        private Label lblKayitSayisi;
        private DateTimePicker dtpBaslangic;
        private DateTimePicker dtpBitis;
        private DateTimePicker dtpBaslangicTime;
        private DateTimePicker dtpBitisTime;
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
        private ComboBox cmbYon;  // ✅ Giriş/Çıkış filtresi

        public SubscriptionTransitReportForm(DatabaseHelper db)
        {
            InitializeComponent();
            _db = db;
            InitializeComponentCustom();
            dgvReport.CellFormatting += DgvReport_CellFormatting;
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
            }
            catch (System.IO.IOException ioEx)
            {
                picVehicle.Image = null;
            }
            catch (ArgumentException argEx)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.DgvReport_SelectionChanged] Argument Error: {argEx.Message}");
            }
            catch (Exception ex)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.DgvReport_SelectionChanged] Exception: {ex.Message}");
            }
        }

        private void DgvReport_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0)
                    return;

                var colName = dgvReport.Columns[e.ColumnIndex]?.Name;
                if (string.IsNullOrWhiteSpace(colName) || e.Value == null)
                    return;

                if (string.Equals(colName, "VehicleTypeColumn", StringComparison.OrdinalIgnoreCase))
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
            catch (ArgumentException argEx)
            {
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.DgvReport_CellFormatting] Argument Error: {argEx.Message}");
            }
            catch (InvalidOperationException invOpEx)
            {
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.DgvReport_CellFormatting] InvalidOp: {invOpEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.DgvReport_CellFormatting] Unexpected Error: {ex.Message}");
            }
        }

        private void InitializeComponentCustom()
        {
            Text = "Abone Araç Hareket Raporu";
            Size = new Size(1400, 800);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;

            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                RowCount = 2,
                ColumnCount = 1,
                AutoSize = false
            };
            mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = Color.White,
                Height = 185,
                Padding = new Padding(5)
            };

            var bold11 = new Font("Segoe UI", 11f, FontStyle.Bold);
            var regular11 = new Font("Segoe UI", 11f);

            int y1 = 8;
            int y2 = 35;
            int y3 = 75;
            int y4 = 150;

            // === BAŞLIK ===
            var titleLabel = new Label
            {
                Text = "Abone Geçiş Raporlama İşlemleri",
                Font = bold11,
                AutoSize = true,
                Location = new Point(10, y1)
            };

            // === 1. SATIR: Başlangıç Tarihi + Butonlar + Status ===
            var lblBaslangic = new Label { Text = "Başlangıç Tarihi :", Font = bold11, AutoSize = true, Location = new Point(10, y2 + 6) };
            dtpBaslangic = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Font = bold11,
                Width = 120,
                Location = new Point(185, y2)
            };
            dtpBaslangic.Value = DateTime.Today;

            dtpBaslangicTime = new DateTimePicker
            {
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true,
                Font = bold11,
                Width = 95,
                Location = new Point(310, y2)
            };
            dtpBaslangicTime.Value = DateTime.Today;

            btnRaporla = new Button
            {
                Text = "Raporla",
                Height = 32,
                Width = 110,
                BackColor = Color.WhiteSmoke,
                Font = bold11,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(430, y2),
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnRaporla.FlatAppearance.BorderColor = Color.LightGray;
            btnRaporla.Click += BtnRaporla_Click;

            btnDisariAktar = new Button
            {
                Text = "Dışa Aktar",
                Height = 32,
                Width = 110,
                BackColor = Color.WhiteSmoke,
                Font = bold11,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(550, y2),
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnDisariAktar.FlatAppearance.BorderColor = Color.LightGray;
            btnDisariAktar.Click += BtnDisariAktar_Click;

            btnYazdir = new Button
            {
                Text = "Yazdır",
                Height = 32,
                Width = 100,
                BackColor = Color.WhiteSmoke,
                Font = bold11,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(670, y2),
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnYazdir.FlatAppearance.BorderColor = Color.LightGray;
            btnYazdir.Click += BtnYazdir_Click;

            lblKayitSayisi = new Label
            {
                Text = "Kayıt Sayısı :  0",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 120, 215),
                AutoSize = true,
                Location = new Point(960, y2)
            };
            chkFilterleriTemizle = new CheckBox
            {
                Text = "Filtreleri Temizle",
                Font = bold11,
                AutoSize = true,
                Location = new Point(960, y2 + 24)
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
                Font = bold11,
                AutoSize = true,
                Checked = true,
                Location = new Point(960, y2 + 48)
            };

            // === 2. SATIR: Bitiş Tarihi ===
            var lblBitis = new Label { Text = "Bitiş Tarihi          :", Font = bold11, AutoSize = true, Location = new Point(10, y3 + 6) };
            dtpBitis = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Font = bold11,
                Width = 120,
                Location = new Point(185, y3)
            };
            dtpBitis.Value = DateTime.Today;

            dtpBitisTime = new DateTimePicker
            {
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true,
                Font = bold11,
                Width = 95,
                Location = new Point(310, y3)
            };
            dtpBitisTime.Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);

            // === 3. SATIR: Arama ===
            txtAra = new TextBox
            {
                Font = regular11,
                Width = 350,
                Location = new Point(10, y4 + 2)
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

            btnAra = new Button
            {
                Text = "Ara",
                Height = 28,
                Width = 70,
                BackColor = Color.WhiteSmoke,
                Font = bold11,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(370, y4)
            };
            btnAra.FlatAppearance.BorderColor = Color.LightGray;
            btnAra.Click += BtnAra_Click;

            // ✅ Yön filtre ComboBox
            cmbYon = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = bold11,
                Width = 120,
                Location = new Point(450, y4)
            };
            cmbYon.Items.AddRange(new object[] { "Tümü", "Giriş", "Çıkış" });
            cmbYon.SelectedIndex = 0;

            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(lblBaslangic);
            headerPanel.Controls.Add(dtpBaslangic);
            headerPanel.Controls.Add(dtpBaslangicTime);
            headerPanel.Controls.Add(btnRaporla);
            headerPanel.Controls.Add(btnDisariAktar);
            headerPanel.Controls.Add(btnYazdir);
            headerPanel.Controls.Add(lblKayitSayisi);
            headerPanel.Controls.Add(chkFilterleriTemizle);
            headerPanel.Controls.Add(chkResimliRapor);
            headerPanel.Controls.Add(lblBitis);
            headerPanel.Controls.Add(dtpBitis);
            headerPanel.Controls.Add(dtpBitisTime);
            headerPanel.Controls.Add(txtAra);
            headerPanel.Controls.Add(btnAra);
            headerPanel.Controls.Add(cmbYon);

            splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 300,
                BackColor = Color.White
            };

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
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    WrapMode = DataGridViewTriState.True
                },
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = new Font("Segoe UI", 12, FontStyle.Bold)  // ✅ Bold + daha büyük
                },
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 50,
                RowTemplate = { Height = 35 }  // ✅ 28 → 35 (kalın yazı için)
                
            };

            dgvReport.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "Plaka", DataPropertyName = "PlateNumber", FillWeight = 90, MinimumWidth = 90, Name = "PlateNumberColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Ad\u0131", DataPropertyName = "OwnerName", FillWeight = 110, MinimumWidth = 110, Name = "OwnerNameColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Soyad\u0131", DataPropertyName = "OwnerSurname", FillWeight = 110, MinimumWidth = 110, Name = "OwnerSurnameColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Blok", DataPropertyName = "BlockName", FillWeight = 80, MinimumWidth = 80, Name = "BlockColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Daire", DataPropertyName = "ApartmentNumber", FillWeight = 80, MinimumWidth = 80, Name = "ApartmentColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Tarih Saat", DataPropertyName = "EventTime", FillWeight = 130, MinimumWidth = 130, Name = "EventTimeColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Ge\u00e7i\u015f Noktas\u0131", DataPropertyName = "Location", FillWeight = 120, MinimumWidth = 120, Name = "LocationColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Giri\u015f/\u00c7\u0131k\u0131\u015f", DataPropertyName = "EventType", FillWeight = 90, MinimumWidth = 90, Name = "EventTypeColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "\u0130\u015flem Durumu", DataPropertyName = "Status", FillWeight = 110, MinimumWidth = 110, Name = "StatusColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Grup Ad\u0131", DataPropertyName = "GroupName", FillWeight = 110, MinimumWidth = 110, Name = "GroupNameColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Marka", DataPropertyName = "VehicleType", FillWeight = 90, MinimumWidth = 90, Name = "VehicleTypeColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Bilgi", DataPropertyName = "VehicleInfo", FillWeight = 90, MinimumWidth = 90, Name = "VehicleInfoColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Model", DataPropertyName = "Model", FillWeight = 90, MinimumWidth = 90, Name = "ModelColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "Renk", DataPropertyName = "VehicleColor", FillWeight = 80, MinimumWidth = 80, Name = "VehicleColorColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = "A\u00e7\u0131klama", DataPropertyName = "Description", FillWeight = 110, MinimumWidth = 110, Name = "DescriptionColumn", SortMode = DataGridViewColumnSortMode.Automatic },
                new DataGridViewTextBoxColumn { HeaderText = PlateImageColumnName, DataPropertyName = PlateImageColumnName, Name = PlateImageColumnName, Visible = false, Width = 1 }
            );

            dgvReport.CellClick += DgvReport_CellClick;

            splitContainer.Panel1.Controls.Add(dgvReport);

            picVehicle = new AlphaPTS.UI.Controls.CoverPictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            splitContainer.Panel2.Controls.Add(picVehicle);
            mainPanel.Controls.Add(headerPanel, 0, 0);
            mainPanel.Controls.Add(splitContainer, 0, 1);

            Controls.Add(mainPanel);
        }

        private TableLayoutPanel CreateDateRow(string labelText, out DateTimePicker picker, Font labelFont)
        {
            picker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy HH:mm:ss",
                Anchor = AnchorStyles.Left,
                Width = 210,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold)
            };

            var label = new Label
            {
                Text = labelText,
                Font = labelFont,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(2)
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.Controls.Add(label, 0, 0);
            row.Controls.Add(picker, 1, 0);
            return row;
        }

        private Button CreateCommandButton(string text)
        {
            var btn = new Button
            {
                Text = text,
                Height = 32,
                Width = 120,
                BackColor = Color.White,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(5)
            };
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private Button CreateToolbarButton(string text)
        {
            return new Button
            {
                Text = text,
                Height = 26,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(2, 0, 2, 0),
                Font = new Font("Segoe UI", 8f)
            };
        }

        private string BuildReportQuery(string additionalFilter = "")
        {
            // ✅ Giriş/Çıkış filtresi
            string yonFilter = "";
            if (cmbYon != null && cmbYon.SelectedIndex > 0)
            {
                if (cmbYon.SelectedIndex == 1)
                    yonFilter = "AND al.Yon = N'Giriş'";
                else if (cmbYon.SelectedIndex == 2)
                    yonFilter = "AND al.Yon = N'Çıkış'";
            }

            return $@"
                SELECT TOP 1000
                    al.Plaka AS PlateNumber,
                    ISNULL(ab.Adi, '') AS OwnerName,
                    ISNULL(ab.Soyadi, '') AS OwnerSurname,
                    ISNULL(ab.Blok, '') AS BlockName,
                    ISNULL(ab.Daire, '') AS ApartmentNumber,
                    al.Tarihsaat AS EventTime,
                    -- ✅ Kamera adını göster
                    ISNULL(c.Adi, N'Bilinmiyor') AS Location,
                    -- ✅ Giriş/Çıkış doğrudan al.Yon'dan (zaten Türkçe)
                    ISNULL(al.Yon, N'Giriş') AS EventType,
                    CASE WHEN al.islemok = 1 THEN N'Başarılı' ELSE N'Başarısız' END AS Status,
                    '' AS GroupName,
                    ISNULL(ab.Marka, '') AS VehicleType,
                    ISNULL(ab.Bilgi, '') AS VehicleInfo,
                    ISNULL(ab.Model, '') AS Model,
                    ISNULL(ab.Renk, '') AS VehicleColor,
                    ISNULL(al.Aciklama, '') AS Description,
                    ISNULL(al.PlateImagePath, '') AS PlateImagePath
                FROM TabloGecis al
                INNER JOIN TabloAbone ab ON al.Plaka = ab.Plaka
                LEFT JOIN TabloKamera c ON al.Kameraid = c.ID
                WHERE al.Tarihsaat BETWEEN @Start AND @End
                  {yonFilter}
                  {additionalFilter}
                ORDER BY al.Tarihsaat DESC";
        }

        private string BuildSearchFilter()
        {
            var term = txtAra.Text?.Trim();
            if (string.IsNullOrWhiteSpace(term))
                return string.Empty;

            var expressions = new[]
            {
                "al.Plaka",
                "ISNULL(ab.Adi, '')",
                "ISNULL(ab.Soyadi, '')",
                "ISNULL(ab.Blok, '')",
                "ISNULL(ab.Daire, '')",
                "CONVERT(VARCHAR(19), al.Tarihsaat, 120)",
                "ISNULL(c.Lokasyon, '')",
                "ISNULL(al.Yon, '')",
                "CASE WHEN al.islemok = 1 THEN N'Başarılı' ELSE N'Başarısız' END",
                "ISNULL(ab.Marka, '')",
                "ISNULL(ab.Bilgi, '')",
                "ISNULL(ab.Model, '')",
                "ISNULL(ab.Renk, '')",
                "ISNULL(al.Aciklama, '')"
            };

            var clause = string.Join(" OR ", expressions.Select(expr => $"{expr} LIKE @Search"));
            return $" AND ({clause})";
        }

        private void BtnAra_Click(object sender, EventArgs e)
        {
            var filter = BuildSearchFilter();
            if (string.IsNullOrEmpty(filter))
            {
                LoadReport();
                return;
            }

            try
            {
                var startDate = dtpBaslangic.Value;
                var endDate = dtpBitis.Value;
                var query = BuildReportQuery(filter);
                var parameters = new[]
                {
                    new SqlParameter("@Start", startDate),
                    new SqlParameter("@End", endDate),
                    new SqlParameter("@Search", $"%{txtAra.Text.Trim()}%")
                };

                var dt = _db.ExecuteQuery(query, parameters);
                LocalizeVehicleColumns(dt, "VehicleType", "VehicleColor");
                dgvReport.DataSource = dt;
                lblKayitSayisi.Text = $"Kay\u0131t Say\u0131s\u0131 : {dt.Rows.Count}";
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Arama veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.BtnAra_Click] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Arama işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.BtnAra_Click] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.BtnAra_Click] Exception: {ex}");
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
                LocalizeVehicleColumns(dt, "VehicleType", "VehicleColor");
                dgvReport.DataSource = dt;
                lblKayitSayisi.Text = $"Kay\u0131t Say\u0131s\u0131 : {dt.Rows.Count}";
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Rapor yükleme veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.LoadReport] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Rapor yükleme işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.LoadReport] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.LoadReport] Exception: {ex}");
            }
        }

        private static void LocalizeVehicleColumns(DataTable dt, string typeColumnName, string colorColumnName)
        {
            try
            {
                if (dt == null)
                    return;

                bool hasType = dt.Columns.Contains(typeColumnName);
                bool hasColor = dt.Columns.Contains(colorColumnName);
                if (!hasType && !hasColor)
                    return;

                foreach (DataRow row in dt.Rows)
                {
                    if (hasType)
                    {
                        var val = row[typeColumnName]?.ToString();
                        if (!string.IsNullOrWhiteSpace(val))
                            row[typeColumnName] = VehicleLocalizationHelper.TranslateVehicleType(val);
                    }

                    if (hasColor)
                    {
                        var val = row[colorColumnName]?.ToString();
                        if (!string.IsNullOrWhiteSpace(val))
                            row[colorColumnName] = VehicleLocalizationHelper.TranslateColor(val);
                    }
                }
            }
            catch
            {
                // ignore
            }
        }

        private void BtnRaporla_Click(object sender, EventArgs e)
        {
            LoadReport();
        }

        private void BtnDisariAktar_Click(object sender, EventArgs e)
        {
            try
            {
                if (!(dgvReport.DataSource is DataTable dt) || dt.Rows.Count == 0)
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

                    bool includeImages = chkResimliRapor.Checked;
                    var ext = Path.GetExtension(saveDialog.FileName)?.ToLowerInvariant();
                    if (ext == ".pdf")
                        ExportPdf(saveDialog.FileName, dt, includeImages);
                    else if (!includeImages)
                        ExportTable(saveDialog.FileName, dt);
                    else
                        ExportImageCards(saveDialog.FileName, dt);

                    MessageBox.Show($"Rapor başarıyla dışa aktarıldı:\n{saveDialog.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (System.IO.DirectoryNotFoundException dirEx)
            {
                MessageBox.Show($"Dizin bulunamadı: {dirEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.BtnDisariAktar_Click] Dir Not Found: {dirEx}");
            }
            catch (System.IO.IOException ioEx)
            {
                MessageBox.Show($"Dosya yazma hatası: {ioEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.BtnDisariAktar_Click] IO Error: {ioEx}");
            }
            catch (UnauthorizedAccessException uaEx)
            {
                MessageBox.Show($"Erişim engellendi: {uaEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.BtnDisariAktar_Click] Unauthorized: {uaEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dışa aktarma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SubscriptionTransitReportForm.BtnDisariAktar_Click] Exception: {ex}");
            }
        }

        private static void ExportTable(string filePath, DataTable dt)
        {
            var headers = new List<string>
            {
                "Plaka",
                "Adı",
                "Soyadı",
                "Blok",
                "Daire",
                "Tarih / Saat",
                "Geçiş Noktası",
                "Giriş/Çıkış",
                "İşlem Durumu",
                "Grup Adı",
                "Marka",
                "Model",
                "Renk",
                "Açıklama"
            };

            var rows = new List<IList<string>>();
            foreach (DataRow row in dt.Rows)
            {
                rows.Add(new List<string>
                {
                    row["PlateNumber"]?.ToString() ?? "",
                    row["OwnerName"]?.ToString() ?? "",
                    row["OwnerSurname"]?.ToString() ?? "",
                    row["BlockName"]?.ToString() ?? "",
                    row["ApartmentNumber"]?.ToString() ?? "",
                    TryFormatDate(row["EventTime"]),
                    row["Location"]?.ToString() ?? "",
                    row["EventType"]?.ToString() ?? "",
                    row["Status"]?.ToString() ?? "",
                    row["GroupName"]?.ToString() ?? "",
                    VehicleLocalizationHelper.TranslateVehicleType(row["VehicleType"]?.ToString() ?? ""),
                    row["Model"]?.ToString() ?? "",
                    VehicleLocalizationHelper.TranslateColor(row["VehicleColor"]?.ToString() ?? ""),
                    row["Description"]?.ToString() ?? ""
                });
            }

            ExcelReportExporter.ExportTable(filePath, "Rapor", "Abone Geçiş Raporu", headers, rows);
        }

        private static void ExportImageCards(string filePath, DataTable dt)
        {
            var cards = new List<ExcelImageCard>();
            foreach (DataRow row in dt.Rows)
            {
                var plate = row["PlateNumber"]?.ToString() ?? "";
                var ownerName = row["OwnerName"]?.ToString() ?? "";
                var ownerSurname = row["OwnerSurname"]?.ToString() ?? "";
                var eventTime = TryFormatDate(row["EventTime"]);
                var location = row["Location"]?.ToString() ?? "";
                var eventType = row["EventType"]?.ToString() ?? "";
                var status = row["Status"]?.ToString() ?? "";
                var groupName = row["GroupName"]?.ToString() ?? "";
                var block = row["BlockName"]?.ToString() ?? "";
                var apt = row["ApartmentNumber"]?.ToString() ?? "";
                var brand = row["VehicleType"]?.ToString() ?? "";
                var model = row["Model"]?.ToString() ?? "";
                var color = row["VehicleColor"]?.ToString() ?? "";
                var desc = row["Description"]?.ToString() ?? "";
                var imagePath = row[PlateImageColumnName]?.ToString();

                var card = new ExcelImageCard
                {
                    Title = "Abone Geçiş",
                    ImagePath = imagePath
                };

                card.Fields.Add(new ExcelCardField("Plaka", plate));
                card.Fields.Add(new ExcelCardField("Ad Soyad", $"{ownerName} {ownerSurname}".Trim()));
                card.Fields.Add(new ExcelCardField("Tarih / Saat", eventTime));
                card.Fields.Add(new ExcelCardField("Kapı Adı", location));
                card.Fields.Add(new ExcelCardField("Kapı Tipi", eventType));
                card.Fields.Add(new ExcelCardField("İşlem", status));
                card.Fields.Add(new ExcelCardField("Grup", groupName));
                card.Fields.Add(new ExcelCardField("Blok / Daire", $"{block} {apt}".Trim()));
                card.Fields.Add(new ExcelCardField("Marka / Model", $"{VehicleLocalizationHelper.TranslateVehicleType(brand)} {model}".Trim()));
                card.Fields.Add(new ExcelCardField("Renk", VehicleLocalizationHelper.TranslateColor(color)));
                if (!string.IsNullOrWhiteSpace(desc))
                    card.Fields.Add(new ExcelCardField("Açıklama", desc));

                cards.Add(card);
            }

            ExcelReportExporter.ExportImageCardsTwoPerRow(filePath, "Rapor", "Abone Geçiş Raporu (Resimli)", "Plaka Tanıma Sistemi", cards);
        }

        private static void ExportPdf(string filePath, DataTable dt, bool includeImages)
        {
            if (!includeImages)
            {
                var headers = new List<string>
                {
                    "Plaka",
                    "Adı",
                    "Soyadı",
                    "Blok",
                    "Daire",
                    "Tarih / Saat",
                    "Geçiş Noktası",
                    "Giriş/Çıkış",
                    "İşlem Durumu",
                    "Grup Adı",
                    "Marka",
                    "Model",
                    "Renk",
                    "Açıklama"
                };

                var rows = new List<IList<string>>();
                foreach (DataRow row in dt.Rows)
                {
                    rows.Add(new List<string>
                    {
                        row["PlateNumber"]?.ToString() ?? "",
                        row["OwnerName"]?.ToString() ?? "",
                        row["OwnerSurname"]?.ToString() ?? "",
                        row["BlockName"]?.ToString() ?? "",
                        row["ApartmentNumber"]?.ToString() ?? "",
                        TryFormatDate(row["EventTime"]),
                        row["Location"]?.ToString() ?? "",
                        row["EventType"]?.ToString() ?? "",
                        row["Status"]?.ToString() ?? "",
                        row["GroupName"]?.ToString() ?? "",
                        VehicleLocalizationHelper.TranslateVehicleType(row["VehicleType"]?.ToString() ?? ""),
                        row["Model"]?.ToString() ?? "",
                        VehicleLocalizationHelper.TranslateColor(row["VehicleColor"]?.ToString() ?? ""),
                        row["Description"]?.ToString() ?? ""
                    });
                }

                PdfReportExporter.ExportTable(filePath, "Abone Geçiş Raporu", headers, rows);
                return;
            }

            var cards = new List<ExcelImageCard>();
            foreach (DataRow row in dt.Rows)
            {
                var ownerName = row["OwnerName"]?.ToString() ?? "";
                var ownerSurname = row["OwnerSurname"]?.ToString() ?? "";

                var card = new ExcelImageCard
                {
                    Title = "Abone Geçiş",
                    ImagePath = row[PlateImageColumnName]?.ToString()
                };

                card.Fields.Add(new ExcelCardField("Plaka", row["PlateNumber"]?.ToString() ?? ""));
                card.Fields.Add(new ExcelCardField("Ad Soyad", $"{ownerName} {ownerSurname}".Trim()));
                card.Fields.Add(new ExcelCardField("Tarih / Saat", TryFormatDate(row["EventTime"])));
                card.Fields.Add(new ExcelCardField("Kapı Adı", row["Location"]?.ToString() ?? ""));
                card.Fields.Add(new ExcelCardField("Kapı Tipi", row["EventType"]?.ToString() ?? ""));
                card.Fields.Add(new ExcelCardField("İşlem", row["Status"]?.ToString() ?? ""));
                card.Fields.Add(new ExcelCardField("Grup", row["GroupName"]?.ToString() ?? ""));
                card.Fields.Add(new ExcelCardField("Blok / Daire", $"{row["BlockName"]?.ToString() ?? ""} {row["ApartmentNumber"]?.ToString() ?? ""}".Trim()));
                card.Fields.Add(new ExcelCardField("Marka / Model", $"{VehicleLocalizationHelper.TranslateVehicleType(row["VehicleType"]?.ToString() ?? "")} {row["Model"]?.ToString() ?? ""}".Trim()));
                card.Fields.Add(new ExcelCardField("Renk", VehicleLocalizationHelper.TranslateColor(row["VehicleColor"]?.ToString() ?? "")));
                var desc = row["Description"]?.ToString() ?? "";
                if (!string.IsNullOrWhiteSpace(desc))
                    card.Fields.Add(new ExcelCardField("Açıklama", desc));

                cards.Add(card);
            }

            PdfReportExporter.ExportImageCardsTwoPerRow(filePath, "Abone Geçiş Raporu (Resimli)", "Plaka Tanıma Sistemi", cards);
        }

        private void BtnYazdir_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Yazdırma işlemi henüz uygulanmadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static string TryFormatDate(object value)
        {
            if (value == null || value == DBNull.Value)
                return string.Empty;

            if (value is DateTime dt)
                return dt.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);

            var s = value.ToString();
            if (DateTime.TryParse(s, out var parsed))
                return parsed.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);

            return s ?? string.Empty;
        }

        private void DgvReport_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && chkResimliRapor.Checked)
            {
                try
                {
                    // PlateImagePath sütununu bul
                    DataGridViewCell plateImageCell = null;
                    foreach (DataGridViewCell cell in dgvReport.Rows[e.RowIndex].Cells)
                    {
                        if (cell.OwningColumn.Name == "PlateImagePath")
                        {
                            plateImageCell = cell;
                            break;
                        }
                    }

                    if (plateImageCell != null && plateImageCell.Value != null)
                    {
                        var imagePath = ImagePathHelper.ResolveExistingPath(plateImageCell.Value.ToString());

                        if (!string.IsNullOrEmpty(imagePath))
                        {
                            _ = ImageLoadingService.LoadImageAsync(picVehicle, imagePath);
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
                }
                catch (System.IO.IOException ioEx)
                {
                    picVehicle.Image = null;
                }
                catch (ArgumentException argEx)
                {
                    picVehicle.Image = null;
                }
                catch (Exception ex)
                {
                    picVehicle.Image = null;
                }
            }
        }

    }
}