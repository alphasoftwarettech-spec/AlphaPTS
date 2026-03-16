using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Data.Repositories;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;
using AlphaPTS.Models;
using AlphaPTS.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class BlacklistManagementForm : Form
    {
        private readonly PlateRepository _plateRepository;
        private readonly DatabaseHelper _db;
        private readonly User _currentUser;
        private readonly SystemLogHelper _logHelper;
        private int _currentUserId = 1; // TODO: Get from session
        private string _currentUsername = "Admin"; // TODO: Get from session

        private DataGridView dgvBlacklist;
        private TextBox txtPlaka;
        private TextBox txtAd;
        private TextBox txtSoyad;
        private NumericUpDown nudDuzey;
        private ComboBox cbxSenaryo;
        private ComboBox cbxEklenmeSebebi;
        private CheckBox chkSesCal;
        private Button btnYeni;
        private Button btnSil;
        private Button btnKaydet;
        private Label lblKayitSayisi;
        private TextBox txtAra;
        private Button btnAra;

        private readonly bool _useBlacklistTable;
        private readonly System.Collections.Generic.HashSet<string> _blacklistColumns;
        private string _editingPlateNumber = string.Empty;

        public BlacklistManagementForm(DatabaseHelper db, PlateRepository plateRepository, User currentUser = null)
        {
            _db = db;
            _plateRepository = plateRepository;
            _currentUser = currentUser;
            
            // Initialize logging
            var logRepository = new SystemLogRepository(db);
            var logService = new SystemLogService(logRepository);
            _logHelper = new SystemLogHelper(logService);
            
            _useBlacklistTable = CheckBlacklistTableExists();
            _blacklistColumns = _useBlacklistTable
                ? LoadBlacklistColumns()
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            InitializeComponent();
            LoadBlacklistedVehicles();
            CheckUserPermissions();
        }

        private void InitializeComponent()
        {
            Text = "🚫 Kara Liste Araç Ekleme Formu";
            Size = new Size(1100, 750);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            // ✅ Icon: Kara Liste simgesi
            Icon = SystemIcons.Warning;

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(10)
            };

            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 220F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // header with TableLayoutPanel
            var headerPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            var headerLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.White
            };
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

            var lblTitle = new Label
            {
                Text = "Kara Liste Yasaklı Arac İşlemleri",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            lblKayitSayisi = new Label
            {
                Text = "Kayıt Sayısı: 0",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.Blue,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };

            headerLayout.Controls.Add(lblTitle, 0, 0);
            headerLayout.Controls.Add(lblKayitSayisi, 1, 0);
            headerPanel.Controls.Add(headerLayout);
            mainLayout.Controls.Add(headerPanel, 0, 0);
            mainLayout.SetColumnSpan(headerPanel, 2);

            // left input area
            var inputGroup = new GroupBox
            {
                Text = "Arac Bilgileri",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            var inputLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 4,
                Padding = new Padding(10)
            };

            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));
            inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));

            for (int i = 0; i < 4; i++)
            {
                inputLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45F));
            }

            txtPlaka = new TextBox { Dock = DockStyle.Fill };
            txtAd = new TextBox { Dock = DockStyle.Fill };
            txtSoyad = new TextBox { Dock = DockStyle.Fill };
            nudDuzey = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0, Maximum = 3 };
            nudDuzey.ValueChanged += NudDuzey_ValueChanged;

            cbxSenaryo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cbxSenaryo.Items.AddRange(new object[] { "Normal", "Uyari", "Otomatik Engel", "Iceri Alma", "Iceri Al ve Cikis Izni" });
            cbxSenaryo.SelectedIndex = 0;

            cbxEklenmeSebebi = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cbxEklenmeSebebi.Items.AddRange(new object[] { "Hırsızlık", "Trafik Ihlali", "Borc", "Diger" });
            cbxEklenmeSebebi.SelectedIndex = 0;

            chkSesCal = new CheckBox { Text = "Açık", Anchor = AnchorStyles.Left, AutoSize = true };

            inputLayout.Controls.Add(CreateInputLabel("Plaka"), 0, 0);
            inputLayout.Controls.Add(txtPlaka, 1, 0);
            inputLayout.Controls.Add(CreateInputLabel("Duzey"), 2, 0);
            inputLayout.Controls.Add(nudDuzey, 3, 0);

            inputLayout.Controls.Add(CreateInputLabel("Adı"), 0, 1);
            inputLayout.Controls.Add(txtAd, 1, 1);
            inputLayout.Controls.Add(CreateInputLabel("Senaryo"), 2, 1);
            inputLayout.Controls.Add(cbxSenaryo, 3, 1);

            inputLayout.Controls.Add(CreateInputLabel("Soyadı"), 0, 2);
            inputLayout.Controls.Add(txtSoyad, 1, 2);
            inputLayout.Controls.Add(CreateInputLabel("Ekleme Sebebi"), 2, 2);
            inputLayout.Controls.Add(cbxEklenmeSebebi, 3, 2);

            inputLayout.Controls.Add(CreateInputLabel("Ses Çal"), 0, 3);
            inputLayout.Controls.Add(chkSesCal, 1, 3);

            inputGroup.Controls.Add(inputLayout);
            mainLayout.Controls.Add(inputGroup, 0, 1);

            // buttons on right
            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(5)
            };

            btnYeni = CreateButton("Yeni", Color.ForestGreen, 120);
            btnYeni.Click += BtnYeni_Click;
            btnSil = CreateButton("Sil", Color.Firebrick, 120);
            btnSil.Click += BtnSil_Click;
            btnKaydet = CreateButton("Kaydet", Color.DodgerBlue, 120);
            btnKaydet.Click += BtnKaydet_Click;

            buttonPanel.Controls.AddRange(new Control[] { btnYeni, btnSil, btnKaydet });
            mainLayout.Controls.Add(buttonPanel, 1, 1);

            // list + search area
            var listGroup = new GroupBox
            {
                Text = "Kara Listede Kayıtlı Araçlar",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            var listLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(10, 5, 10, 10)
            };
            listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            listLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var searchLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1
            };
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));

            var lblSearch = new Label
            {
                Text = "Tum Alanlarda Ara",
                Anchor = AnchorStyles.Left,
                AutoSize = true,
                Margin = new Padding(0, 8, 8, 0)
            };

            txtAra = new TextBox { Dock = DockStyle.Fill };
            btnAra = new Button
            {
                Text = "Ara",
                Dock = DockStyle.Fill,
                Margin = new Padding(5, 0, 0, 0)
            };
            btnAra.Click += BtnAra_Click;

            searchLayout.Controls.Add(lblSearch, 0, 0);
            searchLayout.Controls.Add(txtAra, 1, 0);
            searchLayout.Controls.Add(btnAra, 2, 0);
            listLayout.Controls.Add(searchLayout, 0, 0);

            dgvBlacklist = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                ReadOnly = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            dgvBlacklist.Columns.AddRange(new DataGridViewColumn[]
            {
                new DataGridViewTextBoxColumn { Name = "PlateNumber", HeaderText = "Plaka", DataPropertyName = "PlateNumber", FillWeight = 90, MinimumWidth = 80 },
                new DataGridViewTextBoxColumn { Name = "OwnerName", HeaderText = "Adi", DataPropertyName = "OwnerName", FillWeight = 120, MinimumWidth = 110 },
                new DataGridViewTextBoxColumn { Name = "OwnerSurname", HeaderText = "Soyadi", DataPropertyName = "OwnerSurname", FillWeight = 120, MinimumWidth = 110 },
                new DataGridViewCheckBoxColumn { Name = "SoundActive", HeaderText = "Ses Aktif", DataPropertyName = "SoundActive", FillWeight = 70, MinimumWidth = 70 },
                new DataGridViewTextBoxColumn { Name = "Level", HeaderText = "Duzey", DataPropertyName = "Level", FillWeight = 60, MinimumWidth = 60 },
                new DataGridViewTextBoxColumn { Name = "Scenario", HeaderText = "Senaryo", DataPropertyName = "Scenario", FillWeight = 140, MinimumWidth = 120 },
                new DataGridViewTextBoxColumn { Name = "Reason", HeaderText = "Ekleme Sebebi", DataPropertyName = "Reason", FillWeight = 150, MinimumWidth = 140 },
                new DataGridViewTextBoxColumn { Name = "CreatedBy", HeaderText = "Kayit Eden", DataPropertyName = "CreatedBy", FillWeight = 110, MinimumWidth = 100 },
                new DataGridViewTextBoxColumn { Name = "CreatedDate", HeaderText = "Tarih Saat", DataPropertyName = "CreatedDate", FillWeight = 140, MinimumWidth = 150 }
            });

            dgvBlacklist.CellFormatting += DgvBlacklist_CellFormatting;
            dgvBlacklist.SelectionChanged += DgvBlacklist_SelectionChanged;
            dgvBlacklist.CellClick += DgvBlacklist_CellClick;

            listLayout.Controls.Add(dgvBlacklist, 0, 1);
            listGroup.Controls.Add(listLayout);

            mainLayout.Controls.Add(listGroup, 0, 2);
            mainLayout.SetColumnSpan(listGroup, 2);

            Controls.Add(mainLayout);
        }

        private Label CreateInputLabel(string text)
        {
            return new Label
            {
                Text = text + ":",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Anchor = AnchorStyles.Left,
                AutoSize = true,
                Margin = new Padding(0, 10, 5, 0)
            };
        }

        private Button CreateButton(string text, Color backColor, int width)
        {
            var button = new Button
            {
                Text = text,
                Width = width,
                Height = 40,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(5)
            };
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            return button;
        }

        private void DgvBlacklist_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            var row = dgvBlacklist.Rows[e.RowIndex];
            PopulateInputsFromRow(row);
        }

        private void DgvBlacklist_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvBlacklist.SelectedRows.Count == 0)
                return;

            PopulateInputsFromRow(dgvBlacklist.SelectedRows[0]);
        }

        private void PopulateInputsFromRow(DataGridViewRow row)
        {
            _editingPlateNumber = row.Cells["PlateNumber"].Value?.ToString() ?? string.Empty;

            txtPlaka.Text = _editingPlateNumber;
            txtPlaka.ReadOnly = true;
            txtPlaka.BackColor = Color.LightGray;

            txtAd.Text = row.Cells["OwnerName"].Value?.ToString() ?? string.Empty;
            txtAd.ReadOnly = false;
            txtAd.BackColor = Color.White;

            txtSoyad.Text = row.Cells["OwnerSurname"].Value?.ToString() ?? string.Empty;
            txtSoyad.ReadOnly = false;
            txtSoyad.BackColor = Color.White;

            if (int.TryParse(row.Cells["Level"].Value?.ToString(), out int level))
            {
                nudDuzey.Value = Math.Max(nudDuzey.Minimum, Math.Min(nudDuzey.Maximum, level));
            }

            SelectComboValue(cbxSenaryo, row.Cells["Scenario"].Value?.ToString());
            SelectComboValue(cbxEklenmeSebebi, row.Cells["Reason"].Value?.ToString());

            if (row.Cells["SoundActive"].Value is bool boolValue)
            {
                chkSesCal.Checked = boolValue;
            }
            else if (bool.TryParse(row.Cells["SoundActive"].Value?.ToString(), out bool parsed))
            {
                chkSesCal.Checked = parsed;
            }

            btnYeni.Text = "Vazgec";
        }

        private static void SelectComboValue(ComboBox comboBox, string value)
        {
            if (string.IsNullOrEmpty(value))
                return;

            for (int i = 0; i < comboBox.Items.Count; i++)
            {
                if (string.Equals(comboBox.Items[i].ToString(), value, StringComparison.OrdinalIgnoreCase))
                {
                    comboBox.SelectedIndex = i;
                    break;
                }
            }
        }

        private void NudDuzey_ValueChanged(object sender, EventArgs e)
        {
            switch ((int)nudDuzey.Value)
            {
                case 1:
                    nudDuzey.BackColor = Color.Red;
                    nudDuzey.ForeColor = Color.White;
                    break;
                case 2:
                    nudDuzey.BackColor = Color.SteelBlue;
                    nudDuzey.ForeColor = Color.White;
                    break;
                case 3:
                    nudDuzey.BackColor = Color.Gold;
                    nudDuzey.ForeColor = Color.Black;
                    break;
                default:
                    nudDuzey.BackColor = Color.White;
                    nudDuzey.ForeColor = Color.Black;
                    break;
            }
        }

        private void DgvBlacklist_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvBlacklist.Columns[e.ColumnIndex].Name != "Level" || e.Value == null)
                return;

            if (!int.TryParse(e.Value.ToString(), out var level))
                return;

            var style = e.CellStyle;
            style.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            switch (level)
            {
                case 1:
                    style.BackColor = Color.Red;
                    style.ForeColor = Color.White;
                    break;
                case 2:
                    style.BackColor = Color.SteelBlue;
                    style.ForeColor = Color.White;
                    break;
                case 3:
                    style.BackColor = Color.Gold;
                    style.ForeColor = Color.Black;
                    break;
                default:
                    style.BackColor = Color.White;
                    style.ForeColor = Color.Black;
                    break;
            }
        }

        private DataTable GetBlacklistData(string searchTerm = null)
        {
            var hasSearch = !string.IsNullOrWhiteSpace(searchTerm);

            if (_useBlacklistTable)
            {
                var ownerNameSelect = SelectBlacklistColumn("OwnerName", "CAST('' AS NVARCHAR(100))");
                var ownerSurnameSelect = SelectBlacklistColumn("OwnerSurname", "CAST('' AS NVARCHAR(100))");
                var soundActiveSelect = SelectBlacklistColumn("SoundActive", "CAST(0 AS BIT)");
                var levelSelect = SelectBlacklistColumn("Level", "0");
                var scenarioSelect = SelectBlacklistColumn("Scenario", "CAST('' AS NVARCHAR(50))");
                var reasonSelect = SelectBlacklistColumn("Reason", "CAST('' AS NVARCHAR(200))");
                var createdBySelect = SelectBlacklistColumn("CreatedBy", "NULL");
                var createdDateSelect = SelectBlacklistColumn("CreatedDate", "CAST(NULL AS DATETIME)");

                var query = $@"
                    SELECT 
                        b.Plaka AS PlateNumber,
                        {ownerNameSelect} AS OwnerName,
                        {ownerSurnameSelect} AS OwnerSurname,
                        {soundActiveSelect} AS SoundActive,
                        {levelSelect} AS Level,
                        {scenarioSelect} AS Scenario,
                        {reasonSelect} AS Reason,
                        {createdBySelect} AS CreatedBy,
                        {createdDateSelect} AS CreatedDate
                    FROM TabloKaraListe b";

                var conditions = new List<string>();
                if (hasSearch)
                {
                    var searchColumns = new List<string> { "b.Plaka" };
                    if (BlacklistColumnExists("OwnerName")) searchColumns.Add("b.OwnerName");
                    if (BlacklistColumnExists("OwnerSurname")) searchColumns.Add("b.OwnerSurname");

                    var likeParts = new List<string>();
                    foreach (var column in searchColumns)
                        likeParts.Add($"{column} LIKE @Search");

                    if (likeParts.Count > 0)
                        conditions.Add("(" + string.Join(" OR ", likeParts) + ")");
                }

                if (conditions.Count > 0)
                {
                    query += " WHERE " + string.Join(" AND ", conditions);
                }

                var orderColumn = BlacklistColumnExists("EklenmeTarihi") ? "b.EklenmeTarihi" : "b.Plaka";
                query += $" ORDER BY {orderColumn} DESC";
                var parameters = hasSearch ? new[] { new SqlParameter("@Search", $"%{searchTerm}%") } : null;
                return _db.ExecuteQuery(query, parameters);
            }
            else
            {
                var query = @"
                    SELECT
                        a.Plaka AS PlateNumber,
                        a.Adi AS OwnerName,
                        '' AS OwnerSurname,
                        0 AS SoundActive,
                        0 AS Level,
                        '' AS Scenario,
                        '' AS Reason,
                        '' AS CreatedBy,
                        a.OlusturmaTarihi AS CreatedDate
                    FROM TabloAbone a
                    WHERE 1 = 0 -- Kara liste özelliği geçici olarak devre dışı";

                if (hasSearch)
                {
                    query += " AND (p.Plaka LIKE @Search OR p.SahibiAdi LIKE @Search)";
                }

                query += " ORDER BY p.OlusturmaTarihi DESC";
                var parameters = hasSearch ? new[] { new SqlParameter("@Search", $"%{searchTerm}%") } : null;
                return _db.ExecuteQuery(query, parameters);
            }
        }

        private void LoadBlacklistedVehicles()
        {
            try
            {
                var dt = GetBlacklistData();
                dgvBlacklist.DataSource = dt;
                lblKayitSayisi.Text = $"Kayıt Sayısı: {dt.Rows.Count}";
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Kara liste yükleme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Kara liste yükleme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnYeni_Click(object sender, EventArgs e)
        {
            _editingPlateNumber = string.Empty;

            txtPlaka.Clear();
            txtPlaka.ReadOnly = false;
            txtPlaka.BackColor = Color.White;

            txtAd.Clear();
            txtAd.ReadOnly = false;
            txtAd.BackColor = Color.White;

            txtSoyad.Clear();
            txtSoyad.ReadOnly = false;
            txtSoyad.BackColor = Color.White;

            nudDuzey.Value = 0;
            cbxSenaryo.SelectedIndex = 0;
            cbxEklenmeSebebi.SelectedIndex = 0;
            chkSesCal.Checked = false;

            dgvBlacklist.ClearSelection();
            btnYeni.Text = "Yeni";
            txtPlaka.Focus();
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPlaka.Text))
            {
                MessageBox.Show("Lutfen plaka giriniz", "Uyari", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var plateNumber = txtPlaka.Text.Trim().ToUpperInvariant();
                var ownerName = txtAd.Text.Trim();
                var ownerSurname = txtSoyad.Text.Trim();
                var level = (int)nudDuzey.Value;
                var scenario = cbxSenaryo.SelectedItem?.ToString() ?? "Normal";
                var reason = cbxEklenmeSebebi.SelectedItem?.ToString() ?? "Diger";
                var soundActive = chkSesCal.Checked ? 1 : 0;
                var userId = _currentUser?.Id ?? 0;

                if (_useBlacklistTable)
                {
                    var existQuery = "SELECT COUNT(*) FROM TabloKaraListe WHERE Plaka = @PlateNumber";
                    var existCount = _db.ExecuteScalar(existQuery, new SqlParameter("@PlateNumber", plateNumber));

                    if (existCount != null && Convert.ToInt32(existCount) > 0)
                    {
                        var setClauses = new List<string>();
                        var parameters = new List<SqlParameter>
                        {
                            new SqlParameter("@PlateNumber", plateNumber)
                        };

                        if (BlacklistColumnExists("OwnerName"))
                        {
                            setClauses.Add("OwnerName = @OwnerName");
                            parameters.Add(new SqlParameter("@OwnerName", (object)ownerName ?? DBNull.Value));
                        }

                        if (BlacklistColumnExists("OwnerSurname"))
                        {
                            setClauses.Add("OwnerSurname = @OwnerSurname");
                            parameters.Add(new SqlParameter("@OwnerSurname", (object)ownerSurname ?? DBNull.Value));
                        }

                        if (BlacklistColumnExists("Level"))
                        {
                            setClauses.Add("Level = @Level");
                            parameters.Add(new SqlParameter("@Level", level));
                        }

                        if (BlacklistColumnExists("Scenario"))
                        {
                            setClauses.Add("Scenario = @Scenario");
                            parameters.Add(new SqlParameter("@Scenario", (object)scenario ?? DBNull.Value));
                        }

                        if (BlacklistColumnExists("Reason"))
                        {
                            setClauses.Add("Reason = @Reason");
                            parameters.Add(new SqlParameter("@Reason", (object)reason ?? DBNull.Value));
                        }

                        if (BlacklistColumnExists("SoundActive"))
                        {
                            setClauses.Add("SoundActive = @SoundActive");
                            parameters.Add(new SqlParameter("@SoundActive", soundActive));
                        }

                        if (setClauses.Count > 0)
                        {
                            var updateSql = $"UPDATE TabloKaraListe SET {string.Join(", ", setClauses)} WHERE Plaka = @PlateNumber";
                            _db.ExecuteNonQuery(updateSql, parameters.ToArray());
                            MessageBox.Show("Arac bilgileri guncellendi", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show("Guncellenecek bir alan bulunamadi", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                    else
                    {
                        var columns = new List<string> { "Plaka" };
                        var values = new List<string> { "@PlateNumber" };
                        var parameters = new List<SqlParameter>
                        {
                            new SqlParameter("@PlateNumber", plateNumber)
                        };

                        if (BlacklistColumnExists("OwnerName"))
                        {
                            columns.Add("OwnerName");
                            values.Add("@OwnerName");
                            parameters.Add(new SqlParameter("@OwnerName", (object)ownerName ?? DBNull.Value));
                        }

                        if (BlacklistColumnExists("OwnerSurname"))
                        {
                            columns.Add("OwnerSurname");
                            values.Add("@OwnerSurname");
                            parameters.Add(new SqlParameter("@OwnerSurname", (object)ownerSurname ?? DBNull.Value));
                        }

                        if (BlacklistColumnExists("Level"))
                        {
                            columns.Add("Level");
                            values.Add("@Level");
                            parameters.Add(new SqlParameter("@Level", level));
                        }

                        if (BlacklistColumnExists("Scenario"))
                        {
                            columns.Add("Scenario");
                            values.Add("@Scenario");
                            parameters.Add(new SqlParameter("@Scenario", (object)scenario ?? DBNull.Value));
                        }

                        if (BlacklistColumnExists("Reason"))
                        {
                            columns.Add("Reason");
                            values.Add("@Reason");
                            parameters.Add(new SqlParameter("@Reason", (object)reason ?? DBNull.Value));
                        }

                        if (BlacklistColumnExists("SoundActive"))
                        {
                            columns.Add("SoundActive");
                            values.Add("@SoundActive");
                            parameters.Add(new SqlParameter("@SoundActive", soundActive));
                        }

                        if (BlacklistColumnExists("CreatedBy"))
                        {
                            columns.Add("CreatedBy");
                            values.Add("@CreatedBy");
                            parameters.Add(new SqlParameter("@CreatedBy", userId));
                        }

                        if (BlacklistColumnExists("CreatedDate"))
                        {
                            columns.Add("CreatedDate");
                            values.Add("GETDATE()");
                        }

                        var insertSql = $"INSERT INTO TabloKaraListe ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)})";
                        _db.ExecuteNonQuery(insertSql, parameters.ToArray());
                        
                        // 📝 LOG: Plaka kara listeye eklendi
                        _logHelper.LogPlateBlacklisted(
                            userId: _currentUserId,
                            username: _currentUsername,
                            plateNumber: plateNumber,
                            reason: reason
                        );
                        
                        MessageBox.Show("Arac kara listeye eklendi", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    const string mergeQuery = @"
                        MERGE INTO Plates AS target
                        USING (SELECT @PlateNumber AS PlateNumber) AS source
                        ON target.PlateNumber = source.PlateNumber
                        WHEN MATCHED THEN
                            UPDATE SET 
                                IsBlacklisted = 1,
                                OwnerName = @OwnerName,
                                OwnerSurname = @OwnerSurname,
                                BlacklistLevel = @Level,
                                BlacklistScenario = @Scenario,
                                BlacklistReason = @Reason,
                                SoundActive = @SoundActive,
                                UpdatedDate = GETDATE()
                        WHEN NOT MATCHED THEN
                            INSERT (PlateNumber, OwnerName, OwnerSurname, BlacklistLevel, BlacklistScenario, BlacklistReason, SoundActive, IsBlacklisted, IsActive, CreatedBy, CreatedDate, UpdatedDate)
                            VALUES (@PlateNumber, @OwnerName, @OwnerSurname, @Level, @Scenario, @Reason, @SoundActive, 1, 1, @CreatedBy, GETDATE(), GETDATE())
                        OUTPUT $action AS MergeAction;";

                    var parameters = new[]
                    {
                        new SqlParameter("@PlateNumber", plateNumber),
                        new SqlParameter("@OwnerName", (object)ownerName ?? DBNull.Value),
                        new SqlParameter("@OwnerSurname", (object)ownerSurname ?? DBNull.Value),
                        new SqlParameter("@Level", level),
                        new SqlParameter("@Scenario", (object)scenario ?? DBNull.Value),
                        new SqlParameter("@Reason", (object)reason ?? DBNull.Value),
                        new SqlParameter("@SoundActive", soundActive),
                        new SqlParameter("@CreatedBy", userId)
                    };

                    var result = _db.ExecuteScalar(mergeQuery, parameters);
                    var action = result?.ToString() ?? "INSERT";
                    
                    if (action == "UPDATE")
                    {
                        MessageBox.Show("Arac bilgileri guncellendi", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        // 📝 LOG: Plaka kara listeye eklendi (MERGE INSERT)
                        _logHelper.LogPlateBlacklisted(
                            userId: _currentUserId,
                            username: _currentUsername,
                            plateNumber: plateNumber,
                            reason: reason
                        );
                        
                        MessageBox.Show("Arac kara listeye eklendi", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }

                BtnYeni_Click(null, null);
                LoadBlacklistedVehicles();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Kara listeye ekleme veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Kara listeye ekleme işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Kara listeye ekleme parametre hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSil_Click(object sender, EventArgs e)
        {
            if (dgvBlacklist.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lutfen bir arac seciniz", "Uyari", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var plateNumber = dgvBlacklist.SelectedRows[0].Cells["PlateNumber"].Value?.ToString();
            if (string.IsNullOrEmpty(plateNumber))
            {
                MessageBox.Show("Plaka secilmedi", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var result = MessageBox.Show($"{plateNumber} kara listeden cikarilsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
                return;

            try
            {
                if (_useBlacklistTable)
                {
                    const string checkQuery = "SELECT COUNT(*) FROM TabloKaraListe WHERE Plaka = @PlateNumber";
                    var count = _db.ExecuteScalar(checkQuery, new SqlParameter("@PlateNumber", plateNumber));
                    if (count == null || Convert.ToInt32(count) == 0)
                    {
                        MessageBox.Show("Plaka bulunamadi", "Uyari", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        LoadBlacklistedVehicles();
                        return;
                    }

                    const string deleteQuery = "DELETE FROM TabloKaraListe WHERE Plaka = @PlateNumber";
                    _db.ExecuteNonQuery(deleteQuery, new SqlParameter("@PlateNumber", plateNumber));
                    
                    // 📝 LOG: Plaka kara listeden çıkarıldı
                    _logHelper.LogPlateBlacklisted(
                        userId: _currentUserId,
                        username: _currentUsername,
                        plateNumber: plateNumber,
                        reason: "Kara listeden çıkarıldı"
                    );
                }
                else
                {
                    const string checkQuery = "SELECT COUNT(*) FROM TabloAbone WHERE Plaka = @PlateNumber";
                    var count = _db.ExecuteScalar(checkQuery, new SqlParameter("@PlateNumber", plateNumber));
                    if (count == null || Convert.ToInt32(count) == 0)
                    {
                        MessageBox.Show("Plaka bulunamadi", "Uyari", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        LoadBlacklistedVehicles();
                        return;
                    }

                    const string updateQuery = "UPDATE TabloAbone SET Aktif = 1, GuncellemeTarihi = GETDATE() WHERE Plaka = @PlateNumber -- Kara liste özelliği geçici olarak devre dışı";
                    _db.ExecuteNonQuery(updateQuery, new SqlParameter("@PlateNumber", plateNumber));
                    
                    // 📝 LOG: Plaka kara listeden çıkarıldı
                    _logHelper.LogPlateBlacklisted(
                        userId: _currentUserId,
                        username: _currentUsername,
                        plateNumber: plateNumber,
                        reason: "Kara listeden çıkarıldı"
                    );
                }

                MessageBox.Show("Arac kara listeden cikarildi", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadBlacklistedVehicles();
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

        private void BtnAra_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAra.Text))
            {
                LoadBlacklistedVehicles();
                return;
            }

            try
            {
                var dt = GetBlacklistData(txtAra.Text.Trim());
                dgvBlacklist.DataSource = dt;
                lblKayitSayisi.Text = $"Kayit Sayisi: {dt.Rows.Count}";
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Arama veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Arama işlemi hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool CheckBlacklistTableExists()
        {
            try
            {
                var result = _db.ExecuteScalar("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'TabloKaraListe'");
                return result != null && Convert.ToInt32(result) > 0;
            }
            catch
            {
                return false;
            }
        }

        private HashSet<string> LoadBlacklistColumns()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var dt = _db.ExecuteQuery("SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'TabloKaraListe'");
                if (dt != null)
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        var name = row["COLUMN_NAME"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(name))
                            set.Add(name);
                    }
                }
            }
            catch
            {
                // ignore
            }
            return set;
        }

        private bool BlacklistColumnExists(string columnName)
        {
            return _useBlacklistTable && _blacklistColumns.Contains(columnName);
        }

        private string SelectBlacklistColumn(string columnName, string defaultExpression)
        {
            return BlacklistColumnExists(columnName) ? $"b.{columnName}" : defaultExpression;
        }

        private void CheckUserPermissions()
        {
            // Permission checks will be implemented when detailed rules are defined.
        }

        private bool HasPermission(string permissionKey)
        {
            if (_currentUser == null)
                return true;

            try
            {
                if (!_currentUser.RoleId.HasValue || _currentUser.RoleId <= 0)
                    return true;

                var userRepository = new UserRepository(_db);
                var userPermissions = userRepository.GetRolePermissionKeys(_currentUser.RoleId.Value);
                return userPermissions != null && userPermissions.Contains(permissionKey);
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                // Permission check failed - deny access
                return false;
            }
            catch (InvalidOperationException ex)
            {
                // Permission check operation failed - deny access
                return false;
            }
        }
    }
}











