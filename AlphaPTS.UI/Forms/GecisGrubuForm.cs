using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class GecisGrubuForm : Form
    {
        private readonly string _connectionString;
        private int _currentGroupId = 0;

        private TextBox txtGroupName;
        private NumericUpDown numMaxVehicles, numSharedGroupId;
        private CheckBox chkCapacity, chkHistorical;
        private RadioButton rbAllow, rbDeny;
        private DateTimePicker dtpStart, dtpEnd;
        private CheckBox chkExitHistorical, chkExitTimeControl;

        private DataGridView dgvCameras;
        private CheckBox[] chkDays = new CheckBox[7];
        private DateTimePicker[] dtpStart7 = new DateTimePicker[7];
        private DateTimePicker[] dtpEnd7 = new DateTimePicker[7];

        private DataGridView dgvGroups;
        private RadioButton rbAllGroups;
        private RadioButton rbSelectedGroup;

        private enum VehicleLocationStatus
        {
            Unknown,
            Inside,
            Outside
        }

        public GecisGrubuForm(string connectionString)
        {
            _connectionString = connectionString;
            InitializeUI();
            WireVehicleStatusControls();
            LoadCameras();
            LoadGroups();
        }

        private void InitializeUI()
        {
            this.Text = "🎫 Geçiş Grubu Tanımlama ve Yetkilendirme Formu";
            this.Size = new Size(1500, 900);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9, FontStyle.Regular);

            // ANA LAYOUT
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                Padding = new Padding(10)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 350F)); // Sol
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 450F)); // Orta
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));  // Sağ (genişleyecek)
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 360F));       // Üst
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            mainLayout.Controls.Add(CreateLeftPanel(), 0, 0);

            var cameraPanel = CreateCameraPanel();
            cameraPanel.Location = new Point(360, 0); // Sabit pozisyon
            mainLayout.Controls.Add(cameraPanel, 1, 0);

            mainLayout.Controls.Add(CreateDaysPanel(), 2, 0);

            var listPanel = CreateListPanel();
            mainLayout.Controls.Add(listPanel, 0, 1);
            mainLayout.SetColumnSpan(listPanel, 3);

            this.Controls.Add(mainLayout);
        }

        private GroupBox CreateLeftPanel()
        {
            var panel = new GroupBox
            {
                Text = "📝 Yeni Geçiş Grubu Tanımlama",
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 11,
                AutoSize = true,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            for (int r = 0; r < 11; r++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            }

            var normalFont = new Font("Segoe UI", 10F, FontStyle.Bold);
            var labelFont = new Font("Segoe UI", 10F, FontStyle.Bold);
            int row = 0;

            layout.Controls.Add(new Label { Text = "Grup Adı:", Font = labelFont, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 5, 0, 0) }, 0, row);
            txtGroupName = new TextBox { Dock = DockStyle.Fill, Font = normalFont, Margin = new Padding(0, 3, 0, 0) };
            layout.Controls.Add(txtGroupName, 1, row++);

            layout.Controls.Add(new Label { Text = "Max Araç Sa.:", Font = labelFont, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            var pnl1 = new FlowLayoutPanel { Dock = DockStyle.Fill };
            numMaxVehicles = new NumericUpDown { Width = 100, Maximum = 999, Font = normalFont };
            pnl1.Controls.Add(numMaxVehicles);
            pnl1.Controls.Add(new Label { Text = "(0:Sınırsız)", ForeColor = Color.Gray, Font = new Font("Segoe UI", 8), Padding = new Padding(5, 3, 0, 0) });
            layout.Controls.Add(pnl1, 1, row++);

            layout.Controls.Add(new Label { Text = "Ortak Grup ID:", Font = labelFont, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            numSharedGroupId = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1, Maximum = 999, Value = 1, Font = normalFont };
            layout.Controls.Add(numSharedGroupId, 1, row++);

            chkCapacity = new CheckBox { Text = "Otopark Kapasitesini Değiştirme", Checked = true, Dock = DockStyle.Fill, Font = normalFont };
            layout.Controls.Add(chkCapacity, 1, row++);

            chkHistorical = new CheckBox { Text = "Tarih Bazlı Geçiş Aktif", Dock = DockStyle.Fill, Font = normalFont };
            chkHistorical.CheckedChanged += (s, e) =>
            {
                rbAllow.Enabled = chkHistorical.Checked;
                rbDeny.Enabled = chkHistorical.Checked;
                dtpStart.Enabled = chkHistorical.Checked;
                dtpEnd.Enabled = chkHistorical.Checked;
            };
            layout.Controls.Add(chkHistorical, 1, row++);

            layout.Controls.Add(new Label { Text = "Tarihsel Geçiş:", Font = labelFont, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            var pnlRadio = new FlowLayoutPanel { Dock = DockStyle.Fill };
            rbAllow = new RadioButton { Text = "Geçiş İzinli", Checked = true, Enabled = false, Font = normalFont };
            rbDeny = new RadioButton { Text = "Geçiş Yasak", Enabled = false, Font = normalFont };
            pnlRadio.Controls.AddRange(new Control[] { rbAllow, rbDeny });
            layout.Controls.Add(pnlRadio, 1, row++);

            layout.Controls.Add(new Label { Text = "Başlangıç Tarihi:", Font = labelFont, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            dtpStart = new DateTimePicker { Dock = DockStyle.Fill, Enabled = false, Format = DateTimePickerFormat.Short, Font = normalFont };
            layout.Controls.Add(dtpStart, 1, row++);

            layout.Controls.Add(new Label { Text = "Bitiş Tarihi:", Font = labelFont, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            dtpEnd = new DateTimePicker { Dock = DockStyle.Fill, Enabled = false, Format = DateTimePickerFormat.Short, Font = normalFont };
            dtpEnd.Value = DateTime.Now.AddMonths(1);
            layout.Controls.Add(dtpEnd, 1, row++);

            chkExitHistorical = new CheckBox { Text = "Çıkışta Tarihsel Engelleme Yapma", Dock = DockStyle.Fill, Font = normalFont, ForeColor = Color.Green };
            layout.Controls.Add(chkExitHistorical, 1, row++);

            chkExitTimeControl = new CheckBox { Text = "Çıkış Kapısında Gün ve Zaman Kontrolü Yapma", Dock = DockStyle.Fill, Font = normalFont, ForeColor = Color.Green };
            layout.Controls.Add(chkExitTimeControl, 1, row++);

            panel.Controls.Add(layout);
            return panel;
        }

        private GroupBox CreateCameraPanel()
        {
            var panel = new GroupBox
            {
                Text = "📹 Geçiş Noktası ve Zaman Kontrolü",
                Dock = DockStyle.None, // Sabit boyut için
                Padding = new Padding(10),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Width = 370, // Kırmızı alana kadar küçültüldü
                Height = 210,
                AutoSize = false
            };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 200F)); // Fixed height instead of percent
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));

            // Header
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.FromArgb(220, 230, 240) };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60F));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310F)); // Kırmızı alana uyumlandırıldı
            header.Controls.Add(new Label { Text = "Aktif", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 10, FontStyle.Bold) }, 0, 0);
            header.Controls.Add(new Label { Text = "ID", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 10, FontStyle.Bold) }, 1, 0);
            header.Controls.Add(new Label { Text = "Geçiş Noktası", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold) }, 2, 0);
            layout.Controls.Add(header, 0, 0);

            dgvCameras = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, // No auto-sizing
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ScrollBars = ScrollBars.Vertical, // Only vertical scroll
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            var chkCol = new DataGridViewCheckBoxColumn { Name = "Aktif", HeaderText = "", Width = 60 };
            dgvCameras.Columns.Add(chkCol);
            dgvCameras.Columns.Add("ID", "ID");
            dgvCameras.Columns.Add("GeçişNoktası", "Geçiş Noktası");
            dgvCameras.Columns["ID"].Width = 80;
            dgvCameras.Columns["ID"].ReadOnly = true;
            dgvCameras.Columns["ID"].Visible = false;
            dgvCameras.Columns["GeçişNoktası"].Width = 310; // Updated to match header
            dgvCameras.Columns["GeçişNoktası"].ReadOnly = true;

            layout.Controls.Add(dgvCameras, 0, 1);

            var info = new Label
            {
                Text = "✓ işaretli kameralar bu grup için geçiş noktası olarak eklenecektir.",
                Dock = DockStyle.Fill,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 8, FontStyle.Italic)
            };
            layout.Controls.Add(info, 0, 2);

            panel.Controls.Add(layout);
            return panel;
        }

        private Panel CreateDaysPanel()
        {
            var panel = new Panel { Dock = DockStyle.Fill };

            // SAĞ: Büyük Butonlar Alt Alta
            var btnYeni = CreateRoundButton("🗂️\nYeni", Color.FromArgb(0, 150, 136));
            btnYeni.Click += BtnNew_Click;
            btnYeni.Location = new Point(400, 10);

            var btnKaydet = CreateRoundButton("✓\nKaydet", Color.FromArgb(40, 167, 69));
            btnKaydet.Click += BtnSave_Click;
            btnKaydet.Location = new Point(400, 75);

            var btnSil = CreateRoundButton("✖\nSil", Color.FromArgb(220, 53, 69));
            btnSil.Click += BtnDelete_Click;
            btnSil.Location = new Point(400, 140);

            panel.Controls.AddRange(new Control[] { btnYeni, btnKaydet, btnSil });

            // Günlük Zaman Kontrolü (Sol tarafta, geniş)
            var grpDays = new GroupBox
            {
                Text = "📅 Günlük Zaman Kontrolü",
                Location = new Point(50, 10),
                Size = new Size(330, 270),
                Padding = new Padding(3),
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 7,
                AutoSize = false,
                Padding = new Padding(2)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F)); // Gün isimleri için daha geniş
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F)); // Başlangıç saati
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F)); // Bitiş saati

            for (int r = 0; r < 7; r++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            }

            string[] days = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };
            var dayFont = new Font("Segoe UI", 10F, FontStyle.Bold);

            for (int i = 0; i < 7; i++)
            {
                chkDays[i] = new CheckBox
                {
                    Text = days[i],
                    Font = dayFont,
                    AutoSize = true,
                    Padding = new Padding(2, 3, 0, 3)
                };
                layout.Controls.Add(chkDays[i], 0, i);

                dtpStart7[i] = new DateTimePicker
                {
                    Width = 105,
                    Height = 25,
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "HH:mm:ss",
                    ShowUpDown = true,
                    Value = DateTime.Today,
                    Font = dayFont,
                    Dock = DockStyle.Fill
                };
                layout.Controls.Add(dtpStart7[i], 1, i);

                dtpEnd7[i] = new DateTimePicker
                {
                    Width = 105,
                    Height = 25,
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "HH:mm:ss",
                    ShowUpDown = true,
                    Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59),
                    Font = dayFont,
                    Dock = DockStyle.Fill
                };
                layout.Controls.Add(dtpEnd7[i], 2, i);
            }

            grpDays.Controls.Add(layout);
            panel.Controls.Add(grpDays);
            return panel;
        }

        private GroupBox CreateListPanel()
        {
            var grp = new GroupBox
            {
                Text = "📋 Mevcut Gruplar Listesi",
                Dock = DockStyle.Fill,
                Padding = new Padding(5),
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            var topPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 35, Padding = new Padding(5, 5, 0, 0) };
            var txtSearch = new TextBox { Width = 250, Margin = new Padding(0, 1, 3, 0) };
            var btnSearch = new Button { Text = "Ara", Width = 80, Height = 22, Margin = new Padding(0, 1, 0, 0) };
            topPanel.Controls.Add(new Label { Text = "Tüm Alanlarda Ara:", AutoSize = true, Padding = new Padding(1, 2, 5, 0) });
            topPanel.Controls.Add(txtSearch);
            topPanel.Controls.Add(btnSearch);

            dgvGroups = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                ColumnHeadersVisible = true,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 50,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 0),
                Padding = new Padding(0, 10, 0, 0)
            };

            dgvGroups.Columns.Add("SıraNo", "Sıra No");
            dgvGroups.Columns.Add("GrupAdı", "Grup Adı");
            dgvGroups.Columns.Add("GrupİçiAraçS", "Grup İçi Araç S.");
            dgvGroups.Columns.Add("Bilgi", "Bilgi");
            dgvGroups.Columns.Add("ÇıkıştaTarihsel", "Çıkışta Tarihsel...");
            dgvGroups.Columns.Add("ÇıkışdaGünKo", "Çıkışda Gün Ko...");
            dgvGroups.Columns.Add("OrtakGrupID", "Ortak Grup ID");
            dgvGroups.Columns.Add("OtoparkKapasit", "Otopark Kapasiit...");

            dgvGroups.Columns["SıraNo"].Width = 60;

            // Başlıkları kalın ve büyük punto yap
            dgvGroups.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            dgvGroups.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            // Satır verilerini de kalın yap
            dgvGroups.DefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);

            dgvGroups.SelectionChanged += DgvGroups_SelectionChanged;

            var bottomPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(3) };

            var pnlFilter = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, Margin = new Padding(0, 5, 10, 0) };
            var rbAllGroups = new RadioButton { Text = "Tüm Grupların", AutoSize = true, Checked = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            var rbSelectedGroup = new RadioButton { Text = "Seçili Grubun", AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            pnlFilter.Controls.Add(rbAllGroups);
            pnlFilter.Controls.Add(rbSelectedGroup);
            bottomPanel.Controls.Add(pnlFilter);

            var btnGirisCikis = CreateIconButton("🔄 Giriş-Çıkış", Color.FromArgb(52, 152, 219));
            var btnAracIcerde = CreateIconButton("⬇️ Araçları İçerde", Color.FromArgb(46, 204, 113));
            var btnAracDisarda = CreateIconButton("⬆️ Araçları Dışarda", Color.FromArgb(241, 196, 15));
            var btnSeriGrup = CreateIconButton("📊 Seri Grup", Color.FromArgb(149, 165, 166));
            btnSeriGrup.Click += BtnSeriGrup_Click;
            var btnFiltre = CreateIconButton("🗑️ Filtre Bazlı Sil", Color.FromArgb(231, 76, 60));
            btnFiltre.Click += BtnFiltreSil_Click;
            var btnOzelTetik = CreateIconButton("⚡ Özel Tetik", Color.FromArgb(155, 89, 182));

            bottomPanel.Controls.AddRange(new Control[] { btnGirisCikis, btnAracIcerde, btnAracDisarda, btnSeriGrup, btnFiltre, btnOzelTetik });

            // DataGridView'i bir Panel içine al ki başlıklar görünsün
            var dgvPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(5, 60, 5, 5) };
            dgvGroups.Dock = DockStyle.Fill;
            dgvPanel.Controls.Add(dgvGroups);

            grp.Controls.Add(topPanel);
            grp.Controls.Add(dgvPanel);
            grp.Controls.Add(bottomPanel);
            return grp;
        }

        private void LoadCameras()
        {
            dgvCameras.Rows.Clear();
            try
            {
                var cameras = new List<KeyValuePair<int, string>>();
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloKamera (Turkish)
                    var cmd = new SqlCommand("SELECT ID, Adi FROM TabloKamera WHERE Aktif = 1 ORDER BY Adi", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader.GetInt32(0);
                            string name = reader.IsDBNull(1) ? "" : reader.GetString(1);
                            cameras.Add(new KeyValuePair<int, string>(id, name));
                        }
                    }
                }

                foreach (var cam in cameras
                             .OrderBy(c => GetCameraSortOrder(c.Value))
                             .ThenBy(c => c.Value ?? string.Empty, StringComparer.CurrentCultureIgnoreCase))
                {
                    dgvCameras.Rows.Add(false, cam.Key, cam.Value);
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Kamera yükleme veritabanı hatası: {ex.Message}", "Hata");
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Kamera yükleme işlemi hatası: {ex.Message}", "Hata");
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Kamera veritabanı null değeri hatası: {ex.Message}", "Hata");
            }
        }

        private static int GetCameraSortOrder(string cameraName)
        {
            if (string.IsNullOrWhiteSpace(cameraName))
                return 2;

            var upper = cameraName.Trim().ToUpperInvariant();
            if (upper.Contains("GİRİŞ") || upper.Contains("GIRIS") || upper.Contains("ENTRY"))
                return 0;
            if (upper.Contains("ÇIKIŞ") || upper.Contains("CIKIS") || upper.Contains("EXIT"))
                return 1;
            return 2;
        }

        private void LoadGroups()
        {
            dgvGroups.Rows.Clear();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloGecisGruplari (Turkish) - gerçek column adları
                    var cmd = new SqlCommand("SELECT ID, Adi, MaksimumAracSayisi, PaylasimliGrupID FROM TabloGecisGruplari WHERE Aktif = 1 ORDER BY ID DESC", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            dgvGroups.Rows.Add(
                                reader.GetInt32(0),
                                reader.GetString(1),
                                reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                                "",
                                "✓",
                                "✓",
                                reader.IsDBNull(3) ? 1 : reader.GetInt32(3),
                                "✓"
                            );
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Grup yükleme veritabanı hatası: {ex.Message}", "Hata");
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Grup yükleme işlemi hatası: {ex.Message}", "Hata");
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Grup veritabanı null değeri hatası: {ex.Message}", "Hata");
            }
        }

        private void DgvGroups_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvGroups.SelectedRows.Count == 0)
            {
                _currentGroupId = 0;
                ClearForm();
                return;
            }

            _currentGroupId = (int)dgvGroups.SelectedRows[0].Cells["SıraNo"].Value;

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // ✅ DÜZELTME: TabloGecisGruplari (Turkish) - gerçek column adları
                    var cmd = new SqlCommand("SELECT Adi, MaksimumAracSayisi, PaylasimliGrupID FROM TabloGecisGruplari WHERE ID = @id", conn);
                    cmd.Parameters.AddWithValue("@id", _currentGroupId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtGroupName.Text = reader.GetString(0);
                            numMaxVehicles.Value = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                            numSharedGroupId.Value = reader.IsDBNull(2) ? 1 : reader.GetInt32(2);
                        }
                    }

                    var cmdCam = new SqlCommand("SELECT CameraId FROM TransitionGroupCameras WHERE GroupId = @id AND IsActive = 1", conn);
                    cmdCam.Parameters.AddWithValue("@id", _currentGroupId);
                    var selectedCameras = new List<int>();
                    using (var reader = cmdCam.ExecuteReader())
                    {
                        while (reader.Read())
                            selectedCameras.Add(reader.GetInt32(0));
                    }

                    foreach (DataGridViewRow row in dgvCameras.Rows)
                    {
                        row.Cells["Aktif"].Value = selectedCameras.Contains((int)row.Cells["ID"].Value);
                    }
                }
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadCamerasForGroup SQL Error: {ex.Message}");
            }
        }

        private void BtnNew_Click(object sender, EventArgs e)
        {
            _currentGroupId = 0;
            dgvGroups.ClearSelection();
            ClearForm();
        }

        private void ClearForm()
        {
            txtGroupName.Clear();
            numMaxVehicles.Value = 0;
            numSharedGroupId.Value = 1;

            foreach (DataGridViewRow row in dgvCameras.Rows)
                row.Cells["Aktif"].Value = false;

            for (int i = 0; i < 7; i++)
            {
                chkDays[i].Checked = false;
                dtpStart7[i].Value = DateTime.Today;
                dtpEnd7[i].Value = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtGroupName.Text))
            {
                MessageBox.Show("Grup adı giriniz.", "Uyarı");
                return;
            }

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        int groupId = _currentGroupId;

                        if (groupId == 0)
                         {
                             // ✅ DÜZELTME: TabloGecisGruplari (Turkish) - gerçek column adları
                             var cmd = new SqlCommand(@"
                                 INSERT INTO TabloGecisGruplari (Adi, MaksimumAracSayisi, PaylasimliGrupID, KapasiteyeDahil, Aktif, OlusturmaTarihi, GuncellemeTarihi)
                                 VALUES (@name, @max, @shared, @cap, 1, GETDATE(), GETDATE()); SELECT CAST(SCOPE_IDENTITY() AS INT)", conn, tx);
                            cmd.Parameters.AddWithValue("@name", txtGroupName.Text);
                            cmd.Parameters.AddWithValue("@max", (int)numMaxVehicles.Value);
                            cmd.Parameters.AddWithValue("@shared", (int)numSharedGroupId.Value);
                            cmd.Parameters.AddWithValue("@cap", chkCapacity.Checked);
                            groupId = (int)cmd.ExecuteScalar();
                        }
                        else
                         {
                             // ✅ DÜZELTME: TabloGecisGruplari (Turkish) - gerçek column adları
                             var cmd = new SqlCommand(@"
                                 UPDATE TabloGecisGruplari SET Adi = @name, MaksimumAracSayisi = @max, PaylasimliGrupID = @shared, KapasiteyeDahil = @cap WHERE ID = @id", conn, tx);
                            cmd.Parameters.AddWithValue("@id", groupId);
                            cmd.Parameters.AddWithValue("@name", txtGroupName.Text);
                            cmd.Parameters.AddWithValue("@max", (int)numMaxVehicles.Value);
                            cmd.Parameters.AddWithValue("@shared", (int)numSharedGroupId.Value);
                            cmd.Parameters.AddWithValue("@cap", chkCapacity.Checked);
                            cmd.ExecuteNonQuery();
                        }

                        new SqlCommand($"DELETE FROM TransitionGroupCameras WHERE GroupId = {groupId}", conn, tx).ExecuteNonQuery();
                        foreach (DataGridViewRow row in dgvCameras.Rows)
                        {
                            if (row.Cells["Aktif"].Value != null && (bool)row.Cells["Aktif"].Value)
                            {
                                var cmd = new SqlCommand("INSERT INTO TransitionGroupCameras (GroupId, CameraId, IsActive, CreatedDate) VALUES (@gid, @cid, 1, GETDATE())", conn, tx);
                                cmd.Parameters.AddWithValue("@gid", groupId);
                                cmd.Parameters.AddWithValue("@cid", (int)row.Cells["ID"].Value);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        new SqlCommand($"DELETE FROM TransitionGroupSchedules WHERE GroupId = {groupId}", conn, tx).ExecuteNonQuery();
                        for (int i = 0; i < 7; i++)
                        {
                            if (chkDays[i].Checked)
                            {
                                int dayOfWeek = (i == 6) ? 0 : i + 1;
                                var cmd = new SqlCommand("INSERT INTO TransitionGroupSchedules (GroupId, DayOfWeek, StartTime, EndTime, IsActive, CreatedDate) VALUES (@gid, @day, @start, @end, 1, GETDATE())", conn, tx);
                                cmd.Parameters.AddWithValue("@gid", groupId);
                                cmd.Parameters.AddWithValue("@day", dayOfWeek);
                                cmd.Parameters.AddWithValue("@start", dtpStart7[i].Value.TimeOfDay);
                                cmd.Parameters.AddWithValue("@end", dtpEnd7[i].Value.TimeOfDay);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        MessageBox.Show("Kaydedildi!", "Başarılı");
                        LoadGroups();
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Grup kaydetme veritabanı hatası: {ex.Message}", "Hata");
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Grup kaydetme işlemi hatası: {ex.Message}", "Hata");
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Grup kaydetme parametre hatası: {ex.Message}", "Hata");
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Grup kaydetme null değeri hatası: {ex.Message}", "Hata");
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvGroups.SelectedRows.Count == 0)
            {
                MessageBox.Show("Grup seçiniz.", "Uyarı");
                return;
            }

            if (MessageBox.Show($"{dgvGroups.SelectedRows.Count} grup silinecek?", "Onay", MessageBoxButtons.YesNo) != DialogResult.Yes)
                return;

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    foreach (DataGridViewRow row in dgvGroups.SelectedRows)
                    {
                        int id = (int)row.Cells["SıraNo"].Value;
                        // İlişkili kayıtları temizle
                        // ✅ DÜZELTME: Turkish table names
                        new SqlCommand($"DELETE FROM TabloGecisGrubuKameralari WHERE GrupID = {id}", conn).ExecuteNonQuery();
                        new SqlCommand($"DELETE FROM TabloGecisGrubuZamanlari WHERE GrupID = {id}", conn).ExecuteNonQuery();
                        // Grubu tamamen sil
                        new SqlCommand($"DELETE FROM TabloGecisGruplari WHERE ID = {id}", conn).ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Silindi!", "Başarılı");
                LoadGroups();
                BtnNew_Click(null, null);
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Grup silme veritabanı hatası: {ex.Message}", "Hata");
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Grup silme işlemi hatası: {ex.Message}", "Hata");
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Grup silme null değeri hatası: {ex.Message}", "Hata");
            }
        }

        private void BtnFiltreSil_Click(object sender, EventArgs e)
        {
            if (dgvGroups.Rows.Count == 0)
            {
                MessageBox.Show("Silinecek kayıt yok.", "Uyarı");
                return;
            }

            if (MessageBox.Show("Listelenen TÜM geçiş grupları silinecek. Bu işlem geri alınamaz!\nOnaylıyor musunuz?", "Toplu Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = new SqlConnection(_connectionString))
                    {
                        conn.Open();
                        using (var tx = conn.BeginTransaction())
                        {
                            // Filtre mantığı: Eğer arama kutusu boşsa tümünü siler (IsActive=1 olanları)
                            // Eğer arama kutusu doluysa ve DataGridView filtrelenmişse, sadece DataGridView'deki ID'leri siler.
                            // Ancak burada basitlik adına DataGridView'deki tüm ID'leri toplayıp silelim.

                            foreach (DataGridViewRow row in dgvGroups.Rows)
                            {
                                int id = (int)row.Cells["SıraNo"].Value;

                                // İlişkili kayıtları sil
                                // ✅ DÜZELTME: Turkish table names
                                new SqlCommand($"DELETE FROM TabloGecisGrubuKameralari WHERE GrupID = {id}", conn, tx).ExecuteNonQuery();
                                new SqlCommand($"DELETE FROM TabloGecisGrubuZamanlari WHERE GrupID = {id}", conn, tx).ExecuteNonQuery();

                                // Grubu sil (DELETE komutu ile tamamen sil)
                                new SqlCommand($"DELETE FROM TabloGecisGruplari WHERE ID = {id}", conn, tx).ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                    }

                    MessageBox.Show("Tüm listelenen gruplar silindi.", "Başarılı");
                    LoadGroups(); // Listeyi yenile
                    BtnNew_Click(null, null); // Formu temizle
                }
                catch (SqlException ex)
                {
                    MessageBox.Show($"Toplu silme veritabanı hatası: {ex.Message}", "Hata");
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Toplu silme işlemi hatası: {ex.Message}", "Hata");
                }
                catch (System.Data.SqlTypes.SqlNullValueException ex)
                {
                    MessageBox.Show($"Toplu silme null değeri hatası: {ex.Message}", "Hata");
                }
            }
        }

        private Button CreateRoundButton(string text, Color bgColor)
        {
            var btn = new Button
            {
                Text = text,
                Width = 140,
                Height = 55,
                BackColor = bgColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.BorderColor = bgColor;

            // Biraz oval (rounded rectangle) şekil için GraphicsPath kullan
            using (var path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                int radius = 20; // Corner radius
                path.AddArc(0, 0, radius * 2, radius * 2, 180, 90);
                path.AddArc(btn.Width - radius * 2, 0, radius * 2, radius * 2, 270, 90);
                path.AddArc(btn.Width - radius * 2, btn.Height - radius * 2, radius * 2, radius * 2, 0, 90);
                path.AddArc(0, btn.Height - radius * 2, radius * 2, radius * 2, 90, 90);
                path.CloseFigure();
                btn.Region = new System.Drawing.Region(path);
            }

            return btn;
        }

        private void WireVehicleStatusControls()
        {
            // RadioButton ve buton referanslarını hiyerarşi üzerinden yakala
            WireVehicleStatusControlsRecursive(this);
        }

        private void WireVehicleStatusControlsRecursive(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is RadioButton rb)
                {
                    var text = rb.Text ?? string.Empty;
                    if (rbAllGroups == null && text.Contains("T\u00fcm"))
                        rbAllGroups = rb;
                    else if (rbSelectedGroup == null && text.Contains("Se\u00e7ili"))
                        rbSelectedGroup = rb;
                }
                else if (control is Button btn)
                {
                    var text = btn.Text ?? string.Empty;

                    // Giriş-Çıkış (Belirsiz)
                    if (text.Contains("Giri") && text.Contains("\u00e7\u0131k"))
                    {
                        btn.Click -= BtnGirisCikis_Click;
                        btn.Click += BtnGirisCikis_Click;
                    }
                    // Araçlar İçerde
                    else if (text.Contains("Ara") && (text.Contains("\u0130\u00e7") || text.Contains("icerde")))
                    {
                        btn.Click -= BtnAracIcerde_Click;
                        btn.Click += BtnAracIcerde_Click;
                    }
                    // Araçlar Dışarda
                    else if (text.Contains("Ara") && (text.Contains("D\u0131\u015f") || text.Contains("disarda")))
                    {
                        btn.Click -= BtnAracDisarda_Click;
                        btn.Click += BtnAracDisarda_Click;
                    }
                }

                if (control.HasChildren)
                    WireVehicleStatusControlsRecursive(control);
            }
        }

        private void BtnGirisCikis_Click(object sender, EventArgs e)
        {
            UpdateVehicleStatus(VehicleLocationStatus.Unknown);
        }

        private void BtnAracIcerde_Click(object sender, EventArgs e)
        {
            UpdateVehicleStatus(VehicleLocationStatus.Inside);
        }

        private void BtnAracDisarda_Click(object sender, EventArgs e)
        {
            UpdateVehicleStatus(VehicleLocationStatus.Outside);
        }

        private void ApplyVehicleStatus(VehicleLocationStatus status)
        {
            try
            {
                if (dgvGroups.Rows.Count == 0)
                {
                    MessageBox.Show("Önce en az bir geçiş grubu oluşturun.", "Uyarı");
                    return;
                }

                bool applyAllGroups = rbAllGroups != null && rbAllGroups.Checked;

                var groupIds = new System.Collections.Generic.HashSet<int>();
                if (applyAllGroups)
                {
                    foreach (DataGridViewRow row in dgvGroups.Rows)
                    {
                        if (row.Cells["SıraNo"].Value is int id)
                        {
                            groupIds.Add(id);
                        }
                    }
                }
                else
                {
                    if (_currentGroupId == 0)
                    {
                        MessageBox.Show("Lütfen işlem için bir grup seçin.", "Uyarı");
                        return;
                    }
                    groupIds.Add(_currentGroupId);
                }

                if (groupIds.Count == 0)
                {
                    MessageBox.Show("Güncellenecek grup bulunamadı.", "Bilgi");
                    return;
                }

                string groupIdList = string.Join(",", groupIds);
                string groupFilter = $" AND ptg.GroupId IN ({groupIdList})";

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    if (status == VehicleLocationStatus.Unknown)
                    {
                        string updateUnknownSql = @"
UPDATE pcv
SET IsActive = 0
FROM PlateCurrentVehicles pcv
JOIN PlateTransitionGroups ptg ON pcv.PlateId = ptg.PlateId
WHERE ptg.IsActive = 1" + groupFilter + ";";

                        using (var cmd = new SqlCommand(updateUnknownSql, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        int isInside = status == VehicleLocationStatus.Inside ? 1 : 0;

                        string updateSql = @"
UPDATE pcv
SET IsInside = @IsInside,
    IsActive = 1
FROM PlateCurrentVehicles pcv
JOIN PlateTransitionGroups ptg ON pcv.PlateId = ptg.PlateId
WHERE ptg.IsActive = 1" + groupFilter + ";";

                        using (var cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@IsInside", isInside);
                            cmd.ExecuteNonQuery();
                        }

                        string insertSql = @"
INSERT INTO PlateCurrentVehicles (PlateId, IsInside, IsActive)
SELECT DISTINCT ptg.PlateId, @IsInside, 1
FROM PlateTransitionGroups ptg
LEFT JOIN PlateCurrentVehicles pcv ON pcv.PlateId = ptg.PlateId
WHERE ptg.IsActive = 1" + groupFilter + @"
  AND pcv.PlateId IS NULL;";

                        using (var cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@IsInside", isInside);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                LoadGroups();
                MessageBox.Show("Araç durumları güncellendi.", "Bilgi");
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Araç durumu güncelleme veritabanı hatası: {ex.Message}", "Hata");
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Araç durumu güncelleme işlemi hatası: {ex.Message}", "Hata");
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Araç durumu güncelleme parametre hatası: {ex.Message}", "Hata");
            }
        }

        private void BtnSeriGrup_Click(object sender, EventArgs e)
        {
            if (_currentGroupId == 0)
            {
                MessageBox.Show("Lütfen şablon olarak kullanılacak bir grup seçiniz.", "Uyarı");
                return;
            }

            using (var dlg = new SerialGroupDialog(_connectionString))
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    string blockName = dlg.SelectedBlockName;
                    int count = dlg.ApartmentCount;

                    try
                    {
                        using (var conn = new SqlConnection(_connectionString))
                        {
                            conn.Open();

                            // Şablon verilerini al
                            string tplName = "";
                            int tplMax = 0;
                            int tplShared = 1;
                            bool tplCap = true;

                            using (var cmd = new SqlCommand("SELECT Name, MaxVehicleCount, SharedGroupId, IncludeInCapacity FROM TransitionGroups WHERE Id = @id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", _currentGroupId);
                                using (var reader = cmd.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        tplName = reader.GetString(0);
                                        tplMax = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                                        tplShared = reader.IsDBNull(2) ? 1 : reader.GetInt32(2);
                                        tplCap = reader.IsDBNull(3) ? true : reader.GetBoolean(3);
                                    }
                                }
                            }

                            // Döngü ile grupları oluştur
                            for (int i = 1; i <= count; i++)
                            {
                                string newGroupName = $"{blockName} Daire {i}";

                                // Grup Ekle
                                int newGroupId = 0;
                                using (var cmd = new SqlCommand(@"
                                    INSERT INTO TransitionGroups (Name, MaxVehicleCount, SharedGroupId, IncludeInCapacity, IsActive, CreatedDate, UpdatedDate)
                                    VALUES (@name, @max, @shared, @cap, 1, GETDATE(), GETDATE()); SELECT CAST(SCOPE_IDENTITY() AS INT)", conn))
                                {
                                    cmd.Parameters.AddWithValue("@name", newGroupName);
                                    cmd.Parameters.AddWithValue("@max", tplMax);
                                    cmd.Parameters.AddWithValue("@shared", tplShared);
                                    cmd.Parameters.AddWithValue("@cap", tplCap);
                                    newGroupId = (int)cmd.ExecuteScalar();
                                }

                                // Kameraları Kopyala
                                using (var cmdCopyCam = new SqlCommand(@"
                                    INSERT INTO TransitionGroupCameras (GroupId, CameraId, IsActive, CreatedDate)
                                    SELECT @newId, CameraId, IsActive, GETDATE() FROM TransitionGroupCameras WHERE GroupId = @oldId AND IsActive = 1", conn))
                                {
                                    cmdCopyCam.Parameters.AddWithValue("@newId", newGroupId);
                                    cmdCopyCam.Parameters.AddWithValue("@oldId", _currentGroupId);
                                    cmdCopyCam.ExecuteNonQuery();
                                }

                                // Zamanlamaları Kopyala
                                using (var cmdCopySch = new SqlCommand(@"
                                    INSERT INTO TransitionGroupSchedules (GroupId, DayOfWeek, StartTime, EndTime, IsActive, CreatedDate)
                                    SELECT @newId, DayOfWeek, StartTime, EndTime, IsActive, GETDATE() FROM TransitionGroupSchedules WHERE GroupId = @oldId AND IsActive = 1", conn))
                                {
                                    cmdCopySch.Parameters.AddWithValue("@newId", newGroupId);
                                    cmdCopySch.Parameters.AddWithValue("@oldId", _currentGroupId);
                                    cmdCopySch.ExecuteNonQuery();
                                }
                            }
                        }

                        MessageBox.Show($"{count} adet grup başarıyla oluşturuldu!", "Başarılı");
                        LoadGroups();
                    }
                    catch (SqlException ex)
                    {
                        MessageBox.Show($"Seri grup oluşturma veritabanı hatası: {ex.Message}", "Hata");
                    }
                    catch (InvalidOperationException ex)
                    {
                        MessageBox.Show($"Seri grup oluşturma işlemi hatası: {ex.Message}", "Hata");
                    }
                    catch (ArgumentException ex)
                    {
                        MessageBox.Show($"Seri grup oluşturma parametre hatası: {ex.Message}", "Hata");
                    }
                    catch (System.Data.SqlTypes.SqlNullValueException ex)
                    {
                        MessageBox.Show($"Seri grup oluşturma null değeri hatası: {ex.Message}", "Hata");
                    }
                }
            }
        }

        private Button CreateIconButton(string text, Color bgColor)
        {
            var btn = new Button
            {
                Text = text,
                Width = 140,
                Height = 40,
                BackColor = bgColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }
        private class SerialGroupDialog : Form
        {
            public string SelectedBlockName { get; private set; }
            public int ApartmentCount { get; private set; }
            private ComboBox cmbBlock;
            private NumericUpDown numCount;
            private string _connectionString;

            public SerialGroupDialog(string connectionString)
            {
                _connectionString = connectionString;
                InitializeComponent();
                LoadBlocks();
            }

            private void InitializeComponent()
            {
                this.Text = "Seri Grup Oluştur";
                this.Size = new Size(380, 220);
                this.StartPosition = FormStartPosition.CenterParent;
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.MaximizeBox = false;
                this.MinimizeBox = false;
                this.Font = new Font("Segoe UI", 10, FontStyle.Bold);

                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), RowCount = 3, ColumnCount = 2 };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

                layout.Controls.Add(new Label { Text = "Blok Seç:", TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
                cmbBlock = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
                layout.Controls.Add(cmbBlock, 1, 0);

                layout.Controls.Add(new Label { Text = "Daire Sayısı:", TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
                numCount = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1, Maximum = 500, Value = 10 };
                layout.Controls.Add(numCount, 1, 1);

                var btnCreate = new Button { Text = "Oluştur", DialogResult = DialogResult.OK, Height = 40, Width = 120, BackColor = Color.FromArgb(40, 167, 69), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
                btnCreate.FlatAppearance.BorderSize = 0;
                btnCreate.Click += (s, e) =>
                {
                    if (cmbBlock.SelectedIndex < 0)
                    {
                        MessageBox.Show("Lütfen bir blok seçiniz.");
                        this.DialogResult = DialogResult.None;
                        return;
                    }
                    SelectedBlockName = cmbBlock.SelectedItem.ToString();
                    ApartmentCount = (int)numCount.Value;
                };

                var pnlBtn = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
                pnlBtn.Controls.Add(btnCreate);
                layout.Controls.Add(pnlBtn, 1, 2);

                this.Controls.Add(layout);
            }

            private void LoadBlocks()
            {
                try
                {
                    using (var conn = new SqlConnection(_connectionString))
                    {
                        conn.Open();
                        // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri)
                        var cmd = new SqlCommand("SELECT BlokAdi FROM TabloBloklar WHERE Aktif = 1 ORDER BY BlokAdi", conn);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                cmbBlock.Items.Add(reader.GetString(0));
                            }
                        }
                    }
                    if (cmbBlock.Items.Count > 0) cmbBlock.SelectedIndex = 0;
                }
                catch (SqlException sqlEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[SerialGroupDialog.LoadBlocks] SQL Error: {sqlEx.Message}");
                }
                catch (InvalidOperationException opEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[SerialGroupDialog.LoadBlocks] InvalidOp: {opEx.Message}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[SerialGroupDialog.LoadBlocks] Error: {ex.Message}");
                }
            }
        }

        private class ComboBoxItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public override string ToString()
            {
                return Name;
            }
        }
    }
}
