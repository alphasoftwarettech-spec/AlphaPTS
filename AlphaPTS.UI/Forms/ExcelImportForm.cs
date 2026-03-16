using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Data.Repositories;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;
using AlphaPTS.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class ExcelImportForm : Form
    {
        private readonly DatabaseHelper _db;
        private readonly PlateRepository _plateRepository;
        private readonly SystemLogHelper _logHelper;
        private List<ImportPlateItem> _importItems = new List<ImportPlateItem>();
        private List<ImportPlateItem> _filteredItems = new List<ImportPlateItem>();
        private int _currentUserId = 1; // TODO: Get from session
        private string _currentUsername = "Admin"; // TODO: Get from session

        public ExcelImportForm()
        {
            _db = new DatabaseHelper();
            _plateRepository = new PlateRepository(_db);
            
            // Initialize logging
            var logRepository = new SystemLogRepository(_db);
            var logService = new SystemLogService(logRepository);
            _logHelper = new SystemLogHelper(logService);
            
            EnsurePlatesColumns();
            InitializeComponent();
            LoadTransitionGroups();
        }

        private void EnsurePlatesColumns()
        {
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();

                    var columns = new[]
                    {
                        "IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'CreatedDate') ALTER TABLE Plates ADD CreatedDate DATETIME DEFAULT GETDATE()",
                        "IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'UpdatedDate') ALTER TABLE Plates ADD UpdatedDate DATETIME DEFAULT GETDATE()",
                        "IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'OwnerPhone') ALTER TABLE Plates ADD OwnerPhone NVARCHAR(50)",
                        "IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'OwnerResidentName') ALTER TABLE Plates ADD OwnerResidentName NVARCHAR(100)",
                        "IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'VehicleStatus') ALTER TABLE Plates ADD VehicleStatus NVARCHAR(50) DEFAULT 'Belirsiz'",
                        "IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'VehicleBrand') ALTER TABLE Plates ADD VehicleBrand NVARCHAR(50)",
                        "IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'VehicleModel') ALTER TABLE Plates ADD VehicleModel NVARCHAR(50)"
                    };

                    foreach (var sql in columns)
                    {
                        try 
                        { 
                            new SqlCommand(sql, conn).ExecuteNonQuery(); 
                        } 
                        catch (System.Data.SqlClient.SqlException sqlEx)
                        {
                            // Sütun zaten mevcut veya diğer SQL hatası - devam et
                            System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.EnsurePlatesColumns] SQL Error (expected if column exists): {sqlEx.Number}");
                        }
                        catch (InvalidOperationException opEx)
                        {
                            // Bağlantı hatası
                            System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.EnsurePlatesColumns] InvalidOp: {opEx.Message}");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.EnsurePlatesColumns] Unexpected error: {ex.Message}");
                        }
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.EnsurePlatesColumns] Connection SQL Error: {sqlEx.Message}");
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.EnsurePlatesColumns] Connection InvalidOp: {opEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.EnsurePlatesColumns] Connection Error: {ex.Message}");
            }
        }

        private int? GetPlateIdByNumber(string plateNumber)
        {
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT ID FROM TabloAbone WHERE UPPER(Plaka) = UPPER(@PlateNumber)", conn))
                    {
                        cmd.Parameters.AddWithValue("@PlateNumber", plateNumber);
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                            return Convert.ToInt32(result);
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.GetPlateIdByNumber] SQL Error: {sqlEx.Message}");
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.GetPlateIdByNumber] InvalidOp: {opEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.GetPlateIdByNumber] Unexpected error: {ex.Message}");
            }
            return null;
        }

        private int? GetPlateIdByNumber(string plateNumber, SqlConnection conn, SqlTransaction transaction)
        {
            using (var cmd = new SqlCommand("SELECT ID FROM TabloAbone WHERE UPPER(Plaka) = UPPER(@PlateNumber)", conn, transaction))
            {
                cmd.Parameters.AddWithValue("@PlateNumber", plateNumber);
                var result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    return Convert.ToInt32(result);
            }
            return null;
        }

        private void LoadTransitionGroups()
        {
            try
            {
                cmbGecisGrubu.Items.Clear();
                cmbGecisGrubu.Items.Add(new ComboBoxItem { Id = 0, Name = "(Seçiniz)" });

                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT Id, Name FROM TransitionGroups WHERE IsActive = 1 ORDER BY Name", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            cmbGecisGrubu.Items.Add(new ComboBoxItem
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1)
                            });
                        }
                    }
                }

                cmbGecisGrubu.SelectedIndex = 0;
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.LoadTransitionGroups] SQL Error: {sqlEx.Message}");
                cmbGecisGrubu.Items.Clear();
                cmbGecisGrubu.Items.Add(new ComboBoxItem { Id = 0, Name = "(Seçiniz)" });
                cmbGecisGrubu.SelectedIndex = 0;
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.LoadTransitionGroups] InvalidOp: {opEx.Message}");
                cmbGecisGrubu.Items.Clear();
                cmbGecisGrubu.Items.Add(new ComboBoxItem { Id = 0, Name = "(Seçiniz)" });
                cmbGecisGrubu.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.LoadTransitionGroups] Unexpected error: {ex.Message}");
                cmbGecisGrubu.Items.Clear();
                cmbGecisGrubu.Items.Add(new ComboBoxItem { Id = 0, Name = "(Seçiniz)" });
                cmbGecisGrubu.SelectedIndex = 0;
            }
        }

        private void BtnSelectExcel_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Excel Dosyaları|*.xlsx;*.xls;*.csv;*.txt|Tüm Dosyalar|*.*";
                ofd.Title = "Excel Listesini Seç";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    LoadExcelFile(ofd.FileName);
                }
            }
        }

        private void LoadExcelFile(string filePath)
        {
            try
            {
                _importItems.Clear();
                string extension = Path.GetExtension(filePath).ToLower();
                List<string[]> rows = new List<string[]>();

                if (extension == ".xlsx" || extension == ".xls")
                {
                    rows = ReadExcelWithOleDb(filePath);
                }
                else
                {
                    rows = ReadTextFile(filePath);
                }

                if (rows.Count == 0)
                {
                    MessageBox.Show($"Dosyada veri bulunamadı!\n\nDosya formatı: {extension}\nLütfen plaka numaraları içeren bir Excel dosyası seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string vehicleStatus = "Belirsiz";
                if (rdoIcerde.Checked) vehicleStatus = "İçeride";
                else if (rdoDisarda.Checked) vehicleStatus = "Dışarıda";

                for (int i = 0; i < rows.Count; i++)
                {
                    var parts = rows[i];
                    if (parts.Length < 1) continue;

                    string plateNumber = parts[0].Trim().ToUpper().Replace(" ", "");
                    if (string.IsNullOrEmpty(plateNumber)) continue;
                    if (plateNumber.StartsWith("PLAKA") || plateNumber.StartsWith("PLATE")) continue;

                    var existing = _plateRepository.GetByPlateNumberAll(plateNumber);
                    bool alreadyExists = existing != null;

                    var item = new ImportPlateItem
                    {
                        PlateNumber = plateNumber,
                        OwnerName = parts.Length > 1 ? CleanValue(parts[1]) : "",
                        OwnerSurname = parts.Length > 2 ? CleanValue(parts[2]) : "",
                        Phone = parts.Length > 3 ? CleanValue(parts[3]) : "",
                        Brand = parts.Length > 4 ? CleanValue(parts[4]) : "",
                        Model = parts.Length > 5 ? CleanValue(parts[5]) : "",
                        Color = parts.Length > 6 ? CleanValue(parts[6]) : "",
                        Notes = parts.Length > 7 ? CleanValue(parts[7]) : "",
                        VehicleStatus = vehicleStatus,
                        AlreadyExists = alreadyExists,
                        WillImport = !alreadyExists || chkUpdateExisting.Checked
                    };

                    _importItems.Add(item);
                }

                _filteredItems = _importItems.ToList();
                RefreshGrid();
                UpdateRecordCount();

                MessageBox.Show($"{_importItems.Count} kayıt yüklendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.IO.FileNotFoundException ex)
            {
                MessageBox.Show($"Excel dosyası bulunamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show($"Excel dosya okuma hatası:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Excel İşleme hatası:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string CleanValue(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Trim().Replace("\"", "").Replace("'", "");
        }

        private List<string[]> ReadExcelWithOleDb(string filePath)
        {
            var rows = new List<string[]>();
            string extension = Path.GetExtension(filePath).ToLower();
            string connectionString;

            if (extension == ".xlsx")
                connectionString = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={filePath};Extended Properties='Excel 12.0 Xml;HDR=NO;IMEX=1'";
            else
                connectionString = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={filePath};Extended Properties='Excel 8.0;HDR=NO;IMEX=1'";

            try
            {
                using (var conn = new System.Data.OleDb.OleDbConnection(connectionString))
                {
                    conn.Open();
                    var schemaTable = conn.GetOleDbSchemaTable(System.Data.OleDb.OleDbSchemaGuid.Tables, null);
                    if (schemaTable == null || schemaTable.Rows.Count == 0) return rows;

                    string sheetName = schemaTable.Rows[0]["TABLE_NAME"].ToString();
                    using (var cmd = new System.Data.OleDb.OleDbCommand($"SELECT * FROM [{sheetName}]", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        bool isFirstRow = true;
                        while (reader.Read())
                        {
                            var row = new string[reader.FieldCount];
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                row[i] = reader[i]?.ToString() ?? "";
                            }

                            if (isFirstRow)
                            {
                                isFirstRow = false;
                                string firstCell = row[0].ToUpper().Trim();
                                if (firstCell.Contains("PLAKA") || firstCell.Contains("PLATE") || firstCell.Contains("ADI") || firstCell.Contains("AD"))
                                    continue;
                            }

                            if (!string.IsNullOrWhiteSpace(row[0]))
                                rows.Add(row);
                        }
                    }
                }
            }
            catch (System.IO.FileNotFoundException ex)
            {
                return ReadTextFile(filePath);
            }
            catch (System.IO.IOException ex)
            {
                return ReadTextFile(filePath);
            }

            return rows;
        }

        private List<string[]> ReadTextFile(string filePath)
        {
            var rows = new List<string[]>();

            var encodings = new[] { Encoding.UTF8, Encoding.GetEncoding("windows-1254"), Encoding.Default };
            string content = null;

            foreach (var encoding in encodings)
            {
                try
                {
                    content = File.ReadAllText(filePath, encoding);
                    if (!string.IsNullOrEmpty(content) && !content.Contains("�"))
                        break;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Encoding read attempt failed: {ex.Message}");
                }
            }

            if (string.IsNullOrEmpty(content)) return rows;

            if (content.Contains("<html") || content.Contains("<table") || content.Contains("<tr"))
            {
                return ParseHtmlTable(content);
            }

            var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            char delimiter = '\t';
            if (lines.Length > 0)
            {
                if (lines[0].Contains(';') && !lines[0].Contains('\t')) delimiter = ';';
                else if (lines[0].Contains(',') && !lines[0].Contains('\t') && !lines[0].Contains(';')) delimiter = ',';
            }

            bool isFirstRow = true;
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (line.TrimStart().StartsWith("<") || line.Contains("</")) continue;
                if (line.Contains("XMLNS") || line.Contains("xmlns")) continue;
                if (line.Contains("VARC_") || line.Contains("C_RGSZ")) continue;

                var parts = line.Split(delimiter);

                if (isFirstRow)
                {
                    isFirstRow = false;
                    string firstCell = parts[0].ToUpper().Trim();
                    if (firstCell.Contains("PLAKA") || firstCell.Contains("PLATE") || firstCell.Contains("ADI"))
                        continue;
                }

                string plateCandidate = parts[0].Trim().ToUpper().Replace(" ", "");
                if (IsValidPlate(plateCandidate))
                    rows.Add(parts);
            }

            return rows;
        }

        private List<string[]> ParseHtmlTable(string html)
        {
            var rows = new List<string[]>();

            try
            {
                int tableStart = html.IndexOf("<table", StringComparison.OrdinalIgnoreCase);
                if (tableStart < 0) tableStart = 0;

                string tableContent = html.Substring(tableStart);

                var rowMatches = System.Text.RegularExpressions.Regex.Matches(
                    tableContent,
                    @"<tr[^>]*>(.*?)</tr>",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);

                bool isFirstRow = true;
                foreach (System.Text.RegularExpressions.Match rowMatch in rowMatches)
                {
                    string rowContent = rowMatch.Groups[1].Value;

                    var cellMatches = System.Text.RegularExpressions.Regex.Matches(
                        rowContent,
                        @"<td[^>]*>(.*?)</td>",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);

                    if (cellMatches.Count == 0) continue;

                    var cells = new string[cellMatches.Count];
                    for (int i = 0; i < cellMatches.Count; i++)
                    {
                        string cellValue = cellMatches[i].Groups[1].Value;
                        cellValue = System.Text.RegularExpressions.Regex.Replace(cellValue, @"<[^>]+>", "");
                        cellValue = System.Net.WebUtility.HtmlDecode(cellValue);
                        cells[i] = cellValue.Trim();
                    }

                    if (isFirstRow)
                    {
                        isFirstRow = false;
                        string firstCell = cells[0].ToUpper();
                        if (firstCell.Contains("PLAKA") || firstCell.Contains("PLATE") || firstCell.Contains("AD"))
                            continue;
                    }

                    string plateCandidate = cells[0].Trim().ToUpper().Replace(" ", "");
                    if (IsValidPlate(plateCandidate))
                        rows.Add(cells);
                }
            }
            catch (System.IO.FileNotFoundException)
            {
                // Dosya bulunamadı - fonksiyon boş liste döner
            }
            catch (System.IO.IOException)
            {
                // Metin dosyası okuma hatası - fonksiyon boş liste döner
            }

            return rows;
        }

        private bool IsValidPlate(string plate)
        {
            if (string.IsNullOrWhiteSpace(plate)) return false;
            if (plate.Length < 5 || plate.Length > 12) return false;
            if (plate.Contains("XMLNS") || plate.Contains("HTTP") || plate.Contains("WWW")) return false;
            if (plate.Contains("VARC") || plate.Contains("RGSZ") || plate.Contains("ARRAY")) return false;
            if (plate.StartsWith("<") || plate.Contains("=")) return false;

            bool hasLetter = plate.Any(char.IsLetter);
            bool hasDigit = plate.Any(char.IsDigit);
            return hasLetter && hasDigit;
        }

        private void RefreshGrid()
        {
            dataGridView.Rows.Clear();

            string selectedGroupName = "";
            if (cmbGecisGrubu.SelectedItem is ComboBoxItem selectedGroup && selectedGroup.Id > 0)
            {
                selectedGroupName = selectedGroup.Name;
            }

            foreach (var item in _filteredItems)
            {
                int rowIndex = dataGridView.Rows.Add(
                    item.PlateNumber,
                    item.OwnerName,
                    item.OwnerSurname,
                    item.Phone,
                    item.Brand,
                    item.Model,
                    item.Color,
                    selectedGroupName,
                    item.Notes,
                    "Sistem",
                    DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
                    item.VehicleStatus,
                    item.AlreadyExists ? "Mevcut" : "Yeni"
                );

                if (item.AlreadyExists)
                {
                    dataGridView.Rows[rowIndex].DefaultCellStyle.BackColor = Color.LightYellow;
                }
            }
        }

        private void UpdateRecordCount()
        {
            lblRecordCount.Text = $"Kayıt Sayısı : {_filteredItems.Count}";
        }

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            string searchText = txtSearch.Text.Trim().ToLower();

            if (string.IsNullOrEmpty(searchText))
            {
                _filteredItems = _importItems.ToList();
            }
            else
            {
                _filteredItems = _importItems.Where(x =>
                    x.PlateNumber.ToLower().Contains(searchText) ||
                    x.OwnerName.ToLower().Contains(searchText) ||
                    x.OwnerSurname.ToLower().Contains(searchText) ||
                    x.Phone.ToLower().Contains(searchText) ||
                    x.Brand.ToLower().Contains(searchText) ||
                    x.Model.ToLower().Contains(searchText)
                ).ToList();
            }

            RefreshGrid();
            UpdateRecordCount();
        }

        private void BtnStartImport_Click(object sender, EventArgs e)
        {
            if (_importItems.Count == 0)
            {
                MessageBox.Show("Önce bir Excel dosyası seçin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (chkDeleteExisting.Checked)
            {
                var result = MessageBox.Show(
                    "DİKKAT!\n\nTüm mevcut aboneler silinecek ve sadece Excel'deki kayıtlar eklenecek.\n\nGeçiş logları ve ilişkili veriler de temizlenecektir.\n\nDevam etmek istiyor musunuz?",
                    "Uyarı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (result != DialogResult.Yes) return;

                try
                {
                    using (var conn = _db.GetConnection())
                    {
                        conn.Open();
                        // Foreign Key constraint'lerini geçici olarak kapat
                        new SqlCommand("ALTER TABLE TabloGecis NOCHECK CONSTRAINT ALL", conn).ExecuteNonQuery();
                        new SqlCommand("ALTER TABLE TabloplakaGecisGruplari NOCHECK CONSTRAINT ALL", conn).ExecuteNonQuery();

                        // Ilişkili tabloları temizle
                        new SqlCommand("DELETE FROM TabloplakaGecisGruplari", conn).ExecuteNonQuery();

                        // Abone tablosunu temizle (DİKKAT: Foreign key constraint'leri devre dışı)
                        new SqlCommand("DELETE FROM TabloAbone", conn).ExecuteNonQuery();

                        // Foreign Key constraint'lerini tekrar aç
                        new SqlCommand("ALTER TABLE TabloGecis CHECK CONSTRAINT ALL", conn).ExecuteNonQuery();
                        new SqlCommand("ALTER TABLE TabloplakaGecisGruplari CHECK CONSTRAINT ALL", conn).ExecuteNonQuery();
                    }
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    MessageBox.Show($"Silme veritabanı hatası: {ex.Message}\n\nForeign Key constraint'leri manuel olarak kontrol edin.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Silme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            string vehicleStatus = "Belirsiz";
            if (rdoIcerde.Checked) vehicleStatus = "İçeride";
            else if (rdoDisarda.Checked) vehicleStatus = "Dışarıda";

            int? transitionGroupId = null;
            if (cmbGecisGrubu.SelectedItem is ComboBoxItem selectedGroup && selectedGroup.Id > 0)
            {
                transitionGroupId = selectedGroup.Id;
            }

            int importCount = 0;
            int updateCount = 0;
            int skipCount = 0;
            string lastError = "";

            using (var conn = _db.GetConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var item in _importItems)
                        {
                            try
                            {
                                int? existingId = GetPlateIdByNumber(item.PlateNumber, conn, transaction);

                                if (existingId.HasValue)
                                {
                                    if (chkUpdateExisting.Checked)
                                    {
                                        var sql = @"UPDATE Plates SET 
                                            OwnerName = @OwnerName,
                                            OwnerResidentName = @OwnerSurname,
                                            OwnerPhone = @Phone,
                                            VehicleBrand = @Brand,
                                            VehicleModel = @Model,
                                            VehicleColor = @Color,
                                            Notes = @Notes,
                                            VehicleStatus = @VehicleStatus
                                            WHERE PlateNumber = @PlateNumber";

                                        using (var cmd = new SqlCommand(sql, conn, transaction))
                                        {
                                            cmd.Parameters.AddWithValue("@OwnerName", item.OwnerName ?? "");
                                            cmd.Parameters.AddWithValue("@OwnerSurname", item.OwnerSurname ?? "");
                                            cmd.Parameters.AddWithValue("@Phone", item.Phone ?? "");
                                            cmd.Parameters.AddWithValue("@Brand", item.Brand ?? "");
                                            cmd.Parameters.AddWithValue("@Model", item.Model ?? "");
                                            cmd.Parameters.AddWithValue("@Color", item.Color ?? "");
                                            cmd.Parameters.AddWithValue("@Notes", item.Notes ?? "");
                                            // VehicleStatus alanı TabloAbone'de yok
                                            cmd.Parameters.AddWithValue("@PlateNumber", item.PlateNumber);
                                            cmd.ExecuteNonQuery();
                                        }

                                        if (transitionGroupId.HasValue)
                                        {
                                            using (var delCmd = new SqlCommand($"DELETE FROM PlateTransitionGroups WHERE PlateId = {existingId.Value}", conn, transaction))
                                            {
                                                delCmd.ExecuteNonQuery();
                                            }
                                            var groupSql = @"INSERT INTO PlateTransitionGroups (PlateId, GroupId) VALUES (@PlateId, @GroupId)";
                                            using (var groupCmd = new SqlCommand(groupSql, conn, transaction))
                                            {
                                                groupCmd.Parameters.AddWithValue("@PlateId", existingId.Value);
                                                groupCmd.Parameters.AddWithValue("@GroupId", transitionGroupId.Value);
                                                groupCmd.ExecuteNonQuery();
                                            }
                                        }
                                        updateCount++;
                                    }
                                    else
                                    {
                                        skipCount++;
                                    }
                                }
                                else
                                {
                                    var sql = @"INSERT INTO TabloAbone 
                                        (Plaka, Adi, Soyadi, Gsm, Marka, Model, Renk, Bilgi, Aktif, OlusturmaTarihi, GuncellemeTarihi)
                                        VALUES 
                                        (@PlateNumber, @OwnerName, @OwnerSurname, @Phone, @Brand, @Model, @Color, @Notes, 1, GETDATE(), GETDATE());
                                        SELECT SCOPE_IDENTITY();";

                                    int newPlateId = 0;
                                    using (var cmd = new SqlCommand(sql, conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@PlateNumber", item.PlateNumber);
                                        cmd.Parameters.AddWithValue("@OwnerName", item.OwnerName ?? "");
                                        cmd.Parameters.AddWithValue("@OwnerSurname", item.OwnerSurname ?? "");
                                        cmd.Parameters.AddWithValue("@Phone", item.Phone ?? "");
                                        cmd.Parameters.AddWithValue("@Brand", item.Brand ?? "");
                                        cmd.Parameters.AddWithValue("@Model", item.Model ?? "");
                                        cmd.Parameters.AddWithValue("@Color", item.Color ?? "");
                                        cmd.Parameters.AddWithValue("@Notes", item.Notes ?? "");
                                                                                    // VehicleStatus alanı TabloAbone'de yok
                                        var result = cmd.ExecuteScalar();
                                        if (result != null && result != DBNull.Value)
                                            newPlateId = Convert.ToInt32(result);
                                    }

                                    if (transitionGroupId.HasValue && newPlateId > 0)
                                    {
                                        var groupSql = @"INSERT INTO PlateTransitionGroups (PlateId, GroupId) VALUES (@PlateId, @GroupId)";
                                        using (var groupCmd = new SqlCommand(groupSql, conn, transaction))
                                        {
                                            groupCmd.Parameters.AddWithValue("@PlateId", newPlateId);
                                            groupCmd.Parameters.AddWithValue("@GroupId", transitionGroupId.Value);
                                            groupCmd.ExecuteNonQuery();
                                        }
                                    }
                                    importCount++;
                                }
                            }
                            catch (System.Data.SqlClient.SqlException ex)
                            {
                                lastError = ex.Message;
                                skipCount++;
                            }
                            catch (InvalidOperationException ex)
                            {
                                lastError = ex.Message;
                                skipCount++;
                            }
                        }
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }

            int totalPlates = 0;
            try
            {
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    var result = new SqlCommand("SELECT COUNT(*) FROM TabloAbone", conn).ExecuteScalar();
                    totalPlates = Convert.ToInt32(result);
                }
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.BtnStartImport_Click] SQL Count Error: {sqlEx.Message}");
                totalPlates = 0;
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.BtnStartImport_Click] InvalidOp Count Error: {opEx.Message}");
                totalPlates = 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ExcelImportForm.BtnStartImport_Click] Count Error: {ex.Message}");
                totalPlates = 0;
            }

            string message = $"İçe aktarma tamamlandı!\n\nYeni eklenen: {importCount}\nGüncellenen: {updateCount}\nAtlanan: {skipCount}\n\nToplam abone sayısı: {totalPlates}";
            if (!string.IsNullOrEmpty(lastError) && skipCount > 0)
            {
                message += $"\n\nSon hata: {lastError}";
            }
            
            // 📝 LOG: Excel import tamamlandı
            if (importCount > 0 || updateCount > 0)
            {
                _logHelper.LogReportGenerated(
                    userId: _currentUserId,
                    username: _currentUsername,
                    reportType: $"Excel Import: {importCount} yeni, {updateCount} güncellenen, {skipCount} atlanan"
                );
            }
            
            MessageBox.Show(message, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

            if (importCount > 0 || updateCount > 0)
                this.DialogResult = DialogResult.OK;
            else
                this.DialogResult = DialogResult.Cancel;
        }

        private class ImportPlateItem
        {
            public string PlateNumber { get; set; }
            public string OwnerName { get; set; }
            public string OwnerSurname { get; set; }
            public string Phone { get; set; }
            public string Brand { get; set; }
            public string Model { get; set; }
            public string Color { get; set; }
            public string Notes { get; set; }
            public string VehicleStatus { get; set; }
            public bool AlreadyExists { get; set; }
            public bool WillImport { get; set; }
        }

        private class ComboBoxItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public override string ToString() => Name;
        }
    }
}
