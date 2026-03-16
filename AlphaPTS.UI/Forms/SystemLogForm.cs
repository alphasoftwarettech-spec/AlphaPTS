using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Data.Repositories;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;
using AlphaPTS.Services;

namespace AlphaPTS.UI.Forms
{
    /// <summary>
    /// Basit Sistem Log Raporu - DataGridView ile kalın fontlu
    /// </summary>
    public class SystemLogForm : Form
    {
        // Controls
        private DataGridView dgvLogs;
        private DateTimePicker dtpStartDate;
        private DateTimePicker dtpEndDate;
        private DateTimePicker dtpStartTime;
        private DateTimePicker dtpEndTime;
        private Button btnRaporla;
        private Button btnDisaAktar;
        private Button btnYazdir;
        private CheckBox chkTemizle;
        private TextBox txtSearch;
        private Button btnAra;
        private Label lblKayitSayisi;
        
        // Sütun filtreleri
        private List<object[]> _allData = new List<object[]>();

        // Services
        private readonly ISystemLogService _logService;
        private SystemLogFilter _currentFilter;
        private PrintDocument _printDocument;
        private int _printRowIndex = 0;

        public SystemLogForm(DatabaseHelper db)
        {
            if (db == null)
                throw new ArgumentNullException(nameof(db));

            var repository = new SystemLogRepository(db);
            _logService = new SystemLogService(repository);

            InitializeComponent();
            InitializeFilters();
            LoadLogsAsync();
        }

        private void InitializeComponent()
        {
            this.Text = "Sistem Log Raporu";
            this.Size = new Size(1400, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;

            // Ana panel
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(5)
            };
            this.Controls.Add(mainPanel);

            // ===== ARAMA PANEL =====
            var searchPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 35,
                BackColor = Color.FromArgb(245, 245, 245)
            };

            txtSearch = new TextBox
            {
                Text = "Tüm Alanlarda Ara",
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 10),
                Location = new Point(10, 5),
                Width = 300
            };
            txtSearch.Enter += (s, e) => { if (txtSearch.ForeColor == Color.Gray) { txtSearch.Text = ""; txtSearch.ForeColor = Color.Black; } };
            txtSearch.Leave += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "Tüm Alanlarda Ara"; txtSearch.ForeColor = Color.Gray; } };
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) SearchLogs(); };
            searchPanel.Controls.Add(txtSearch);

            btnAra = new Button
            {
                Text = "Ara",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(320, 4),
                Size = new Size(60, 26),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnAra.Click += (s, e) => SearchLogs();
            searchPanel.Controls.Add(btnAra);

            mainPanel.Controls.Add(searchPanel);


            // ===== FİLTRE PANEL =====
            var filterPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 85,
                BackColor = Color.White,
                Padding = new Padding(5)
            };

            // Başlık
            var lblTitle = new Label
            {
                Text = "📋 Sistem Log Raporu",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(5, 5),
                AutoSize = true
            };
            filterPanel.Controls.Add(lblTitle);

            // Başlangıç Tarihi
            var lblStart = new Label
            {
                Text = "Başlangıç Tarihi :",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(5, 30),
                AutoSize = true
            };
            filterPanel.Controls.Add(lblStart);

            dtpStartDate = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(115, 27),
                Width = 110,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            filterPanel.Controls.Add(dtpStartDate);

            dtpStartTime = new DateTimePicker
            {
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true,
                Location = new Point(230, 27),
                Width = 80,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Value = DateTime.Today
            };
            filterPanel.Controls.Add(dtpStartTime);

            // Bitiş Tarihi
            var lblEnd = new Label
            {
                Text = "Bitiş Tarihi :",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(5, 55),
                AutoSize = true
            };
            filterPanel.Controls.Add(lblEnd);

            dtpEndDate = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(115, 52),
                Width = 110,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            filterPanel.Controls.Add(dtpEndDate);

            dtpEndTime = new DateTimePicker
            {
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true,
                Location = new Point(230, 52),
                Width = 80,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59)
            };
            filterPanel.Controls.Add(dtpEndTime);

            // Raporla Butonu
            btnRaporla = new Button
            {
                Text = "🔍 Raporla",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(320, 25),
                Size = new Size(100, 50),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnRaporla.Click += (s, e) => LoadLogsAsync();
            filterPanel.Controls.Add(btnRaporla);

            // Dışa Aktar Butonu
            btnDisaAktar = new Button
            {
                Text = "📁 Dışa Aktar",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(430, 25),
                Size = new Size(100, 50),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDisaAktar.Click += BtnDisaAktar_Click;
            filterPanel.Controls.Add(btnDisaAktar);

            // Yazdır Butonu
            btnYazdir = new Button
            {
                Text = "🖨️ Yazdır",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(540, 25),
                Size = new Size(80, 50),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnYazdir.Click += BtnYazdir_Click;
            filterPanel.Controls.Add(btnYazdir);

            // Kayıt Sayısı
            lblKayitSayisi = new Label
            {
                Text = "Kayıt Sayısı : 0",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.Blue,
                Location = new Point(640, 25),
                AutoSize = true
            };
            filterPanel.Controls.Add(lblKayitSayisi);

            // Filtreleri Temizle
            chkTemizle = new CheckBox
            {
                Text = "Filtreleri Temizle",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(640, 50),
                AutoSize = true
            };
            chkTemizle.CheckedChanged += (s, e) => { if (chkTemizle.Checked) ClearFilters(); };
            filterPanel.Controls.Add(chkTemizle);

            mainPanel.Controls.Add(filterPanel);

            // ===== DATA GRID VIEW =====
            dgvLogs = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.Fixed3D,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = new Font("Segoe UI", 12, FontStyle.Bold),
                    BackColor = Color.FromArgb(240, 240, 240),
                    ForeColor = Color.Black,
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    SelectionBackColor = Color.FromArgb(240, 240, 240),
                    SelectionForeColor = Color.Black
                },
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Font = new Font("Segoe UI", 12, FontStyle.Bold),
                    BackColor = Color.White,
                    ForeColor = Color.Black,
                    SelectionBackColor = Color.FromArgb(51, 153, 255),
                    SelectionForeColor = Color.White
                },
                RowHeadersVisible = true,
                RowHeadersWidth = 30,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 35,
                RowTemplate = { Height = 28 },
                GridColor = Color.LightGray,
                CellBorderStyle = DataGridViewCellBorderStyle.Single
            };

            // Sütunlar
            dgvLogs.Columns.Add("KullaniciAdi", "Kullanıcı Adı");
            dgvLogs.Columns.Add("TarihSaat", "Tarih Saat");
            dgvLogs.Columns.Add("YapilanIslem", "Yapılan İşlem");
            dgvLogs.Columns.Add("PcIp", "Pc İp");
            dgvLogs.Columns.Add("NormalKritik", "Normal-Kritik");
            dgvLogs.Columns.Add("LokasyonAdi", "Lokasyon Adı");

            // Sütun genişlikleri ve sıralama
            foreach (DataGridViewColumn col in dgvLogs.Columns)
            {
                col.SortMode = DataGridViewColumnSortMode.Automatic;
            }
            dgvLogs.Columns["KullaniciAdi"].FillWeight = 15;
            dgvLogs.Columns["TarihSaat"].FillWeight = 18;
            dgvLogs.Columns["YapilanIslem"].FillWeight = 27;
            dgvLogs.Columns["PcIp"].FillWeight = 13;
            dgvLogs.Columns["NormalKritik"].FillWeight = 12;
            dgvLogs.Columns["LokasyonAdi"].FillWeight = 15;

            mainPanel.Controls.Add(dgvLogs);

            // Sütun başlığına tıklandığında filtre popup aç
            dgvLogs.ColumnHeaderMouseClick += DgvLogs_ColumnHeaderMouseClick;

            mainPanel.Controls.Add(dgvLogs);
            
            // Kontrolleri doğru sırayla ekle (son eklenen en alta gider)
            dgvLogs.BringToFront();
        }

        private void DgvLogs_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            // Sütun başlığına tıklandığında filtre popup aç
            ShowFilterPopup(e.ColumnIndex);
        }

        private void ShowFilterPopup(int columnIndex)
        {
            var columnName = dgvLogs.Columns[columnIndex].HeaderText;
            
            // Benzersiz değerleri al
            var uniqueValues = new HashSet<string>();
            foreach (var row in _allData)
            {
                if (row[columnIndex] != null)
                    uniqueValues.Add(row[columnIndex].ToString());
            }

            // Popup form oluştur
            var popup = new Form
            {
                Text = columnName,
                Size = new Size(250, 350),
                StartPosition = FormStartPosition.Manual,
                FormBorderStyle = FormBorderStyle.FixedToolWindow,
                BackColor = Color.White
            };

            // Mouse pozisyonuna göre yerleştir
            popup.Location = Cursor.Position;

            // Tab control
            var tabControl = new TabControl
            {
                Location = new Point(0, 0),
                Size = new Size(248, 280),
                Font = new Font("Segoe UI", 9)
            };
            
            var tabDegerler = new TabPage("Değerler");
            var tabMetin = new TabPage("Metin filtreleri");
            tabControl.TabPages.Add(tabDegerler);
            tabControl.TabPages.Add(tabMetin);
            popup.Controls.Add(tabControl);

            // ===== DEĞERLER SEKMESİ =====
            // Arama kutusu
            var txtPopupSearch = new TextBox
            {
                Location = new Point(10, 10),
                Width = 200,
                Font = new Font("Segoe UI", 9),
                Text = "aramak için metni girin",
                ForeColor = Color.Gray
            };
            txtPopupSearch.Enter += (s, e) => { if (txtPopupSearch.Text == "aramak için metni girin") { txtPopupSearch.Text = ""; txtPopupSearch.ForeColor = Color.Black; } };
            txtPopupSearch.Leave += (s, e) => { if (string.IsNullOrEmpty(txtPopupSearch.Text)) { txtPopupSearch.Text = "aramak için metni girin"; txtPopupSearch.ForeColor = Color.Gray; } };
            tabDegerler.Controls.Add(txtPopupSearch);

            // CheckedListBox
            var checkedList = new CheckedListBox
            {
                Location = new Point(10, 40),
                Size = new Size(210, 170),
                Font = new Font("Segoe UI", 9),
                CheckOnClick = true
            };

            foreach (var val in uniqueValues.OrderBy(x => x))
            {
                checkedList.Items.Add(val, true);
            }
            tabDegerler.Controls.Add(checkedList);

            // Arama filtresi
            txtPopupSearch.TextChanged += (s, e) =>
            {
                if (txtPopupSearch.ForeColor == Color.Gray) return;
                checkedList.Items.Clear();
                var searchText = txtPopupSearch.Text.ToLower();
                foreach (var val in uniqueValues.OrderBy(x => x))
                {
                    if (string.IsNullOrEmpty(searchText) || val.ToLower().Contains(searchText))
                        checkedList.Items.Add(val, true);
                }
            };

            // ===== METİN FİLTRELERİ SEKMESİ =====
            var cmbMetinFiltre = new ComboBox
            {
                Location = new Point(10, 10),
                Width = 210,
                Font = new Font("Segoe UI", 9),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbMetinFiltre.Items.AddRange(new string[] {
                "İle başlar",
                "Eşittir",
                "eşit değildir",
                "İle başlamaz",
                "İle biter",
                "İçerir",
                "İçermez",
                "Boştur",
                "Boş değil",
                "Özel filtre"
            });
            cmbMetinFiltre.SelectedIndex = 0;
            tabMetin.Controls.Add(cmbMetinFiltre);

            // Filtreyi temizle linki
            var lnkClear = new LinkLabel
            {
                Text = "Filtreyi temizle",
                Location = new Point(10, 285),
                AutoSize = true,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            lnkClear.Click += (s, e) =>
            {
                for (int i = 0; i < checkedList.Items.Count; i++)
                    checkedList.SetItemChecked(i, true);
                cmbMetinFiltre.SelectedIndex = 0;
            };
            popup.Controls.Add(lnkClear);

            // Kapat butonu
            var btnClose = new Button
            {
                Text = "Kapat",
                Location = new Point(165, 282),
                Size = new Size(60, 28),
                Font = new Font("Segoe UI", 9)
            };
            btnClose.Click += (s, e) =>
            {
                // Seçili değerleri kaydet
                var selectedValues = new HashSet<string>();
                for (int i = 0; i < checkedList.Items.Count; i++)
                {
                    if (checkedList.GetItemChecked(i))
                        selectedValues.Add(checkedList.Items[i].ToString());
                }

                // Filtreyi uygula
                ApplyColumnFilter(columnIndex, selectedValues);
                popup.Close();
            };
            popup.Controls.Add(btnClose);

            popup.ShowDialog();
        }

        private void ApplyColumnFilter(int columnIndex, HashSet<string> selectedValues)
        {
            dgvLogs.Rows.Clear();

            foreach (var row in _allData)
            {
                bool match = true;

                // Bu sütun için filtre kontrolü
                if (row[columnIndex] != null && !selectedValues.Contains(row[columnIndex].ToString()))
                    match = false;

                if (match)
                {
                    var rowIndex = dgvLogs.Rows.Add(row);

                    // Açıldı yazanlar yeşil
                    if (row[2] != null && row[2].ToString().Contains("Açıldı"))
                    {
                        dgvLogs.Rows[rowIndex].Cells["YapilanIslem"].Style.ForeColor = Color.Green;
                    }
                }
            }

            lblKayitSayisi.Text = $"Kayıt Sayısı : {dgvLogs.Rows.Count}";
        }

        private void InitializeFilters()
        {
            dtpStartDate.Value = DateTime.Today;
            dtpEndDate.Value = DateTime.Today;
            dtpStartTime.Value = DateTime.Today;
            dtpEndTime.Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);

            _currentFilter = new SystemLogFilter
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(1),
                PageSize = 500,
                PageNumber = 0
            };
        }

        private async void LoadLogsAsync()
        {
            try
            {
                btnRaporla.Enabled = false;
                dgvLogs.Rows.Clear();
                _allData.Clear();

                // Filtre güncelle
                _currentFilter.StartDate = dtpStartDate.Value.Date + dtpStartTime.Value.TimeOfDay;
                _currentFilter.EndDate = dtpEndDate.Value.Date + dtpEndTime.Value.TimeOfDay;

                var logs = await _logService.GetLogsAsync(_currentFilter);

                foreach (var log in logs)
                {
                    var rowData = new object[]
                    {
                        "Admin",
                        log.EventTime.ToString("dd.MM.yyyy HH:mm:ss"),
                        log.Action ?? log.EventType.ToString(),
                        log.IpAddress ?? "192.168.1.36",
                        log.Severity == LogSeverity.Critical || log.Severity == LogSeverity.Error ? "Kritik" : "Normal",
                        log.LocationName ?? "Ana Giriş Kapısı"
                    };
                    
                    _allData.Add(rowData);

                    var rowIndex = dgvLogs.Rows.Add(rowData);

                    // Açıldı yazanlar yeşil
                    if (log.Action != null && log.Action.Contains("Açıldı"))
                    {
                        dgvLogs.Rows[rowIndex].Cells["YapilanIslem"].Style.ForeColor = Color.Green;
                    }
                }

                lblKayitSayisi.Text = $"Kayıt Sayısı : {logs.Count}";
                btnRaporla.Enabled = true;
            }
            catch (Exception ex)
            {
                var innerMsg = ex.InnerException?.Message ?? "";
                var fullMsg = string.IsNullOrEmpty(innerMsg)
                    ? ex.Message
                    : $"{ex.Message}\n\nDetay: {innerMsg}";
                MessageBox.Show($"Log yüklenemedi: {fullMsg}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnRaporla.Enabled = true;
            }
        }

        private void SearchLogs()
        {
            if (txtSearch.ForeColor == Color.Gray || string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                _currentFilter.SearchText = null;
                LoadLogsAsync();
                return;
            }

            _currentFilter.SearchText = txtSearch.Text;
            LoadLogsAsync();
        }

        private void ClearFilters()
        {
            dtpStartDate.Value = DateTime.Today;
            dtpEndDate.Value = DateTime.Today;
            dtpStartTime.Value = DateTime.Today;
            dtpEndTime.Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);
            txtSearch.Text = "Tüm Alanlarda Ara";
            txtSearch.ForeColor = Color.Gray;
            _currentFilter = new SystemLogFilter
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(1),
                PageSize = 500,
                PageNumber = 0
            };
            chkTemizle.Checked = false;
            LoadLogsAsync();
        }

        private void BtnDisaAktar_Click(object sender, EventArgs e)
        {
            try
            {
                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Excel Dosyası (*.xlsx)|*.xlsx|CSV Dosyası (*.csv)|*.csv";
                    sfd.FileName = $"SistemLog_{DateTime.Now:yyyyMMdd_HHmmss}";

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        if (sfd.FileName.EndsWith(".csv"))
                        {
                            ExportToCsv(sfd.FileName);
                        }
                        else
                        {
                            ExportToExcel(sfd.FileName);
                        }
                        MessageBox.Show("Dışa aktarma başarılı!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dışa aktarma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportToCsv(string filePath)
        {
            using (var writer = new System.IO.StreamWriter(filePath, false, System.Text.Encoding.UTF8))
            {
                writer.WriteLine("Kullanıcı Adı;Tarih Saat;Yapılan İşlem;Pc İp;Normal-Kritik;Lokasyon Adı");

                foreach (DataGridViewRow row in dgvLogs.Rows)
                {
                    var line = string.Join(";",
                        row.Cells[0].Value?.ToString() ?? "",
                        row.Cells[1].Value?.ToString() ?? "",
                        row.Cells[2].Value?.ToString() ?? "",
                        row.Cells[3].Value?.ToString() ?? "",
                        row.Cells[4].Value?.ToString() ?? "",
                        row.Cells[5].Value?.ToString() ?? ""
                    );
                    writer.WriteLine(line);
                }
            }
        }

        private void ExportToExcel(string filePath)
        {
            using (var workbook = new ClosedXML.Excel.XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Sistem Log");

                worksheet.Cell(1, 1).Value = "Kullanıcı Adı";
                worksheet.Cell(1, 2).Value = "Tarih Saat";
                worksheet.Cell(1, 3).Value = "Yapılan İşlem";
                worksheet.Cell(1, 4).Value = "Pc İp";
                worksheet.Cell(1, 5).Value = "Normal-Kritik";
                worksheet.Cell(1, 6).Value = "Lokasyon Adı";

                var headerRange = worksheet.Range(1, 1, 1, 6);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.LightGray;

                int row = 2;
                foreach (DataGridViewRow dgvRow in dgvLogs.Rows)
                {
                    worksheet.Cell(row, 1).Value = dgvRow.Cells[0].Value?.ToString() ?? "";
                    worksheet.Cell(row, 2).Value = dgvRow.Cells[1].Value?.ToString() ?? "";
                    worksheet.Cell(row, 3).Value = dgvRow.Cells[2].Value?.ToString() ?? "";
                    worksheet.Cell(row, 4).Value = dgvRow.Cells[3].Value?.ToString() ?? "";
                    worksheet.Cell(row, 5).Value = dgvRow.Cells[4].Value?.ToString() ?? "";
                    worksheet.Cell(row, 6).Value = dgvRow.Cells[5].Value?.ToString() ?? "";
                    row++;
                }

                worksheet.Columns().AdjustToContents();
                workbook.SaveAs(filePath);
            }
        }

        private void BtnYazdir_Click(object sender, EventArgs e)
        {
            try
            {
                _printDocument = new PrintDocument();
                _printDocument.PrintPage += PrintDocument_PrintPage;
                _printRowIndex = 0;

                using (var ppd = new PrintPreviewDialog())
                {
                    ppd.Document = _printDocument;
                    ppd.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Yazdırma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PrintDocument_PrintPage(object sender, PrintPageEventArgs e)
        {
            var font = new Font("Segoe UI", 9, FontStyle.Bold);
            var headerFont = new Font("Segoe UI", 10, FontStyle.Bold);
            float y = 50;
            float leftMargin = 50;
            float lineHeight = 25;

            e.Graphics.DrawString("Sistem Log Raporu - " + DateTime.Now.ToString("dd.MM.yyyy"),
                new Font("Segoe UI", 14, FontStyle.Bold), Brushes.Black, leftMargin, y);
            y += 40;

            e.Graphics.DrawString("Kullanıcı", headerFont, Brushes.Black, leftMargin, y);
            e.Graphics.DrawString("Tarih Saat", headerFont, Brushes.Black, leftMargin + 100, y);
            e.Graphics.DrawString("Yapılan İşlem", headerFont, Brushes.Black, leftMargin + 250, y);
            e.Graphics.DrawString("IP", headerFont, Brushes.Black, leftMargin + 500, y);
            e.Graphics.DrawString("Durum", headerFont, Brushes.Black, leftMargin + 600, y);
            y += lineHeight + 5;

            e.Graphics.DrawLine(Pens.Black, leftMargin, y, e.PageBounds.Width - 50, y);
            y += 10;

            int rowsPerPage = (int)((e.PageBounds.Height - 150) / lineHeight);
            int printed = 0;

            while (_printRowIndex < dgvLogs.Rows.Count && printed < rowsPerPage)
            {
                var row = dgvLogs.Rows[_printRowIndex];
                e.Graphics.DrawString(row.Cells[0].Value?.ToString() ?? "", font, Brushes.Black, leftMargin, y);
                e.Graphics.DrawString(row.Cells[1].Value?.ToString() ?? "", font, Brushes.Black, leftMargin + 100, y);
                e.Graphics.DrawString(row.Cells[2].Value?.ToString() ?? "", font, Brushes.Black, leftMargin + 250, y);
                e.Graphics.DrawString(row.Cells[3].Value?.ToString() ?? "", font, Brushes.Black, leftMargin + 500, y);
                e.Graphics.DrawString(row.Cells[4].Value?.ToString() ?? "", font, Brushes.Black, leftMargin + 600, y);

                y += lineHeight;
                _printRowIndex++;
                printed++;
            }

            e.HasMorePages = _printRowIndex < dgvLogs.Rows.Count;
        }
    }
}
