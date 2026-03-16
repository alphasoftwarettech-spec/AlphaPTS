using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.UI.Utils;
using AlphaPTS.UI.Services;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace AlphaPTS.UI.Forms
{
    public partial class InsideOutsideVehicleReportForm : Form
    {
        private const int LoadPageSize = 200;

        private int _subscriberPageIndex = 0;
        private int _unknownPageIndex = 0;
        private int _displayLimit = LoadPageSize;
        private bool _isLoadingMore = false;

        private readonly DatabaseHelper _db;
        private List<VehicleReportRow> _allData = new List<VehicleReportRow>();
        private List<VehicleReportRow> _unknownVehiclesData = new List<VehicleReportRow>();

        public InsideOutsideVehicleReportForm(DatabaseHelper db)
        {
            _db = db;
            InitializeComponent();
            dgvReport.Scroll += DgvReport_Scroll;
            dgvReport.CellFormatting += DgvReport_CellFormatting;
            dgvReport.SelectionChanged += DgvReport_SelectionChanged;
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

                // First try VehicleImagePath, then PlateImagePath
                if (row.DataBoundItem is VehicleReportRow vehRow)
                {
                    if (!string.IsNullOrEmpty(vehRow.VehicleImagePath))
                        imagePath = vehRow.VehicleImagePath;
                    else if (!string.IsNullOrEmpty(vehRow.PlateImagePath))
                        imagePath = vehRow.PlateImagePath;
                }
                else
                {
                    // Fallback to column lookup
                    if (row.Cells["PlateImagePathColumn"]?.Value != null)
                        imagePath = row.Cells["PlateImagePathColumn"].Value.ToString();
                    else if (row.Cells["VehicleImagePathColumn"]?.Value != null)
                        imagePath = row.Cells["VehicleImagePathColumn"].Value.ToString();
                }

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
            catch (System.IO.FileNotFoundException ex)
            {
                picVehicle.Image = null;
            }
            catch (System.IO.IOException ex)
            {
                picVehicle.Image = null;
            }
            catch (System.ArgumentException ex)
            {
                picVehicle.Image = null;
            }
        }

        private void InsideOutsideVehicleReportForm_Load(object sender, EventArgs e)
        {
            chkInsideSubscribers.Checked = true;
            chkOutsideSubscribers.Checked = true;
            chkInactiveSubscribers.Checked = false;
            chkInsideUnknown.Checked = true;
            nudGunSayisi.Value = Math.Min(7, nudGunSayisi.Maximum);
            LoadReport();

            this.Shown += (s, args) =>
            {
                SetCueBanner(txtGridAra, "Tüm alanlarda ara...");
                splitContainer.SplitterDistance = splitContainer.Width / 2;
            };
        }

        private void BtnRaporla_Click(object sender, EventArgs e)
        {
            LoadReport();
        }

        private void LoadReport()
        {
            try
            {
                _subscriberPageIndex = 0;
                _unknownPageIndex = 0;
                _displayLimit = LoadPageSize;

                int days = (int)nudGunSayisi.Value;
                _allData = GetAllVehiclesData(days, _subscriberPageIndex * LoadPageSize, LoadPageSize);
                _unknownVehiclesData = GetUnknownVehiclesData(_unknownPageIndex * LoadPageSize, LoadPageSize);
                ApplyFilters();

                if (dgvReport.Rows.Count > 0)
                {
                    dgvReport.Rows[0].Selected = true;
                    DgvReport_CellClick(null, new DataGridViewCellEventArgs(0, 0));
                }
                else
                {
                    picVehicle.Image = null;
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Rapor yükleme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Rapor yükleme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show($"Rapor dosya okuma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyFilters()
        {
            try
            {
                bool showInsideSubscribers = chkInsideSubscribers.Checked;
                bool showOutsideSubscribers = chkOutsideSubscribers.Checked;
                bool showInactiveSubscribers = chkInactiveSubscribers.Checked;
                bool showInsideUnknown = chkInsideUnknown.Checked;

                // DataSource'u null yap - binding'i temizle
                dgvReport.DataSource = null;

                if (!showInsideSubscribers && !showOutsideSubscribers && !showInactiveSubscribers && !showInsideUnknown)
                {
                    dgvReport.DataSource = new List<VehicleReportRow>();
                    lblKayitSayisi.Text = "Kayıt Sayısı : 0";
                    return;
                }

                var resultList = new List<VehicleReportRow>();

                // Abone araçları filtrele (AccessLogs'tan)
                if ((showInsideSubscribers || showOutsideSubscribers || showInactiveSubscribers) && _allData != null && _allData.Count > 0)
                {
                    var filteredSubscribers = _allData.Where(row =>
                    {
                        bool hasSubscriberInfo = row.HasSubscriberInfo;
                        bool isInside = row.VehicleStatus == "İçeride";
                        bool isOutside = row.VehicleStatus == "Dışarıda";
                        bool isInactive = row.VehicleStatus == "Hareketsiz";

                        // ✅ Abone checkbox'ı tiklili ise abone araçları göster
                        if (hasSubscriberInfo && showInsideSubscribers && isInside)
                            return true;
                        if (hasSubscriberInfo && showOutsideSubscribers && isOutside)
                            return true;
                        if (hasSubscriberInfo && showInactiveSubscribers && isInactive)
                            return true;

                        return false;
                    });
                    resultList.AddRange(filteredSubscribers);
                }

                // İçerdeki Tanımsız Araçlar (UnknownVehicles tablosundan)
                if (showInsideUnknown && _unknownVehiclesData != null && _unknownVehiclesData.Count > 0)
                {
                    resultList.AddRange(_unknownVehiclesData);
                }

                var ordered = resultList
                    .OrderByDescending(r => r.LastEventTime)
                    .ToList();

                var shown = ordered.Take(_displayLimit).ToList();
                
                // Yeni veriyi yeni liste objesi olarak atıştır
                dgvReport.DataSource = new List<VehicleReportRow>(shown);

                lblKayitSayisi.Text = ordered.Count > shown.Count
                    ? $"Kayıt Sayısı: {ordered.Count} (Gösterilen: {shown.Count})"
                    : $"Kayıt Sayısı: {shown.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Filtre uygulanırken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[ApplyFilters] Exception: {ex}");
            }
        }

        private static bool MatchesSearch(VehicleReportRow row, string term)
        {
            return Contains(row.PlateNumber, term) ||
                   Contains(row.OwnerName, term) ||
                   Contains(row.OwnerSurname, term) ||
                   Contains(row.OwnerPhone, term) ||
                   Contains(row.VehicleBrand, term) ||
                   Contains(row.VehicleModel, term) ||
                   Contains(row.VehicleColor, term) ||
                   Contains(row.GroupName, term) ||
                   Contains(row.BlockName, term) ||
                   Contains(row.ApartmentNumber, term) ||
                   Contains(row.Gender, term) ||
                   Contains(row.Info, term) ||
                   Contains(row.CreatedBy, term) ||
                   Contains(row.VehicleStatus, term) ||
                   Contains(row.LastEventTimeText, term);
        }

        private static bool Contains(string source, string term)
        {
            return !string.IsNullOrWhiteSpace(source) &&
                   source.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private List<VehicleReportRow> GetAllVehiclesData(int days, int offset, int fetch)
        {
            var result = new List<VehicleReportRow>();
            DateTime? inactiveThreshold = days > 0 ? DateTime.Now.AddDays(-days) : (DateTime?)null;
            
            // Build query with date filter
            DateTime startDate = days > 0 ? DateTime.Now.AddDays(-days) : DateTime.MinValue;
            
            string query = $@"
                ;WITH LatestEvents AS (
                    SELECT 
                        al.Plaka,
                        al.Tarihsaat,
                        CASE 
                            WHEN al.Yon IN (N'Giriş', 'Entry', N'GİRİŞ') THEN N'Giriş'
                            WHEN al.Yon IN (N'Çıkış', 'Exit', N'ÇIKIŞ') THEN N'Çıkış'
                            WHEN al.EventType IN ('Entry', N'Giriş') THEN N'Giriş'
                            WHEN al.EventType IN ('Exit', N'Çıkış') THEN N'Çıkış'
                            ELSE ISNULL(al.Yon, al.EventType)
                        END AS Yon,
                        al.Aciklama,
                        al.VehicleImagePath,
                        al.PlateImagePath,
                        ROW_NUMBER() OVER (PARTITION BY al.Plaka ORDER BY al.Tarihsaat DESC) AS RowNum,
                        al.ID
                    FROM TabloGecis al WITH (NOLOCK)
                    WHERE al.Tarihsaat >= @StartDate
                )
                SELECT
                    le.Plaka AS PlateNumber,
                    le.Tarihsaat AS LastEventTime,
                    le.Yon AS LastEventType,
                    ISNULL(ab.Adi, '') AS OwnerName,
                    ISNULL(ab.Soyadi, '') AS OwnerSurname,
                    ISNULL(ab.Gsm, '') AS OwnerPhone,
                    ISNULL(ab.Marka, '') AS VehicleBrand,
                    ISNULL(ab.Model, '') AS VehicleModel,
                    ISNULL(ab.Renk, '') AS VehicleColor,
                    ISNULL(ab.Blok, '') AS BlockName,
                    ISNULL(ab.Daire, '') AS ApartmentNumber,
                    ISNULL(ab.Cinsiyet, '') AS Gender,
                    ISNULL(CONVERT(NVARCHAR(50), ab.ID), '') AS CreatedBy,
                    ISNULL(ab.Bilgi, '') AS Info,
                    '' AS GroupName,
                    ISNULL(le.VehicleImagePath, '') AS VehicleImagePath,
                    ISNULL(le.PlateImagePath, '') AS PlateImagePath
                FROM LatestEvents le
                LEFT JOIN TabloAbone ab WITH (NOLOCK) ON le.Plaka = ab.Plaka
                WHERE le.RowNum = 1
                ORDER BY le.Tarihsaat DESC
                OFFSET @Offset ROWS FETCH NEXT @Fetch ROWS ONLY;";

            try
            {
                using (var conn = _db.GetConnection())
                using (var cmd = new SqlCommand(query, conn))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.AddWithValue("@StartDate", startDate);
                    cmd.Parameters.AddWithValue("@Offset", offset);
                    cmd.Parameters.AddWithValue("@Fetch", fetch);

                    conn.Open();
                    var table = new DataTable();
                    adapter.Fill(table);

                    foreach (DataRow row in table.Rows)
                    {
                        var lastEventTime = row.Field<DateTime?>("LastEventTime") ?? DateTime.MinValue;
                        var lastEventType = row["LastEventType"]?.ToString();
                        string status = "Bilinmiyor";

                        if (inactiveThreshold.HasValue && lastEventTime < inactiveThreshold.Value)
                         {
                             status = "Hareketsiz";
                         }
                         else if (string.Equals(lastEventType, "Giriş", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(lastEventType, "Entry", StringComparison.OrdinalIgnoreCase))
                         {
                             status = "İçeride";
                         }
                         else if (string.Equals(lastEventType, "Çıkış", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(lastEventType, "Exit", StringComparison.OrdinalIgnoreCase))
                         {
                             status = "Dışarıda";
                         }

                        // Check if this is an unknown vehicle (not in TabloAbone)
                         bool isUnknown = string.IsNullOrWhiteSpace(row["OwnerName"]?.ToString());
                         
                         result.Add(new VehicleReportRow
                         {
                             PlateNumber = row["PlateNumber"]?.ToString(),
                             OwnerName = row["OwnerName"]?.ToString(),
                            OwnerSurname = row["OwnerSurname"]?.ToString(),
                            OwnerPhone = row["OwnerPhone"]?.ToString(),
                            VehicleBrand = VehicleLocalizationHelper.TranslateVehicleType(row["VehicleBrand"]?.ToString()),
                            VehicleModel = row["VehicleModel"]?.ToString(),
                            VehicleColor = VehicleLocalizationHelper.TranslateColor(row["VehicleColor"]?.ToString()),
                            GroupName = row["GroupName"]?.ToString(),
                            BlockName = row["BlockName"]?.ToString(),
                            ApartmentNumber = row["ApartmentNumber"]?.ToString(),
                            Gender = row["Gender"]?.ToString(),
                            CreatedBy = row["CreatedBy"]?.ToString(),
                            Info = row["Info"]?.ToString(),
                            LastEventTime = lastEventTime,
                            VehicleStatus = status,
                            VehicleImagePath = row["VehicleImagePath"]?.ToString(),
                            PlateImagePath = row["PlateImagePath"]?.ToString(),
                            IsUnknownVehicle = isUnknown
                        });
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Rapor veri çekme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Rapor veri çekme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Rapor veri null değeri hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return result;
        }

        private void DgvReport_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvReport.Rows.Count == 0)
                return;

            try
            {
                // Önce VehicleImagePath'i dene, yoksa PlateImagePath'i kullan
                var vehiclePath = ImagePathHelper.ResolveExistingPath(dgvReport.Rows[e.RowIndex].Cells["VehicleImagePathColumn"].Value?.ToString());
                var platePath = ImagePathHelper.ResolveExistingPath(dgvReport.Rows[e.RowIndex].Cells["PlateImagePathColumn"].Value?.ToString());

                if (!string.IsNullOrWhiteSpace(vehiclePath))
                {
                    ShowVehicleImage(vehiclePath);
                }
                else if (!string.IsNullOrWhiteSpace(platePath))
                {
                    ShowVehicleImage(platePath);
                }
                else
                {
                    picVehicle.Image = null;
                }
            }
            catch (System.IO.FileNotFoundException ex)
            {
                picVehicle.Image = null;
            }
            catch (System.IO.IOException ex)
            {
                picVehicle.Image = null;
            }
            catch (System.ArgumentException ex)
            {
                picVehicle.Image = null;
            }
        }

        private async void ShowVehicleImage(string path)
        {
            picVehicle.Image = null;
            if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
                return;

            try
            {
                await Services.ImageLoadingService.LoadImageAsync(picVehicle, path, ex =>
                {
                    System.Diagnostics.Debug.WriteLine($"[InsideOutsideVehicleReportForm.ShowVehicleImage] Error: {ex.Message}");
                });
            }
            catch (System.IO.FileNotFoundException fileEx)
            {
                System.Diagnostics.Debug.WriteLine($"[InsideOutsideVehicleReportForm.ShowVehicleImage] File not found: {fileEx.Message}");
            }
            catch (System.IO.IOException ioEx)
            {
                System.Diagnostics.Debug.WriteLine($"[InsideOutsideVehicleReportForm.ShowVehicleImage] IO Error: {ioEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[InsideOutsideVehicleReportForm.ShowVehicleImage] Unexpected: {ex.Message}");
            }
        }

        private void BtnAra_Click(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void TxtAra_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyFilters();
            }
        }

        private void TxtGridAra_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                BtnGridAra_Click(null, null);
            }
        }

        private void BtnGridAra_Click(object sender, EventArgs e)
        {
            string searchTerm = txtGridAra.Text?.Trim() ?? "";

            if (dgvReport.DataSource is List<VehicleReportRow> dataSource)
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    dgvReport.DataSource = dataSource;
                }
                else
                {
                    var filtered = dataSource.Where(row => MatchesSearch(row, searchTerm.ToLowerInvariant())).ToList();
                    dgvReport.DataSource = filtered;
                }
            }
        }

        private void ChkFilter_CheckedChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void ChkInsideUnknown_CheckedChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void BtnDisariAktar_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgvReport.Rows.Count == 0)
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
                    if (saveDialog.ShowDialog() == DialogResult.OK)
                    {
                        string ext = Path.GetExtension(saveDialog.FileName).ToLower();
                        bool includeImages = chkResimliRapor.Checked;

                        if (ext == ".xls" || ext == ".xlsx")
                        {
                            ExportToExcel(saveDialog.FileName, includeImages);
                        }
                        else if (ext == ".pdf")
                        {
                            ExportToPdf(saveDialog.FileName, includeImages);
                        }

                        MessageBox.Show($"Rapor başarıyla dışa aktarıldı:\n{saveDialog.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show($"Dışa aktarma dosya yazma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show($"Dışa aktarma erişim hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Dışa aktarma işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportToExcel(string filePath, bool includeImages)
        {
            var data = dgvReport.DataSource as List<VehicleReportRow>;
            if (data == null)
                data = new List<VehicleReportRow>();

            if (!includeImages)
            {
                var headers = new List<string>
                {
                    "Plaka",
                    "Adı",
                    "Soyadı",
                    "GSM",
                    "Marka",
                    "Model",
                    "Renk",
                    "Grup Adı",
                    "Blok",
                    "Daire",
                    "Cinsiyet",
                    "Bilgi",
                    "Kayıt Eden",
                    "Son Geçiş Tarihi",
                    "Araç Durumu"
                };

                var rows = new List<IList<string>>();
                foreach (var item in data)
                {
                    rows.Add(new List<string>
                    {
                        item.PlateNumber ?? "",
                        item.OwnerName ?? "",
                        item.OwnerSurname ?? "",
                        item.OwnerPhone ?? "",
                        VehicleLocalizationHelper.TranslateVehicleType(item.VehicleBrand ?? ""),
                        item.VehicleModel ?? "",
                        VehicleLocalizationHelper.TranslateColor(item.VehicleColor ?? ""),
                        item.GroupName ?? "",
                        item.BlockName ?? "",
                        item.ApartmentNumber ?? "",
                        item.Gender ?? "",
                        item.Info ?? "",
                        item.CreatedBy ?? "",
                        item.LastEventTimeText ?? "",
                        item.VehicleStatus ?? ""
                    });
                }

                ExcelReportExporter.ExportTable(filePath, "Rapor", "İçeride/Dışarıda Araç Raporu", headers, rows);
                return;
            }

            var cards = new List<ExcelImageCard>();
            foreach (var item in data)
            {
                var card = new ExcelImageCard
                {
                    Title = "Araç Bilgileri",
                    ImagePath = ImagePathHelper.ResolveExistingPath(item.VehicleImagePath) ?? ImagePathHelper.ResolveExistingPath(item.PlateImagePath)
                };

                card.Fields.Add(new ExcelCardField("Plaka", item.PlateNumber ?? ""));
                card.Fields.Add(new ExcelCardField("Durumu", item.VehicleStatus ?? ""));
                card.Fields.Add(new ExcelCardField("Tarih / Saat", item.LastEventTimeText ?? ""));
                card.Fields.Add(new ExcelCardField("Ad Soyad", $"{item.OwnerName ?? ""} {item.OwnerSurname ?? ""}".Trim()));
                card.Fields.Add(new ExcelCardField("Blok / Daire", $"{item.BlockName ?? ""} {item.ApartmentNumber ?? ""}".Trim()));
                card.Fields.Add(new ExcelCardField("Grup", item.GroupName ?? ""));
                card.Fields.Add(new ExcelCardField("Marka / Model", $"{VehicleLocalizationHelper.TranslateVehicleType(item.VehicleBrand ?? "")} {item.VehicleModel ?? ""}".Trim()));
                card.Fields.Add(new ExcelCardField("Renk", VehicleLocalizationHelper.TranslateColor(item.VehicleColor ?? "")));

                cards.Add(card);
            }

            ExcelReportExporter.ExportImageCardsTwoPerRow(filePath, "Rapor", "İçeride/Dışarıda Araç Raporu (Resimli)", "Plaka Tanıma Sistemi", cards);
        }

        private void ExportToPdf(string filePath, bool includeImages)
        {
            var data = dgvReport.DataSource as List<VehicleReportRow> ?? new List<VehicleReportRow>();

            if (!includeImages)
            {
                var headers = new List<string>
                {
                    "Plaka",
                    "Adı",
                    "Soyadı",
                    "GSM",
                    "Marka",
                    "Model",
                    "Renk",
                    "Grup",
                    "Blok",
                    "Daire",
                    "Cinsiyet",
                    "Bilgi",
                    "Kayıt Eden",
                    "Son Geçiş",
                    "Durum"
                };

                var rows = new List<IList<string>>();
                foreach (var item in data)
                {
                    rows.Add(new List<string>
                    {
                        item.PlateNumber ?? "",
                        item.OwnerName ?? "",
                        item.OwnerSurname ?? "",
                        item.OwnerPhone ?? "",
                        VehicleLocalizationHelper.TranslateVehicleType(item.VehicleBrand ?? ""),
                        item.VehicleModel ?? "",
                        VehicleLocalizationHelper.TranslateColor(item.VehicleColor ?? ""),
                        item.GroupName ?? "",
                        item.BlockName ?? "",
                        item.ApartmentNumber ?? "",
                        item.Gender ?? "",
                        item.Info ?? "",
                        item.CreatedBy ?? "",
                        item.LastEventTimeText ?? "",
                        item.VehicleStatus ?? ""
                    });
                }

                PdfReportExporter.ExportTable(filePath, "İçeride/Dışarıda Araç Raporu", headers, rows);
                return;
            }

            var cards = new List<ExcelImageCard>();
            foreach (var item in data)
            {
                var card = new ExcelImageCard
                {
                    Title = "Araç Bilgileri",
                    ImagePath = ImagePathHelper.ResolveExistingPath(item.VehicleImagePath) ?? ImagePathHelper.ResolveExistingPath(item.PlateImagePath)
                };

                card.Fields.Add(new ExcelCardField("Plaka", item.PlateNumber ?? ""));
                card.Fields.Add(new ExcelCardField("Durumu", item.VehicleStatus ?? ""));
                card.Fields.Add(new ExcelCardField("Tarih / Saat", item.LastEventTimeText ?? ""));
                card.Fields.Add(new ExcelCardField("Ad Soyad", $"{item.OwnerName ?? ""} {item.OwnerSurname ?? ""}".Trim()));
                card.Fields.Add(new ExcelCardField("Kapı Adı", "İçeride/Dışarıda"));
                card.Fields.Add(new ExcelCardField("Kapı Tipi", item.VehicleStatus ?? ""));
                card.Fields.Add(new ExcelCardField("Grup", item.GroupName ?? ""));
                card.Fields.Add(new ExcelCardField("Blok / Daire", $"{item.BlockName ?? ""} {item.ApartmentNumber ?? ""}".Trim()));
                card.Fields.Add(new ExcelCardField("Marka / Model", $"{VehicleLocalizationHelper.TranslateVehicleType(item.VehicleBrand ?? "")} {item.VehicleModel ?? ""}".Trim()));
                card.Fields.Add(new ExcelCardField("Renk", VehicleLocalizationHelper.TranslateColor(item.VehicleColor ?? "")));

                cards.Add(card);
            }

            PdfReportExporter.ExportImageCardsTwoPerRow(filePath, "İçeride/Dışarıda Araç Raporu (Resimli)", "Plaka Tanıma Sistemi", cards);
        }

        private void BtnYazdir_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgvReport.Rows.Count == 0)
                {
                    MessageBox.Show("Yazdıracak veri yok", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MessageBox.Show("Yazdırma işlemi henüz uygulanmadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Yazdırma işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ChkFilterleriTemizle_CheckedChanged(object sender, EventArgs e)
        {
            if (!chkFilterleriTemizle.Checked)
                return;

            chkInsideSubscribers.Checked = false;
            chkOutsideSubscribers.Checked = false;
            chkInactiveSubscribers.Checked = false;
            chkInsideUnknown.Checked = false;
            nudGunSayisi.Value = Math.Min(7, nudGunSayisi.Maximum);
            chkResimliRapor.Checked = false;
            txtGridAra.Text = string.Empty;
            chkFilterleriTemizle.Checked = false;
            
            // ✅ Cache temizle ve raporu yenile
            _allData.Clear();
            _unknownVehiclesData.Clear();
            _subscriberPageIndex = 0;
            _unknownPageIndex = 0;
            _displayLimit = LoadPageSize;
            
            LoadReport();
        }

        private List<VehicleReportRow> GetUnknownVehiclesData(int offset, int fetch)
        {
            var result = new List<VehicleReportRow>();

            // Get all unknown vehicles (not in TabloAbone subscriber list) from TabloGecis
            int days = (int)nudGunSayisi.Value;
            DateTime startDate = days > 0 ? DateTime.Now.AddDays(-days) : DateTime.MinValue;

            string query = @"
                ;WITH UnknownVehicles AS (
                    SELECT 
                        le.Plaka,
                        le.Tarihsaat AS LastEventTime,
                        le.Yon AS LastEventType,
                        le.VehicleImagePath,
                        le.PlateImagePath,
                        ROW_NUMBER() OVER (PARTITION BY le.Plaka ORDER BY le.Tarihsaat DESC) AS RowNum
                    FROM TabloGecis le WITH (NOLOCK)
                    LEFT JOIN TabloAbone ab WITH (NOLOCK) ON le.Plaka = ab.Plaka
                    WHERE ab.ID IS NULL -- Not in TabloAbone = Unknown vehicle
                      AND le.Tarihsaat >= @StartDate
                )
                SELECT
                    uv.Plaka,
                    uv.LastEventTime,
                    uv.LastEventType,
                    '' AS Info,
                    ISNULL(uv.VehicleImagePath, '') AS VehicleImagePath,
                    ISNULL(uv.PlateImagePath, '') AS PlateImagePath
                FROM UnknownVehicles uv
                WHERE uv.RowNum = 1 
                  AND uv.Plaka IS NOT NULL
                ORDER BY uv.LastEventTime DESC
                OFFSET @Offset ROWS FETCH NEXT @Fetch ROWS ONLY;";

            try
            {
                using (var conn = _db.GetConnection())
                using (var cmd = new SqlCommand(query, conn))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.AddWithValue("@StartDate", startDate);
                    cmd.Parameters.AddWithValue("@Offset", offset);
                    cmd.Parameters.AddWithValue("@Fetch", fetch);

                    conn.Open();
                    var table = new DataTable();
                    adapter.Fill(table);

                    foreach (DataRow row in table.Rows)
                    {
                        var lastEventTime = row.Field<DateTime?>("LastEventTime") ?? DateTime.MinValue;
                        var lastEventType = row["LastEventType"]?.ToString();
                        string status = "Bilinmiyor";

                        if (string.Equals(lastEventType, "GiriY", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(lastEventType, "Entry", StringComparison.OrdinalIgnoreCase))
                        {
                            status = "İçeride";
                        }
                        else if (string.Equals(lastEventType, "CikiY", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(lastEventType, "Exit", StringComparison.OrdinalIgnoreCase))
                        {
                            status = "Dışarıda";
                        }

                        result.Add(new VehicleReportRow
                         {
                             PlateNumber = row["Plaka"]?.ToString(),
                             OwnerName = "Tanımsız",
                             OwnerSurname = "",
                             OwnerPhone = "",
                             VehicleBrand = "",
                             VehicleModel = "",
                             VehicleColor = "",
                             GroupName = "",
                             BlockName = "",
                             ApartmentNumber = "",
                             Gender = "",
                             CreatedBy = "",
                             Info = row["Info"]?.ToString(),
                             LastEventTime = lastEventTime,
                             VehicleStatus = status,
                             VehicleImagePath = row["VehicleImagePath"]?.ToString() ?? "",
                             PlateImagePath = row["PlateImagePath"]?.ToString() ?? "",
                             IsUnknownVehicle = true
                         });
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Tanımsız araç veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Tanımsız araç işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Tanımsız araç null değeri hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return result;
        }

        private async void DgvReport_Scroll(object sender, ScrollEventArgs e)
        {
            try
            {
                if (_isLoadingMore)
                    return;

                if (dgvReport.RowCount == 0)
                    return;

                var firstDisplayed = dgvReport.FirstDisplayedScrollingRowIndex;
                if (firstDisplayed < 0)
                    return;

                var displayed = dgvReport.DisplayedRowCount(false);
                var lastDisplayed = firstDisplayed + displayed - 1;

                if (lastDisplayed < dgvReport.RowCount - 1)
                    return;

                await LoadMoreAsync();
            }
            catch
            {
                // ignore scroll errors
            }
        }

        private async Task LoadMoreAsync()
        {
            if (_isLoadingMore)
                return;

            _isLoadingMore = true;

            try
            {
                int days = (int)nudGunSayisi.Value;
                var nextSubscriberPage = _subscriberPageIndex + 1;
                var nextUnknownPage = _unknownPageIndex + 1;

                var subscriberOffset = nextSubscriberPage * LoadPageSize;
                var unknownOffset = nextUnknownPage * LoadPageSize;

                var subscribersTask = Task.Run(() => GetAllVehiclesData(days, subscriberOffset, LoadPageSize));
                var unknownTask = Task.Run(() => GetUnknownVehiclesData(unknownOffset, LoadPageSize));
                await Task.WhenAll(subscribersTask, unknownTask);

                var nextSubscribers = subscribersTask.Result;
                var nextUnknown = unknownTask.Result;

                if ((nextSubscribers == null || nextSubscribers.Count == 0) && (nextUnknown == null || nextUnknown.Count == 0))
                {
                    return;
                }

                if (nextSubscribers != null && nextSubscribers.Count > 0)
                {
                    _subscriberPageIndex = nextSubscriberPage;
                    _allData.AddRange(nextSubscribers);
                }

                if (nextUnknown != null && nextUnknown.Count > 0)
                {
                    _unknownPageIndex = nextUnknownPage;
                    _unknownVehiclesData.AddRange(nextUnknown);
                }

                _displayLimit += LoadPageSize;
                ApplyFilters();
            }
            finally
            {
                _isLoadingMore = false;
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
            catch
            {
                // ignore formatting errors
            }
        }

        private class VehicleReportRow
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
            public string CreatedBy { get; set; }
            public string Info { get; set; }
            public DateTime LastEventTime { get; set; }
            public string VehicleStatus { get; set; }
            public string VehicleImagePath { get; set; }
            public string PlateImagePath { get; set; }
            public bool IsUnknownVehicle { get; set; } = false;
            public bool HasSubscriberInfo => !IsUnknownVehicle && (!string.IsNullOrWhiteSpace(OwnerName) || !string.IsNullOrWhiteSpace(OwnerSurname));
            public string LastEventTimeText => LastEventTime == DateTime.MinValue ? string.Empty : LastEventTime.ToString("dd.MM.yyyy HH:mm:ss");
        }

        #region Sağ Tık Menüsü

        private void MnuGorunumuKaydet_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Görünüm kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MnuGorunumuSifirla_Click(object sender, EventArgs e)
        {
            LoadReport();
            MessageBox.Show("Görünüm sıfırlandı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MnuSecilenKaydiSil_Click(object sender, EventArgs e)
        {
            if (dgvReport.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen silmek istediğiniz kaydı seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedRow = dgvReport.SelectedRows[0];
            string plateNumber = selectedRow.Cells["PlateNumberColumn"].Value?.ToString();
            bool isUnknown = false;

            // VehicleReportRow'dan IsUnknownVehicle bilgisini al
            if (selectedRow.DataBoundItem is VehicleReportRow row)
            {
                isUnknown = row.IsUnknownVehicle;
            }

            var result = MessageBox.Show(
                $"'{plateNumber}' plakalı aracı silmek istediğinizden emin misiniz?",
                "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result != DialogResult.Yes) return;

            try
            {
                int deletedCount = 0;
                using (var conn = _db.GetConnection())
                {
                    conn.Open();

                    int count1 = 0, count2 = 0;
                    
                    // TabloTanimsizAraclar'dan sil (tablo yoksa atla)
                    try
                    {
                        var cmd1 = new SqlCommand("DELETE FROM TabloTanimsizAraclar WHERE Plaka = @Plaka", conn);
                        cmd1.Parameters.AddWithValue("@Plaka", plateNumber);
                        count1 = cmd1.ExecuteNonQuery();
                    }
                    catch (SqlException) { /* Tablo mevcut değilse atla */ }
                    
                    // TabloGecis'ten sil
                    var cmd2 = new SqlCommand("DELETE FROM TabloGecis WHERE Plaka = @Plaka", conn);
                    cmd2.Parameters.AddWithValue("@Plaka", plateNumber);
                    count2 = cmd2.ExecuteNonQuery();
                    
                    deletedCount = count1 + count2;
                    
                    if (deletedCount == 0)
                    {
                        MessageBox.Show($"Silinecek kayıt bulunamadı!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                // Raporu yenile - silinen kaydı çıkart
                MessageBox.Show($"'{plateNumber}' plakalı araç kaydı silindi ({deletedCount} kayıt).", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                _unknownVehiclesData.Clear();
                _subscriberPageIndex = 0;
                _unknownPageIndex = 0;
                _displayLimit = LoadPageSize;
                _allData.Clear();
                
                LoadReport();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Silme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Silme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MnuTumAraclariSil_Click(object sender, EventArgs e)
        {
            if (dgvReport.Rows.Count == 0)
            {
                MessageBox.Show("Silinecek kayıt bulunamadı!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"DİKKAT!\n\nListede görünen {dgvReport.Rows.Count} aracın tüm kayıtları silinecektir.\n\nBu işlem geri alınamaz!\n\nDevam etmek istiyor musunuz?",
                "Toplu Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            // İkinci onay
            var result2 = MessageBox.Show(
                "Bu işlemi gerçekten yapmak istediğinizden emin misiniz?",
                "Son Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result2 != DialogResult.Yes) return;

            try
            {
                int deletedCount = 0;
                var rowsToDelete = new List<int>();
                
                using (var conn = _db.GetConnection())
                {
                    conn.Open();

                    foreach (DataGridViewRow gridRow in dgvReport.Rows)
                    {
                        string plateNumber = gridRow.Cells["PlateNumberColumn"].Value?.ToString();
                        if (string.IsNullOrEmpty(plateNumber)) continue;

                        bool isUnknown = false;
                        if (gridRow.DataBoundItem is VehicleReportRow row)
                        {
                            isUnknown = row.IsUnknownVehicle;
                        }

                        // TabloGecis'ten sil
                        var cmd = new SqlCommand("DELETE FROM TabloGecis WHERE Plaka = @Plaka", conn);
                        cmd.Parameters.AddWithValue("@Plaka", plateNumber);
                        cmd.ExecuteNonQuery();
                        
                        // TabloTanimsizAraclar varsa oradan da sil
                        if (isUnknown)
                        {
                            try
                            {
                                var cmd2 = new SqlCommand("DELETE FROM TabloTanimsizAraclar WHERE Plaka = @Plaka", conn);
                                cmd2.Parameters.AddWithValue("@Plaka", plateNumber);
                                cmd2.ExecuteNonQuery();
                            }
                            catch (SqlException) { }
                        }
                        deletedCount++;
                        rowsToDelete.Add(gridRow.Index);
                    }
                }

                // Satırları ters sırada sil (yukarıdan aşağıya)
                for (int i = rowsToDelete.Count - 1; i >= 0; i--)
                {
                    dgvReport.Rows.RemoveAt(rowsToDelete[i]);
                }
                
                // Tüm cached verileri temizle
                _allData.Clear();
                _unknownVehiclesData.Clear();
                _subscriberPageIndex = 0;
                _unknownPageIndex = 0;
                _displayLimit = LoadPageSize;

                MessageBox.Show($"{deletedCount} araç kaydı başarıyla silindi!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                // Kayıt sayısını güncelle
                lblKayitSayisi.Text = $"Kayıt Sayısı : {dgvReport.Rows.Count}";
                
                if (dgvReport.Rows.Count == 0)
                {
                    picVehicle.Image = null;
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Toplu silme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Toplu silme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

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
                // Cache'leri temizle
                _allData.Clear();
                _unknownVehiclesData.Clear();
                _subscriberPageIndex = 0;
                _unknownPageIndex = 0;
                _displayLimit = LoadPageSize;
                
                // Raporu yeniden yükle
                LoadReport();
                
                System.Diagnostics.Debug.WriteLine($"[InsideOutsideVehicleReportForm] Report refreshed after plate edit: {oldPlate} → {newPlate}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[InsideOutsideVehicleReportForm.RefreshReportAfterPlateEdit] Error: {ex.Message}");
            }
        }
    }
}