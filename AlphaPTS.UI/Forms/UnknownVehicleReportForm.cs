using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
using AlphaPTS.Data;
using AlphaPTS.UI.Utils;
using AlphaPTS.UI.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class UnknownVehicleReportForm : Form
    {
        private readonly DatabaseHelper _db;
        
        // Filtre kontrolleri - Saat aralığı için yeni kontroller
        private DateTimePicker dtpBaslangicTime;
        private DateTimePicker dtpBitisTime;
        
        // ✅ Giriş/Çıkış filtresi
        private string selectedYonFilter = "";  // "Tümü", "Giriş", "Çıkış"

        public UnknownVehicleReportForm(DatabaseHelper db)
        {
            _db = db;
            InitializeComponent();

            btnDisariAktar.Click += BtnDisariAktar_Click;
            dgvReport.CellFormatting += DgvReport_CellFormatting;
            dgvReport.SelectionChanged += DgvReport_SelectionChanged;

            this.Shown += (s, e) =>
            {
                SetCueBanner(txtAra, "Ara");
                // Splitter'ı %50 liste, %50 resim olarak ayarla
                splitContainer.SplitterDistance = (int)(this.ClientSize.Width * 0.50);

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

                // Önce araç resmi, yoksa plaka resmi
                if (row.Cells["VehicleImagePath"]?.Value != null)
                    imagePath = row.Cells["VehicleImagePath"].Value.ToString();
                else if (row.Cells["PlateImagePath"]?.Value != null)
                    imagePath = row.Cells["PlateImagePath"].Value.ToString();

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
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm] Dosya bulunamadı: {fileEx.Message}");
            }
            catch (System.IO.IOException ioEx)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm] IO hatası: {ioEx.Message}");
            }
            catch (ArgumentException argEx)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm] Parametre hatası: {argEx.Message}");
            }
            catch (Exception ex)
            {
                picVehicle.Image = null;
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm] Beklenmeyen hata: {ex.Message}");
            }
        }

        private void DgvReport_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            // ✅ Sütun formatting kaldırıldı
        }

        private string BuildReportQuery(string additionalFilter = "")
        {
            // ✅ Giriş/Çıkış filtresi - hem Türkçe hem İngilizce değerleri kontrol et
            string yonFilter = "";
            if (!string.IsNullOrEmpty(selectedYonFilter))
            {
                if (selectedYonFilter == "Giriş")
                    yonFilter = "AND tg.Yon IN (N'Giriş', 'Entry', 'GİRİŞ')";
                else if (selectedYonFilter == "Çıkış")
                    yonFilter = "AND tg.Yon IN (N'Çıkış', 'Exit', 'ÇIKIŞ')";
            }
            
            return $@"
                ;WITH LatestRecords AS (
                    SELECT 
                        tg.Plaka,
                        tg.Tarihsaat,
                        tg.Aciklama,
                        tg.VehicleImagePath,
                        tg.PlateImagePath,
                        tg.Kameraid,
                        tg.Yon,
                        ROW_NUMBER() OVER (PARTITION BY tg.Plaka ORDER BY tg.Tarihsaat DESC) AS RowNum
                    FROM TabloGecis tg
                    WHERE tg.AboneID IS NULL
                      AND tg.Tarihsaat BETWEEN @Start AND @End
                      {yonFilter}
                      {(string.IsNullOrEmpty(additionalFilter) ? "" : additionalFilter)}
                )
                SELECT TOP 1000
                    lr.Plaka AS PlateNumber,
                    ISNULL(lr.Aciklama, '') AS Notes,
                    lr.Tarihsaat AS LastSeenDate,
                    -- ✅ Kamera adını göster
                    ISNULL((SELECT TOP 1 c.Adi FROM TabloKamera c WHERE c.ID = lr.Kameraid), N'Bilinmiyor') AS Location,
                    -- ✅ Giriş/Çıkış
                    ISNULL(lr.Yon, N'Giriş') AS EventType,
                    N'Kayıtlı Değil' AS Status,
                    ISNULL(lr.VehicleImagePath, '') AS VehicleImagePath,
                    ISNULL(lr.PlateImagePath, '') AS PlateImagePath
                FROM LatestRecords lr
                WHERE lr.RowNum = 1
                ORDER BY lr.Tarihsaat DESC";
        }

        private string BuildSearchFilter()
        {
            var term = txtAra.Text?.Trim();
            if (string.IsNullOrWhiteSpace(term))
                return string.Empty;

            // ✅ TabloGecis sütunları ile arama yap
            var expressions = new[]
            {
                "ISNULL(tg.Plaka, '')",
                "ISNULL(tg.Aciklama, '')",
                "CONVERT(VARCHAR(19), tg.Tarihsaat, 120)",
                "ISNULL(tg.VehicleType, '')",
                "ISNULL(tg.VehicleColor, '')"
            };

            var clause = string.Join(" OR ", System.Linq.Enumerable.Select(expressions, expr => $"{expr} LIKE @Search"));
            return $" AND ({clause})";
        }

        private void BtnAra_Click(object sender, EventArgs e)
        {
            var searchTerm = txtAra.Text?.Trim();
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                LoadReport();
                return;
            }

            try
            {
                var startDate = dtpBaslangic.Value.Date;
                var endDate = dtpBitis.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                
                // ✅ Plaka aramasında TabloGecis'ten de çek (giriş-çıkış kayıtları)
                string query;
                if (searchTerm.Length >= 3 && System.Linq.Enumerable.All(searchTerm, c => char.IsLetterOrDigit(c) || c == ' '))
                {
                    // Plaka benzeri arama → TabloGecis'ten çek
                     query = $@"
                         SELECT TOP 200
                             tg.Plaka AS PlateNumber,
                             '' AS Notes,
                             tg.Tarihsaat AS LastSeenDate,
                             ISNULL(c.Adi, N'Bilinmiyor') AS Location,
                             ISNULL(tg.Yon, N'Giriş') AS EventType,
                             N'Başarılı' AS Status,
                             '' AS VehicleImagePath,
                             ISNULL(tg.PlateImagePath, '') AS PlateImagePath
                         FROM TabloGecis tg
                         LEFT JOIN TabloKamera c ON tg.Kameraid = c.ID
                         WHERE tg.Plaka LIKE @Search
                           AND tg.Tarihsaat BETWEEN @Start AND @End
                         ORDER BY tg.Tarihsaat DESC";
                }
                else
                {
                    // Normal arama → TabloTanimsizAraclar'dan çek
                    var filter = BuildSearchFilter();
                    query = BuildReportQuery(filter);
                }
                
                var parameters = new[]
                {
                    new SqlParameter("@Start", startDate),
                    new SqlParameter("@End", endDate),
                    new SqlParameter("@Search", $"%{searchTerm}%")
                };

                var dt = _db.ExecuteQuery(query, parameters);
                LocalizeVehicleColumns(dt, "VehicleType", "VehicleColor");
                dgvReport.DataSource = dt;
                if (lblKayitSayisi != null)
                    lblKayitSayisi.Text = $"Kayıt Sayısı : {dt.Rows.Count}";
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Arama veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.BtnAra_Click] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Arama işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.BtnAra_Click] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.BtnAra_Click] Exception: {ex}");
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

                // ✅ Kaldırılması gereken sütunları gizle (database'den gelen sütun isimleri)
                HideColumns("VehicleType", "VehicleColor", "SeenCount");

                if (lblKayitSayisi != null)
                    lblKayitSayisi.Text = $"Kayıt Sayısı : {dt.Rows.Count}";
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Rapor yükleme veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.LoadReport] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Rapor yükleme işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.LoadReport] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.LoadReport] Exception: {ex}");
            }
        }

        private void HideColumns(params string[] columnNames)
        {
            foreach (var colName in columnNames)
            {
                if (dgvReport.Columns.Contains(colName))
                {
                    dgvReport.Columns[colName].Visible = false;
                }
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
            catch (ArgumentException argEx)
            {
                System.Diagnostics.Debug.WriteLine($"[LocalizeVehicleColumns] Argument Error: {argEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LocalizeVehicleColumns] Unexpected Error: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.BtnDisariAktar_Click] Dir Not Found: {dirEx}");
            }
            catch (System.IO.IOException ioEx)
            {
                MessageBox.Show($"Dosya yazma hatası: {ioEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.BtnDisariAktar_Click] IO Error: {ioEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dışa aktarma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.BtnDisariAktar_Click] Exception: {ex}");
            }
        }

        private static void ExportTable(string filePath, DataTable dt)
        {
            var headers = new List<string>
            {
                "Plaka",
                "Durumu",
                "Tarih / Saat",
                "Geçiş Noktası",
                "Giriş/Çıkış",
                "İşlem Durumu"
            };

            var rows = new List<IList<string>>();
            foreach (DataRow row in dt.Rows)
            {
                rows.Add(new List<string>
                {
                    row["PlateNumber"]?.ToString() ?? "",
                    "Tanımsız",
                    TryFormatDate(row["LastSeenDate"]),
                    row["Location"]?.ToString() ?? "",
                    row["EventType"]?.ToString() ?? "",
                    row["Status"]?.ToString() ?? ""
                });
            }

            ExcelReportExporter.ExportTable(filePath, "Rapor", "Tanımsız Araç Geçiş Raporu", headers, rows);
        }

        private static void ExportImageCards(string filePath, DataTable dt)
        {
            var cards = new List<ExcelImageCard>();
            foreach (DataRow row in dt.Rows)
            {
                var plate = row["PlateNumber"]?.ToString() ?? "";
                var lastSeen = TryFormatDate(row["LastSeenDate"]);
                var location = row["Location"]?.ToString() ?? "";
                var eventType = row["EventType"]?.ToString() ?? "";
                var status = row["Status"]?.ToString() ?? "";
                var notes = row["Notes"]?.ToString() ?? "";
                var imagePath = row["PlateImagePath"]?.ToString();

                var card = new ExcelImageCard
                {
                    Title = "Tanımsız Araç",
                    ImagePath = imagePath
                };

                card.Fields.Add(new ExcelCardField("Plaka", plate));
                card.Fields.Add(new ExcelCardField("Durumu", "Tanımsız"));
                card.Fields.Add(new ExcelCardField("Tarih / Saat", lastSeen));
                card.Fields.Add(new ExcelCardField("Kapı Adı", location));
                card.Fields.Add(new ExcelCardField("Kapı Tipi", eventType));
                card.Fields.Add(new ExcelCardField("İşlem", status));
                if (!string.IsNullOrWhiteSpace(notes))
                    card.Fields.Add(new ExcelCardField("Açıklama", notes));

                cards.Add(card);
            }

            ExcelReportExporter.ExportImageCardsTwoPerRow(filePath, "Rapor", "Tanımsız Araç Geçiş Raporu (Resimli)", "Plaka Tanıma Sistemi", cards);
        }

        private static void ExportPdf(string filePath, DataTable dt, bool includeImages)
        {
            if (!includeImages)
            {
                var headers = new List<string>
                {
                    "Plaka",
                    "Durumu",
                    "Tarih / Saat",
                    "Geçiş Noktası",
                    "Giriş/Çıkış",
                    "İşlem Durumu"
                };

                var rows = new List<IList<string>>();
                foreach (DataRow row in dt.Rows)
                {
                    rows.Add(new List<string>
                    {
                        row["PlateNumber"]?.ToString() ?? "",
                        "Tanımsız",
                        TryFormatDate(row["LastSeenDate"]),
                        row["Location"]?.ToString() ?? "",
                        row["EventType"]?.ToString() ?? "",
                        row["Status"]?.ToString() ?? ""
                    });
                }

                PdfReportExporter.ExportTable(filePath, "Tanımsız Araç Geçiş Raporu", headers, rows);
                return;
            }

            var cards = new List<ExcelImageCard>();
            foreach (DataRow row in dt.Rows)
            {
                var card = new ExcelImageCard
                {
                    Title = "Tanımsız Araç",
                    ImagePath = row["PlateImagePath"]?.ToString()
                };

                card.Fields.Add(new ExcelCardField("Plaka", row["PlateNumber"]?.ToString() ?? ""));
                card.Fields.Add(new ExcelCardField("Durumu", "Tanımsız"));
                card.Fields.Add(new ExcelCardField("Tarih / Saat", TryFormatDate(row["LastSeenDate"])));
                card.Fields.Add(new ExcelCardField("Kapı Adı", row["Location"]?.ToString() ?? ""));
                card.Fields.Add(new ExcelCardField("Kapı Tipi", row["EventType"]?.ToString() ?? ""));
                card.Fields.Add(new ExcelCardField("İşlem", row["Status"]?.ToString() ?? ""));

                cards.Add(card);
            }

            PdfReportExporter.ExportImageCardsTwoPerRow(filePath, "Tanımsız Araç Geçiş Raporu (Resimli)", "Plaka Tanıma Sistemi", cards);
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
                    System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.DgvReport_CellClick] File Not Found: {fileEx.Message}");
                }
                catch (System.IO.IOException ioEx)
                {
                    picVehicle.Image = null;
                    System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.DgvReport_CellClick] IO Error: {ioEx.Message}");
                }
                catch (ArgumentException argEx)
                {
                    picVehicle.Image = null;
                    System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.DgvReport_CellClick] Argument Error: {argEx.Message}");
                }
                catch (Exception ex)
                {
                    picVehicle.Image = null;
                    System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.DgvReport_CellClick] Exception: {ex.Message}");
                }
            }
        }

        private void ChkFilterleriTemizle_CheckedChanged(object sender, EventArgs e)
        {
            if (chkFilterleriTemizle.Checked)
            {
                chkFilterleriTemizle.Checked = false;
                txtAra.Text = "";
                LoadReport();
            }
        }

        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private static void SetCueBanner(TextBox textBox, string text)
        {
            if (textBox == null || !textBox.IsHandleCreated) return;
            SendMessage(textBox.Handle, EM_SETCUEBANNER, (IntPtr)1, text ?? string.Empty);
        }
        
        /// <summary>
        /// Plaka düzenlendikten sonra raporu yenile
        /// </summary>
        public void RefreshReportAfterPlateEdit(string newPlate, string oldPlate)
        {
            try
            {
                // DataTable cache'ini temizle
                if (dgvReport.DataSource is DataTable dt)
                {
                    // Eski plakayı bul ve güncelle
                    foreach (DataRow row in dt.Rows)
                    {
                        if (row["PlateNumber"]?.ToString() == oldPlate)
                        {
                            row["PlateNumber"] = newPlate;
                        }
                    }
                    
                    // DataGridView'i yenile
                    dgvReport.DataSource = null;
                    dgvReport.DataSource = dt;
                }
                
                // Alternatif: Raporu tamamen yeniden yükle
                // LoadReport();
                
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm] Report refreshed after plate edit: {oldPlate} → {newPlate}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[UnknownVehicleReportForm.RefreshReportAfterPlateEdit] Error: {ex.Message}");
            }
        }
    }
}