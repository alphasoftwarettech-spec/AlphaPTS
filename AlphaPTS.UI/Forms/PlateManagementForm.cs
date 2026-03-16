using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AlphaPTS.Models;
using AlphaPTS.Data;
using AlphaPTS.Data.Repositories;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;
using AlphaPTS.Services;
using ClosedXML.Excel;

namespace AlphaPTS.UI.Forms
{
    public partial class PlateManagementForm : Form
    {
        private readonly PlateRepository _plateRepository;
        private readonly QuotaRepository _quotaRepository;
        private readonly string _connectionString;
        private readonly SystemLogHelper _logHelper;
        private Plate _selectedPlate;
        private int _currentUserId = 1; // TODO: Get from session
        private string _currentUsername = "Admin"; // TODO: Get from session

        private class ComboBoxItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public override string ToString()
            {
                return Name;
            }
        }

        private ListView plateListView;
        private TextBox txtPlateNumber;
        private TextBox txtMarka;
        private ComboBox cmbBlok;
        private TextBox txtAdi;
        private TextBox txtModel;
        private TextBox txtDaire;
        private TextBox txtSoyadi;
        private TextBox txtRenk;
        private ComboBox cmbCinsiyet;
        private TextBox txtGsm;
        private ComboBox cmbGrubu;
        private TextBox txtBilgi;
        private CheckBox chkActive;
        private Button btnYeni;
        private Button btnSil;
        private Button btnKaydet;
        private TextBox txtAramaFiltri;
        private List<Plate> _allPlates = new List<Plate>();
        private readonly List<ComboBoxItem> _transitionGroupItems = new List<ComboBoxItem>();
        private readonly List<ComboBoxItem> _blockItems = new List<ComboBoxItem>();
        private bool _suppressComboFilter;

        public PlateManagementForm(PlateRepository plateRepository, QuotaRepository quotaRepository, string connectionString = null)
        {
            _plateRepository = plateRepository;
            _quotaRepository = quotaRepository;
            _connectionString = connectionString ?? System.Configuration.ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
            
            // Initialize logging
            var db = new DatabaseHelper(_connectionString);
            var logRepository = new SystemLogRepository(db);
            var logService = new SystemLogService(logRepository);
            _logHelper = new SystemLogHelper(logService);
            
            EnsurePlateColumns();
            InitializeComponent();
            LoadViewSettings(); // Kaydedilmiş sütun ayarlarını yükle
            LoadPlates();

            // Başlangıçta form kapalı (pasif) olsun
            SetFormMode(FormMode.Initial);
        }

        private enum FormMode
        {
            Initial,    // Başlangıç: Form pasif, sadece "Yeni" butonu aktif
            NewRecord,  // Yeni Kayıt: Form aktif, "Vazgeç" ve "Kaydet" aktif
            EditRecord  // Düzenleme: Form aktif, "Vazgeç", "Güncelle" ve "Sil" aktif
        }

        private void SetFormMode(FormMode mode)
        {
            bool isInputEnabled = (mode != FormMode.Initial);

            // Inputları enable/disable yap
            txtPlateNumber.Enabled = isInputEnabled;
            txtMarka.Enabled = isInputEnabled;
            cmbBlok.Enabled = isInputEnabled;
            txtAdi.Enabled = isInputEnabled;
            txtModel.Enabled = isInputEnabled;
            txtDaire.Enabled = isInputEnabled;
            txtSoyadi.Enabled = isInputEnabled;
            txtRenk.Enabled = isInputEnabled;
            cmbCinsiyet.Enabled = isInputEnabled;
            txtGsm.Enabled = isInputEnabled;
            cmbGrubu.Enabled = isInputEnabled;
            txtBilgi.Enabled = isInputEnabled;
            chkActive.Enabled = isInputEnabled; // Aktif checkbox'ını da yönet

            // Buton durumlarını ayarla
            switch (mode)
            {
                case FormMode.Initial:
                    btnYeni.Text = "➕   Yeni";
                    btnYeni.BackColor = Color.FromArgb(52, 152, 219); // Mavi
                    btnYeni.ForeColor = Color.White;

                    btnKaydet.Enabled = false;
                    btnKaydet.Text = "✔   Kaydet";
                    btnKaydet.BackColor = Color.LightGray;
                    btnKaydet.ForeColor = Color.Black;

                    btnSil.Enabled = false;
                    btnSil.BackColor = Color.LightGray;
                    btnSil.ForeColor = Color.Black;

                    _selectedPlate = null;
                    break;

                case FormMode.NewRecord:
                    btnYeni.Text = "❌   Vazgeç";
                    btnYeni.BackColor = Color.FromArgb(255, 152, 0); // Turuncu
                    btnYeni.ForeColor = Color.White;

                    btnKaydet.Enabled = true;
                    btnKaydet.Text = "✔   Kaydet";
                    btnKaydet.BackColor = Color.FromArgb(46, 204, 113); // Yeşil
                    btnKaydet.ForeColor = Color.White;

                    btnSil.Enabled = false;
                    btnSil.BackColor = Color.LightGray;
                    btnSil.ForeColor = Color.Black;

                    _selectedPlate = null;
                    break;

                case FormMode.EditRecord:
                    btnYeni.Text = "❌   Vazgeç";
                    btnYeni.BackColor = Color.FromArgb(255, 152, 0); // Turuncu
                    btnYeni.ForeColor = Color.White;

                    btnKaydet.Enabled = true;
                    btnKaydet.Text = "✔   Güncelle";
                    btnKaydet.BackColor = Color.FromArgb(46, 204, 113); // Yeşil
                    btnKaydet.ForeColor = Color.White;

                    btnSil.Enabled = true;
                    btnSil.BackColor = Color.FromArgb(231, 76, 60); // Kırmızı
                    btnSil.ForeColor = Color.White;
                    break;
            }
        }

        private void EnsurePlateColumns()
        {
            try
            {
                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                {
                    conn.Open();

                    // BlockId kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD BlockId INT NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // ApartmentNumber kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD ApartmentNumber NVARCHAR(50) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // Gender kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD Gender NVARCHAR(10) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // OwnerResidentName kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD OwnerResidentName NVARCHAR(100) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // VehicleBrand kolonu (Eğer yoksa)
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD VehicleBrand NVARCHAR(50) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // VehicleModel kolonu (Eğer yoksa)
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD VehicleModel NVARCHAR(50) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // CreatedBy kolonu (Eğer yoksa)
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD CreatedBy INT NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // CreatedDate (Eğer yoksa)
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD CreatedDate DATETIME DEFAULT GETDATE() WITH VALUES", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // UpdatedDate (Eğer yoksa)
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD UpdatedDate DATETIME DEFAULT GETDATE() WITH VALUES", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // VehicleStatus kolonu (İçeride, Dışarıda, Belirsiz)
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD VehicleStatus NVARCHAR(50) DEFAULT 'Belirsiz'", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // PlateColor kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD PlateColor NVARCHAR(50) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // PlateType kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD PlateType NVARCHAR(50) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // OwnerPhone kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD OwnerPhone NVARCHAR(50) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // VehicleType kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD VehicleType NVARCHAR(50) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // VehicleColor kolonu
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("ALTER TABLE Plates ADD VehicleColor NVARCHAR(100) NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        // Kolon zaten mevcut - devam et
                    }

                    // NULL CreatedDate ve UpdatedDate değerlerini düzelt
                    try
                    {
                        new System.Data.SqlClient.SqlCommand("UPDATE Plates SET CreatedDate = GETDATE() WHERE CreatedDate IS NULL", conn).ExecuteNonQuery();
                        new System.Data.SqlClient.SqlCommand("UPDATE Plates SET UpdatedDate = GETDATE() WHERE UpdatedDate IS NULL", conn).ExecuteNonQuery();
                    }
                    catch (System.Data.SqlClient.SqlException) { }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                // Connection or schema initialization failed - log and continue
            }
            catch (InvalidOperationException ex)
            {
                // Connection not available - log and continue
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Abone Tanımlama Formu";
            this.Size = new Size(1200, 700);
            this.StartPosition = FormStartPosition.CenterScreen;

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(10)
            };

            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));  // Arama paneli (yukarıda)
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 320F)); // Form paneli
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // ListView
            mainLayout.RowStyles[0].Height = 0F;

            // Arama Filtresi Panel'i - 1. satır (yukarıda)
            var searchPanel = new Panel
            {
                Dock = DockStyle.None,
                Padding = new Padding(10, 3, 10, 3),
                BackColor = Color.WhiteSmoke,
                Size = new Size(720, 36)
            };

            // Arama başlığı kaldırıldı - sadece filtre kutusu kalıyor

            txtAramaFiltri = new TextBox
            {
                Location = new Point(100, 8),
                Width = 400,
                Height = 25,
                Font = new Font("Segoe UI", 9)
            };
            searchPanel.Controls.Add(txtAramaFiltri);
            txtAramaFiltri.HandleCreated += (s, e) => SetCueBanner(txtAramaFiltri, "Tüm Alanlarda Ara");

            var btnAra = new Button
            {
                Text = "🔍  Ara",
                Location = new Point(510, 8),
                Width = 90,
                Height = 25,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                BackColor = Color.FromArgb(23, 162, 184),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnAra.Text = "Ara";
            btnAra.Click += (s, e) =>
            {
                ApplySearch();
            };
            searchPanel.Controls.Add(btnAra);

            // Arama satırı tam genişliğe yayılmasın: 700px sabit container içinde tut
            var searchContainer = new Panel
            {
                Width = 700,
                Height = 34,
                Location = new Point(10, 6),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            searchPanel.Controls.Remove(txtAramaFiltri);
            searchPanel.Controls.Remove(btnAra);

            txtAramaFiltri.Location = new Point(0, 6);
            txtAramaFiltri.Width = 450;
            txtAramaFiltri.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnAra.Location = new Point(460, 6);
            btnAra.Height = txtAramaFiltri.Height;

            searchContainer.Controls.Add(txtAramaFiltri);
            searchContainer.Controls.Add(btnAra);
            searchPanel.Controls.Add(searchContainer);

            var formPanel = CreateFormPanel();
            // Arama filtresini okla gösterilen alana (form panelinin altına) taşı
            searchPanel.Dock = DockStyle.None;
            searchPanel.Height = 36;
            searchPanel.Width = 720;
            txtAramaFiltri.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            btnAra.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            formPanel.Controls.Add(searchPanel);
            searchPanel.BringToFront();
            Action positionSearchPanel = () =>
            {
                const int margin = 10;
                int y = Math.Max(margin, formPanel.ClientSize.Height - searchPanel.Height - margin);
                searchPanel.Location = new Point(margin, y);
            };
            formPanel.Resize += (s, e) => positionSearchPanel();
            positionSearchPanel();
            mainLayout.Controls.Add(formPanel, 0, 1);

            var listGroup = new GroupBox { Text = "", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            plateListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                Font = new Font("Segoe UI", 11, FontStyle.Bold)
            };
            plateListView.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            plateListView.HideSelection = false;

            plateListView.Columns.Add("Plaka", 100);
            plateListView.Columns.Add("Adı", 120);
            plateListView.Columns.Add("Soyadı", 120);
            plateListView.Columns.Add("Gsm", 120);
            plateListView.Columns.Add("Marka", 100);
            plateListView.Columns.Add("Model", 100);
            plateListView.Columns.Add("Renk", 80);
            plateListView.Columns.Add("Grup Adı", 150);
            plateListView.Columns.Add("Blok", 80);
            plateListView.Columns.Add("Antipassback", 80); // Antipassback eklendi
            plateListView.Columns.Add("Daire", 80);
            plateListView.Columns.Add("Cinsiyet", 80);
            plateListView.Columns.Add("Bilgi", 150);
            plateListView.Columns.Add("Kayıt Eden", 100);
            plateListView.Columns.Add("Tarih Saat", 120);
            plateListView.Columns.Add("Araç Durumu", 100);
            plateListView.SelectedIndexChanged += PlateListView_SelectedIndexChanged;
            plateListView.SizeChanged += (s, e) => AdjustPlateListLastColumnWidth();

            // Sağ tık menüsü oluştur
            var contextMenu = CreateContextMenu();
            plateListView.ContextMenuStrip = contextMenu;

            listGroup.Controls.Add(plateListView);
            mainLayout.Controls.Add(listGroup, 0, 2);

            this.Controls.Add(mainLayout);
        }

        private Label lblCreatedInfo;
        private Label lblUpdatedInfo;

        private GroupBox CreateFormPanel()
        {
            var panel = new GroupBox { Text = "Yeni Abone Tanımlama İşlemleri", Dock = DockStyle.Fill, Padding = new Padding(10), Font = new Font("Segoe UI", 12, FontStyle.Bold) };

            // Kayıt Sayısı Label'ını panel'in sağ üst köşesine ekle
            var lblKayitSayisiForm = new Label
            {
                Name = "lblKayitSayisiForm",
                Text = "Kayıt Sayısı: 0",
                AutoSize = true,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Margin = new Padding(10, 5, 10, 5)
            };
            panel.Controls.Add(lblKayitSayisiForm);
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 8,
                RowCount = 6, // Satır sayısını artırdım
                AutoSize = true
            };

            // ... (Sütun tanımları aynı kalacak)
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F)); // Buton alanı genişletildi

            var labelFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            var textFont = new Font("Segoe UI", 11F, FontStyle.Bold);

            // ... (Satır 1-4 aynı kalacak) ...
            // Satır 1: Plaka, Marka, Blok + Yeni Butonu
            layout.Controls.Add(new Label { Text = "Plaka", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 0, 0);
            txtPlateNumber = new TextBox { Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtPlateNumber, 1, 0);

            layout.Controls.Add(new Label { Text = "Marka", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 2, 0);
            txtMarka = new TextBox { Dock = DockStyle.Fill, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtMarka, 3, 0);

            layout.Controls.Add(new Label { Text = "Blok", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 4, 0);
            cmbBlok = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            cmbBlok.AutoCompleteMode = AutoCompleteMode.None;
            cmbBlok.AutoCompleteSource = AutoCompleteSource.None;
            cmbBlok.TextUpdate += (s, e) => FilterComboItems(cmbBlok, _blockItems);
            cmbBlok.DropDown += (s, e) => RestoreComboItems(cmbBlok, _blockItems);
            LoadBlocks();
            layout.Controls.Add(cmbBlok, 5, 0);

            // Satır 2: Adı, Model, Daire
            layout.Controls.Add(new Label { Text = "Adı", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 0, 1);
            txtAdi = new TextBox { Dock = DockStyle.Fill, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtAdi, 1, 1);

            layout.Controls.Add(new Label { Text = "Model", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 2, 1);
            txtModel = new TextBox { Dock = DockStyle.Fill, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtModel, 3, 1);

            layout.Controls.Add(new Label { Text = "Daire", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 4, 1);
            txtDaire = new TextBox { Dock = DockStyle.Fill, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtDaire, 5, 1);

            // Satır 3: Soyadı, Renk, Cinsiyet
            layout.Controls.Add(new Label { Text = "Soyadı", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 0, 2);
            txtSoyadi = new TextBox { Dock = DockStyle.Fill, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtSoyadi, 1, 2);

            layout.Controls.Add(new Label { Text = "Renk", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 2, 2);
            txtRenk = new TextBox { Dock = DockStyle.Fill, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtRenk, 3, 2);

            layout.Controls.Add(new Label { Text = "Cinsiyet", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 4, 2);
            cmbCinsiyet = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = textFont, Margin = new Padding(5) };
            cmbCinsiyet.Items.AddRange(new object[] { "Erkek", "Kadın" });
            layout.Controls.Add(cmbCinsiyet, 5, 2);

            // Satır 4: Gsm, Grubu, Bilgi, Aktif
            layout.Controls.Add(new Label { Text = "Gsm", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 0, 3);
            txtGsm = new TextBox { Dock = DockStyle.Fill, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtGsm, 1, 3);

            layout.Controls.Add(new Label { Text = "Grubu", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 2, 3);
            cmbGrubu = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            cmbGrubu.AutoCompleteMode = AutoCompleteMode.None;
            cmbGrubu.AutoCompleteSource = AutoCompleteSource.None;
            cmbGrubu.TextUpdate += (s, e) => FilterComboItems(cmbGrubu, _transitionGroupItems);
            cmbGrubu.DropDown += (s, e) => RestoreComboItems(cmbGrubu, _transitionGroupItems);
            LoadTransitionGroups();
            layout.Controls.Add(cmbGrubu, 3, 3);

            layout.Controls.Add(new Label { Text = "Bilgi", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleRight }, 4, 3);
            txtBilgi = new TextBox { Dock = DockStyle.Fill, Font = textFont, Margin = new Padding(3, 5, 8, 5) };
            layout.Controls.Add(txtBilgi, 5, 3);

            chkActive = new CheckBox { Text = "Aktif", Checked = true, Font = labelFont, Margin = new Padding(5, 8, 5, 5), AutoSize = true };
            layout.Controls.Add(chkActive, 6, 3);

            // Satır 5: Bilgi Etiketleri (Kayıt Eden, Tarih)
            lblCreatedInfo = new Label { Text = "", AutoSize = true, ForeColor = Color.Red, Font = new Font("Segoe UI", 9, FontStyle.Bold) }; // Kırmızı ve Kalın
            layout.Controls.Add(lblCreatedInfo, 0, 4);
            layout.SetColumnSpan(lblCreatedInfo, 4);

            lblUpdatedInfo = new Label { Text = "", AutoSize = true, ForeColor = Color.Red, Font = new Font("Segoe UI", 9, FontStyle.Bold) }; // Kırmızı ve Kalın
            layout.Controls.Add(lblUpdatedInfo, 4, 4);
            layout.SetColumnSpan(lblUpdatedInfo, 3);

            // Butonlar
            var pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                Padding = new Padding(0, 5, 0, 0),
                Margin = new Padding(0, 0, 20, 0) // Sağdan boşluk (Sola kaydırma etkisi)
            };

            btnYeni = CreateButtonWithIcon("Yeni", Color.FromArgb(52, 152, 219), "➕"); // Mavi
            btnYeni.Click += BtnYeni_Click;
            pnlButtons.Controls.Add(btnYeni);

            btnSil = CreateButtonWithIcon("Sil", Color.FromArgb(220, 53, 69), "✖"); // Kırmızı
            btnSil.Click += BtnSil_Click;
            pnlButtons.Controls.Add(btnSil);

            btnKaydet = CreateButtonWithIcon("Kaydet", Color.FromArgb(40, 167, 69), "✔"); // Yeşil
            btnKaydet.Click += BtnKaydet_Click;
            pnlButtons.Controls.Add(btnKaydet);

            // Buton panelini en sağdaki sütuna (7. sütun) ve satırlara yayalım
            layout.Controls.Add(pnlButtons, 7, 0);
            layout.SetRowSpan(pnlButtons, 4);

            panel.Controls.Add(layout);
            return panel;
        }

        private ContextMenuStrip CreateContextMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            menu.ImageScalingSize = new Size(20, 20);

            // Aracın Durumunu Değiştir (Alt menü)
            var mnuAracDurum = new ToolStripMenuItem("Aracın Durumunu Değiştir");
            mnuAracDurum.Image = CreateMenuIcon("🚗", Color.FromArgb(0, 123, 255));

            var mnuIceride = new ToolStripMenuItem("İçeride");
            mnuIceride.Image = CreateMenuIcon("✔", Color.Green);
            mnuIceride.Click += (s, e) => ChangeVehicleStatus("İçeride");
            mnuAracDurum.DropDownItems.Add(mnuIceride);

            var mnuDisarida = new ToolStripMenuItem("Dışarıda");
            mnuDisarida.Image = CreateMenuIcon("➡", Color.Blue);
            mnuDisarida.Click += (s, e) => ChangeVehicleStatus("Dışarıda");
            mnuAracDurum.DropDownItems.Add(mnuDisarida);

            var mnuBelirsiz = new ToolStripMenuItem("Belirsiz");
            mnuBelirsiz.Image = CreateMenuIcon("?", Color.Orange);
            mnuBelirsiz.Click += (s, e) => ChangeVehicleStatus("Belirsiz");
            mnuAracDurum.DropDownItems.Add(mnuBelirsiz);

            menu.Items.Add(mnuAracDurum);
            menu.Items.Add(new ToolStripSeparator());

            // Listeyi Excel'e Aktar
            var mnuExcelExport = new ToolStripMenuItem("Listeyi Excel'e Aktar");
            mnuExcelExport.Image = CreateMenuIcon("⬅", Color.FromArgb(40, 167, 69));
            mnuExcelExport.Click += BtnExcelExport_Click;
            menu.Items.Add(mnuExcelExport);

            // Dışardan Excel Listesi Al
            var mnuExcelImport = new ToolStripMenuItem("Dışardan Excel Listesi Al");
            mnuExcelImport.Image = CreateMenuIcon("➕", Color.FromArgb(0, 123, 255));
            mnuExcelImport.Click += BtnExcelImport_Click;
            menu.Items.Add(mnuExcelImport);

            // Tarih Bazlı Abonelik İşlemleri
            var mnuTarihBazli = new ToolStripMenuItem("Tarih Bazlı Abonelik İşlemleri");
            mnuTarihBazli.Image = CreateMenuIcon("📅", Color.FromArgb(111, 66, 193));
            mnuTarihBazli.Click += MnuTarihBazli_Click;
            menu.Items.Add(mnuTarihBazli);

            menu.Items.Add(new ToolStripSeparator());

            // Alanları Düzenle (Sütun seçici)
            var mnuAlanlarDuzenle = new ToolStripMenuItem("Alanları Düzenle");
            mnuAlanlarDuzenle.Image = CreateMenuIcon("📋", Color.FromArgb(52, 152, 219));
            mnuAlanlarDuzenle.Click += MnuAlanlarDuzenle_Click;
            menu.Items.Add(mnuAlanlarDuzenle);

            // Görünümü Kaydet
            var mnuGorunumKaydet = new ToolStripMenuItem("Görünümü Kaydet");
            mnuGorunumKaydet.Image = CreateMenuIcon("✔", Color.FromArgb(40, 167, 69));
            mnuGorunumKaydet.Click += MnuGorunumKaydet_Click;
            menu.Items.Add(mnuGorunumKaydet);

            // Görünümü Sıfırla
            var mnuGorunumSifirla = new ToolStripMenuItem("Görünümü Sıfırla");
            mnuGorunumSifirla.Image = CreateMenuIcon("✖", Color.FromArgb(220, 53, 69));
            mnuGorunumSifirla.Click += MnuGorunumSifirla_Click;
            menu.Items.Add(mnuGorunumSifirla);

            menu.Items.Add(new ToolStripSeparator());

            // Tüm Kameralara Gönder (ana menüde)
            var mnuKameralara = new ToolStripMenuItem("Tüm Kameralara Plaka Listesi Gönder");
            mnuKameralara.Image = CreateMenuIcon("📷", Color.FromArgb(108, 117, 125));
            mnuKameralara.Click += BtnSendToCameras_Click;
            menu.Items.Add(mnuKameralara);

            // Kameradaki Listeyi Sorgula (ana menüde)
            var mnuKameraSorgula = new ToolStripMenuItem("Kameradaki Plaka Listesini Sorgula");
            mnuKameraSorgula.Image = CreateMenuIcon("🔍", Color.FromArgb(23, 162, 184));
            mnuKameraSorgula.Click += BtnQueryCameraList_Click;
            menu.Items.Add(mnuKameraSorgula);

            menu.Items.Add(new ToolStripSeparator());

            // Özel Parametreler (Alt menü)
            var mnuOzelParametreler = new ToolStripMenuItem("Özel Parametreler");
            mnuOzelParametreler.Image = CreateMenuIcon("⚙", Color.FromArgb(108, 117, 125));

            var mnuFiltreyeGoreSil = new ToolStripMenuItem("Filtreye Göre Sil");
            mnuFiltreyeGoreSil.Image = CreateMenuIcon("🗑", Color.FromArgb(220, 53, 69));
            mnuFiltreyeGoreSil.Click += MnuFiltreyeGoreSil_Click;
            mnuOzelParametreler.DropDownItems.Add(mnuFiltreyeGoreSil);

            menu.Items.Add(mnuOzelParametreler);

            // Antipassback (Alt menü)
            var mnuAntipassback = new ToolStripMenuItem("Antipassback");
            mnuAntipassback.Image = CreateMenuIcon("🔒", Color.FromArgb(255, 193, 7));

            var mnuAntipassbackAktif = new ToolStripMenuItem("Aktif");
            mnuAntipassbackAktif.Image = CreateMenuIcon("✔", Color.Green);
            mnuAntipassbackAktif.Click += (s, e) => SetAntipassback(true);
            mnuAntipassback.DropDownItems.Add(mnuAntipassbackAktif);

            var mnuAntipassbackPasif = new ToolStripMenuItem("Pasif");
            mnuAntipassbackPasif.Image = CreateMenuIcon("✖", Color.Red);
            mnuAntipassbackPasif.Click += (s, e) => SetAntipassback(false);
            mnuAntipassback.DropDownItems.Add(mnuAntipassbackPasif);

            menu.Items.Add(mnuAntipassback);

            return menu;
        }

        private Image CreateMenuIcon(string text, Color color)
        {
            var bmp = new Bitmap(20, 20);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (var brush = new SolidBrush(color))
                using (var font = new Font("Segoe UI Emoji", 12, FontStyle.Regular))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(text, font, brush, new RectangleF(0, 0, 20, 20), sf);
                }
            }
            return bmp;
        }

        private void ChangeVehicleStatus(string status)
        {
            if (_selectedPlate == null)
            {
                MessageBox.Show("Lütfen bir abone seçin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string sql = "UPDATE Plates SET VehicleStatus = @Status WHERE Id = @Id";
                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                {
                    conn.Open();
                    var cmd = new System.Data.SqlClient.SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@Status", status);
                    cmd.Parameters.AddWithValue("@Id", _selectedPlate.Id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show($"Araç durumu '{status}' olarak güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadPlates();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Hata: Invalid operation", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Geçersiz parametre: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Veritabanı null değeri hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetAntipassback(bool enabled)
        {
            if (_selectedPlate == null)
            {
                MessageBox.Show("Lütfen bir abone seçin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string sql = "UPDATE Plates SET AntipassbackEnabled = @Enabled WHERE Id = @Id";
                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                {
                    conn.Open();
                    var cmd = new System.Data.SqlClient.SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@Enabled", enabled);
                    cmd.Parameters.AddWithValue("@Id", _selectedPlate.Id);
                    cmd.ExecuteNonQuery();
                }

                string statusText = enabled ? "Aktif" : "Pasif";
                MessageBox.Show($"Antipassback {statusText} yapıldı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadPlates();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Hata: Invalid operation", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Geçersiz parametre: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Veritabanı null değeri hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MnuFiltreyeGoreSil_Click(object sender, EventArgs e)
        {
            try
            {
                // Mevcut filtrelenmiş kayıt sayısını al
                int kayitSayisi = plateListView.Items.Count;

                if (kayitSayisi == 0)
                {
                    MessageBox.Show("Silinecek kayıt bulunamadı!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string mesaj = kayitSayisi == _plateRepository.GetAll().Count()
                    ? $"TÜM ABONELER silinecek! ({kayitSayisi} kayıt)\n\nBu işlem geri alınamaz!\n\nDevam etmek istiyor musunuz?"
                    : $"Filtrelenmiş {kayitSayisi} abone silinecek!\n\nBu işlem geri alınamaz!\n\nDevam etmek istiyor musunuz?";

                var result = MessageBox.Show(mesaj, "Filtreye Göre Sil - Onay",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

                if (result != DialogResult.Yes)
                    return;

                // İkinci onay (güvenlik için)
                var result2 = MessageBox.Show("Bu işlemi ONAYLIYOR musunuz?\n\nSilinen kayıtlar geri getirilemez!",
                    "Son Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Stop, MessageBoxDefaultButton.Button2);

                if (result2 != DialogResult.Yes)
                    return;

                // Filtrelenmiş kayıtları sil
                int silinenSayisi = 0;
                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                {
                    conn.Open();

                    foreach (ListViewItem item in plateListView.Items)
                    {
                        if (item.Tag is Plate plate)
                        {
                            var cmd = new System.Data.SqlClient.SqlCommand("DELETE FROM Plates WHERE Id = @Id", conn);
                            cmd.Parameters.AddWithValue("@Id", plate.Id);
                            cmd.ExecuteNonQuery();
                            silinenSayisi++;
                        }
                    }
                }

                MessageBox.Show($"{silinenSayisi} abone başarıyla silindi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadPlates();
                ClearForm();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı silme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Silme hatası: Invalid operation", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Silme hatası - Geçersiz parametre: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Silme hatası - Veritabanı null değeri: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Button CreateButtonWithIcon(string text, Color bgColor, string icon)
        {
            var btn = new Button
            {
                Text = icon + "   " + text,
                Width = 120,
                Height = 45,
                BackColor = bgColor,
                ForeColor = Color.White, // Varsayılan olarak beyaz yazı
                Font = new Font("Segoe UI", 10, FontStyle.Bold), // Kalın punto
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(15, 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(5)
            };
            btn.FlatAppearance.BorderSize = 0;

            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var rect = btn.ClientRectangle;
                rect.Width--; rect.Height--;
                using (var path = GetRoundedRectangle(rect, 20))
                using (var brush = new SolidBrush(btn.BackColor))
                // using (var pen = new Pen(Color.LightGray, 1)) // Kenarlık istemiyoruz
                {
                    e.Graphics.FillPath(brush, path);
                    // e.Graphics.DrawPath(pen, path);

                    var textSize = e.Graphics.MeasureString(btn.Text, btn.Font);
                    var x = btn.Padding.Left;
                    var y = (btn.Height - textSize.Height) / 2;

                    using (var textBrush = new SolidBrush(btn.ForeColor))
                    {
                        e.Graphics.DrawString(btn.Text, btn.Font, textBrush, x, y);
                    }
                }
            };

            // Tam oval için region da atayalım
            btn.Region = new System.Drawing.Region(GetRoundedRectangle(new Rectangle(0, 0, 120, 45), 20));

            return btn;
        }

        private System.Drawing.Drawing2D.GraphicsPath GetRoundedRectangle(Rectangle bounds, int radius)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            int diameter = radius * 2;
            var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void LoadTransitionGroups()
        {
            try
            {
                _transitionGroupItems.Clear();

                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloGecisGruplari (Turkish) - gerçek column adları
                    var cmd = new System.Data.SqlClient.SqlCommand("SELECT ID, Adi FROM TabloGecisGruplari WHERE Aktif = 1 ORDER BY Adi", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            _transitionGroupItems.Add(new ComboBoxItem { Id = reader.GetInt32(0), Name = reader.GetString(1) });
                        }
                    }
                }

                RestoreComboItems(cmbGrubu, _transitionGroupItems);
                cmbGrubu.SelectedIndex = -1;
                cmbGrubu.Text = "";
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.LoadTransitionGroups] SQL Error: {sqlEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.LoadTransitionGroups] Error: {ex.Message}");
            }
        }

        private void LoadBlocks()
        {
            try
            {
                _blockItems.Clear();

                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri)
                    var cmd = new System.Data.SqlClient.SqlCommand("SELECT ID, BlokAdi FROM TabloBloklar WHERE Aktif = 1 ORDER BY BlokAdi", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            _blockItems.Add(new ComboBoxItem { Id = reader.GetInt32(0), Name = reader.GetString(1) });
                        }
                    }
                }

                RestoreComboItems(cmbBlok, _blockItems);
                cmbBlok.SelectedIndex = -1;
                cmbBlok.Text = "";
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.LoadBlocks] SQL Error: {sqlEx.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.LoadBlocks] Error: {ex.Message}");
            }
        }

        private int LoadPlateTransitionGroup(int plateId)
        {
            return _plateRepository.GetPlateGroupId(plateId);
        }

        private void LoadPlates()
        {
            plateListView.Items.Clear();

            try
            {
                _allPlates = _plateRepository.GetAll();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı bağlantı hatası:\n{ex.Message}\n\nLütfen veritabanı bağlantısını kontrol edin.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Veri yükleme işlemi başarısız:\n{ex.Message}\n\nLütfen tekrar deneyin.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Veritabanı null değeri hatası:\n{ex.Message}\n\nLütfen veritabanını kontrol edin.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            RefreshListView(_allPlates);
        }

        private void RefreshListView(List<Plate> plates)
        {
            plateListView.Items.Clear();

            foreach (var plate in plates)
            {
                // Geçiş grubu adını al
                string grupAdi = "";
                int groupId = LoadPlateTransitionGroup(plate.Id);
                if (groupId > 0)
                {
                    foreach (ComboBoxItem item2 in cmbGrubu.Items)
                    {
                        if (item2.Id == groupId)
                        {
                            grupAdi = item2.Name;
                            break;
                        }
                    }
                }

                // Blok adını bul
                string blokAdi = "";
                if (plate.BlockId.HasValue)
                {
                    foreach (ComboBoxItem blokItem in cmbBlok.Items)
                    {
                        if (blokItem.Id == plate.BlockId.Value)
                        {
                            blokAdi = blokItem.Name;
                            break;
                        }
                    }
                }

                // Antipassback varsayılan olarak false (Checkbox koyabiliriz ama şimdilik sabit)
                string antipassback = "X"; // Checkbox eklenirse oradan alınacak

                var item = new ListViewItem(plate.PlateNumber);
                item.SubItems.Add(plate.OwnerName ?? "");  // Adı
                item.SubItems.Add(plate.OwnerResidentName ?? "");  // Soyadı
                item.SubItems.Add(plate.OwnerPhone ?? "");  // Gsm
                item.SubItems.Add(plate.VehicleBrand ?? "");  // Marka
                item.SubItems.Add(plate.VehicleModel ?? "");  // Model
                item.SubItems.Add(plate.VehicleColor ?? "");  // Renk
                item.SubItems.Add(grupAdi);  // Grup Adı
                item.SubItems.Add(blokAdi);  // Blok
                item.SubItems.Add(antipassback); // Antipassback
                item.SubItems.Add(plate.ApartmentNumber ?? "");  // Daire
                item.SubItems.Add(plate.Gender ?? "");  // Cinsiyet
                item.SubItems.Add(plate.Notes ?? "");  // Bilgi
                item.SubItems.Add(plate.CreatedBy?.ToString() ?? "Sistem"); // Kayıt Eden
                item.SubItems.Add(plate.CreatedDate.ToString("dd.MM.yyyy HH:mm")); // Tarih Saat
                item.SubItems.Add(plate.IsActive ? "Aktif" : "Pasif"); // Araç Durumu
                item.Tag = plate;
                item.BackColor = plate.IsActive ? Color.White : Color.LightGray;
                plateListView.Items.Add(item);
            }

            // Araç durumu kolonunu PlateCurrentVehicles tablosuna göre güncelle
            int statusColumnIndex = plateListView.Columns.Count - 1;
            foreach (ListViewItem item in plateListView.Items)
            {
                if (item.Tag is Plate p && statusColumnIndex >= 0 && item.SubItems.Count > statusColumnIndex)
                {
                    item.SubItems[statusColumnIndex].Text = GetVehicleStatusText(p.Id);
                }
            }

            // Kayıt sayısını güncelle
            UpdateRecordCount();
            AdjustPlateListLastColumnWidth();
        }

        private void UpdateRecordCount()
        {
            // Form panel'deki kayıt sayısı label'ını bul ve güncelle
            foreach (Control control in this.Controls)
            {
                if (control is TableLayoutPanel mainLayout)
                {
                    foreach (Control row in mainLayout.Controls)
                    {
                        if (row is GroupBox formPanel)
                        {
                            foreach (Control item in formPanel.Controls)
                            {
                                if (item is Label label && label.Name == "lblKayitSayisiForm")
                                {
                                    label.Text = $"Kayıt Sayısı: {plateListView.Items.Count}";
                                    return;
                                }
                            }
                        }
                    }
                }
            }
        }

        private void AdjustPlateListLastColumnWidth()
        {
            try
            {
                if (plateListView == null || plateListView.Columns.Count == 0)
                    return;

                var lastIndex = plateListView.Columns.Count - 1;
                var available = plateListView.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6;
                var used = 0;
                for (int i = 0; i < lastIndex; i++)
                {
                    used += plateListView.Columns[i].Width;
                }

                var lastWidth = available - used;
                if (lastWidth < 120) lastWidth = 120;
                plateListView.Columns[lastIndex].Width = lastWidth;
            }
            catch
            {
            }
        }

        private string GetVehicleStatusText(int plateId)
        {
            try
            {
                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                using (var cmd = new System.Data.SqlClient.SqlCommand(@"
                    SELECT VehicleStatus FROM Plates WHERE Id = @PlateId", conn))
                {
                    cmd.Parameters.AddWithValue("@PlateId", plateId);
                    conn.Open();
                    var result = cmd.ExecuteScalar();

                    if (result == null || result == System.DBNull.Value)
                        return "Belirsiz";

                    return result.ToString();
                }
            }
            catch
            {
                return "Belirsiz";
            }
        }

        private void UpdateFormState()
        {
            // Artık SetFormMode kullanılıyor, bu metod silinebilir veya içi boş bırakılabilir.
        }

        private void MnuTarihBazli_Click(object sender, EventArgs e)
        {
            if (plateListView.SelectedItems.Count == 0)
            {
                MessageBox.Show("Lütfen önce bir abone seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedItem = plateListView.SelectedItems[0];
            if (selectedItem.Tag is Plate plate)
            {
                using (var dialog = new DateBasedAccessDialog(plate.Id, plate.PlateNumber))
                {
                    dialog.ShowDialog(this);
                }
            }
        }

        private void BtnYeni_Click(object sender, EventArgs e)
        {
            if (btnYeni.Text.Contains("Yeni"))
            {
                // Yeni Kayıt moduna geç
                plateListView.SelectedItems.Clear(); // Önce seçimi kaldır (Initial moda geçer)
                ClearFormFieldsOnly();
                SetFormMode(FormMode.NewRecord); // Sonra Yeni Kayıt moduna zorla
                txtPlateNumber.Focus();
            }
            else
            {
                // Vazgeç -> Başlangıç moduna dön
                plateListView.SelectedItems.Clear(); // Seçimi kaldır (Otomatik Initial moda geçer)
                ClearFormFieldsOnly();
                SetFormMode(FormMode.Initial); // Garanti olsun diye tekrar çağır
            }
        }

        private void BtnSil_Click(object sender, EventArgs e)
        {
            if (_selectedPlate == null)
            {
                MessageBox.Show("Lütfen silmek istediğiniz kaydı seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"{_selectedPlate.PlateNumber} plakalı abone kaydını silmek istediğinizden emin misiniz?\nBu işlem geri alınamaz.", "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    _plateRepository.Delete(_selectedPlate.Id);
                    
                    // 📝 LOG: Plaka silindi
                    _logHelper.LogPlateDeleted(
                        userId: _currentUserId,
                        username: _currentUsername,
                        plateNumber: _selectedPlate.PlateNumber
                    );
                    
                    MessageBox.Show("Kayıt başarıyla silindi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadPlates();
                    ClearForm();
                    SetFormMode(FormMode.Initial);
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    MessageBox.Show($"Veritabanı silme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"Silme hatası - Geçersiz işlem: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (System.Data.SqlTypes.SqlNullValueException ex)
                {
                    MessageBox.Show($"Silme hatası - Veritabanı null değeri: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPlateNumber.Text))
            {
                MessageBox.Show("Plaka numarası boş olamaz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Clean plate - remove emojis and special characters
            string cleanPlate = System.Text.RegularExpressions.Regex.Replace(txtPlateNumber.Text.Trim().ToUpper(), @"[^A-Z0-9\-]", "");
            txtPlateNumber.Text = cleanPlate; // Update the form field

            // Plaka kontrolü (Aktif veya Pasif tüm kayıtları ara)
            var existingPlate = _plateRepository.GetByPlateNumberAll(cleanPlate);

            if (_selectedPlate == null) // Yeni kayıt modu
            {
                if (existingPlate != null)
                {
                    if (existingPlate.IsActive)
                    {
                        MessageBox.Show($"'{existingPlate.PlateNumber}' plakası sistemde zaten aktif olarak kayıtlı!", "Kayıt Mevcut", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    else
                    {
                        // Pasif kayıt var, geri getirelim mi?
                        if (MessageBox.Show("Bu plaka daha önce silinmiş (arşivde). Bilgileri güncellenerek tekrar aktif edilsin mi?", "Arşiv Kaydı Bulundu", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            _selectedPlate = existingPlate; // O kaydı seç (ID'si ile)
                            _selectedPlate.IsActive = true; // Aktif yap
                            chkActive.Checked = true; // Formdaki checkbox'ı da güncelle
                            SetFormMode(FormMode.EditRecord); // Edit moduna geç
                        }
                        else
                        {
                            return;
                        }
                    }
                }
            }
            else // Güncelleme modu
            {
                // Plaka değiştiyse ve yeni plaka başkasında varsa (aktif veya pasif)
                if (existingPlate != null && existingPlate.Id != _selectedPlate.Id)
                {
                    MessageBox.Show($"'{existingPlate.PlateNumber}' plakası başka bir kayıtta (aktif veya silinmiş) kullanılıyor!", "Çakışma", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            try
            {
                // Blok ID (seçili veya elle yazılan)
                int? blockId = ResolveBlockIdFromCombo(cmbBlok);

                // Daire
                string apartment = string.IsNullOrWhiteSpace(txtDaire.Text) ? null : txtDaire.Text.Trim();

                // Cinsiyet
                string gender = cmbCinsiyet.SelectedIndex >= 0 ? cmbCinsiyet.SelectedItem.ToString() : null;

                // Geçiş Grubu (seçili veya elle yazılan)
                int groupId = ResolveTransitionGroupIdFromCombo(cmbGrubu);

                if (_selectedPlate == null)
                {
                    // Yeni kayıt
                    var plate = new Plate
                    {
                        PlateNumber = cleanPlate,
                        OwnerName = txtAdi.Text.Trim(),
                        OwnerResidentName = txtSoyadi.Text.Trim(),
                        OwnerPhone = txtGsm.Text.Trim(),
                        VehicleBrand = txtMarka.Text.Trim(),
                        VehicleModel = txtModel.Text.Trim(),
                        VehicleColor = txtRenk.Text.Trim(),
                        IsActive = true,
                        Notes = txtBilgi.Text.Trim(),
                        CreatedDate = DateTime.Now,
                        UpdatedDate = DateTime.Now,
                        BlockId = blockId,
                        ApartmentNumber = apartment,
                        Gender = gender
                    };

                    _plateRepository.Add(plate);

                    var addedPlate = _plateRepository.GetByPlateNumber(plate.PlateNumber.ToUpper());
                    if (addedPlate != null)
                    {
                        _selectedPlate = addedPlate; // ID'si olan nesneyi al

                        // Geçiş Grubu kaydet
                        _plateRepository.UpdatePlateGroup(_selectedPlate.Id, groupId);
                        
                        // 📝 LOG: Plaka eklendi
                        _logHelper.LogPlateAdded(
                            userId: _currentUserId,
                            username: _currentUsername,
                            plateNumber: plate.PlateNumber,
                            details: $"Sahip: {plate.OwnerName}, Araç: {plate.VehicleBrand} {plate.VehicleModel}"
                        );
                    }

                    MessageBox.Show("Abone kaydı başarıyla eklendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // Güncelleme
                    // ID ve diğer sabit alanları koru, formdaki verilerle güncelle
                    _selectedPlate.PlateNumber = txtPlateNumber.Text.Trim().ToUpper(); // Plakayı da güncelle (eğer değiştiyse)
                    _selectedPlate.OwnerName = txtAdi.Text.Trim();
                    _selectedPlate.OwnerResidentName = txtSoyadi.Text.Trim();
                    _selectedPlate.OwnerPhone = txtGsm.Text.Trim();
                    _selectedPlate.VehicleBrand = txtMarka.Text.Trim();
                    _selectedPlate.VehicleModel = txtModel.Text.Trim();
                    _selectedPlate.VehicleColor = txtRenk.Text.Trim();
                    _selectedPlate.Notes = txtBilgi.Text.Trim();
                    _selectedPlate.UpdatedDate = DateTime.Now;
                    _selectedPlate.BlockId = blockId;
                    _selectedPlate.ApartmentNumber = apartment;
                    _selectedPlate.Gender = gender;

                    _plateRepository.Update(_selectedPlate);

                    // Geçiş Grubu güncelle
                    _plateRepository.UpdatePlateGroup(_selectedPlate.Id, groupId);

                    MessageBox.Show("Abone kaydı başarıyla güncellendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                LoadPlates();
                ClearForm();
                SetFormMode(FormMode.Initial);
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı kaydetme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Kaydetme hatası - Geçersiz işlem: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show($"Kaydetme hatası - Geçersiz parametre: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Data.SqlTypes.SqlNullValueException ex)
            {
                MessageBox.Show($"Kaydetme hatası - Veritabanı null değeri: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearForm()
        {
            ClearFormFieldsOnly();
            plateListView.SelectedItems.Clear();
        }

        private void ClearFormFieldsOnly()
        {
            txtPlateNumber.Clear();
            txtMarka.Clear();
            cmbBlok.SelectedIndex = -1;
            cmbBlok.Text = "";
            txtAdi.Clear();
            txtModel.Clear();
            txtDaire.Clear();
            txtSoyadi.Clear();
            txtRenk.Clear();
            cmbCinsiyet.SelectedIndex = -1;
            txtGsm.Clear();
            txtBilgi.Clear();
            if (chkActive != null) chkActive.Checked = true;
            cmbGrubu.SelectedIndex = -1;
            cmbGrubu.Text = "";

            if (lblCreatedInfo != null) lblCreatedInfo.Text = "";
            if (lblUpdatedInfo != null) lblUpdatedInfo.Text = "";
        }

        private void PlateListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (plateListView.SelectedItems.Count == 0)
            {
                _selectedPlate = null;
                // Seçim kaldırıldığında formu başlangıç moduna döndür
                SetFormMode(FormMode.Initial);
                ClearFormFieldsOnly(); // Sadece inputları temizle, listeyi temizleme
                return;
            }

            var plate = plateListView.SelectedItems[0].Tag as Plate;
            if (plate == null) return;

            // ... Verileri doldur ...

            _selectedPlate = plate;
            // ...

            // Clean plate - remove emojis and special characters
            string cleanPlate = System.Text.RegularExpressions.Regex.Replace(plate.PlateNumber ?? "", @"[^A-Z0-9\-]", "");
            txtPlateNumber.Text = cleanPlate;
            txtAdi.Text = plate.OwnerName ?? "";
            txtSoyadi.Text = plate.OwnerResidentName ?? "";
            txtGsm.Text = plate.OwnerPhone ?? "";
            txtMarka.Text = plate.VehicleBrand ?? "";
            txtModel.Text = plate.VehicleModel ?? "";
            txtRenk.Text = plate.VehicleColor ?? "";
            txtBilgi.Text = plate.Notes ?? "";
            chkActive.Checked = plate.IsActive;

            lblCreatedInfo.Text = $"Kayıt: {plate.CreatedBy?.ToString() ?? "Sistem"} ({plate.CreatedDate:dd.MM.yyyy HH:mm})";
            lblUpdatedInfo.Text = $"Güncelleme: {plate.UpdatedDate:dd.MM.yyyy HH:mm}";

            // Blok
            cmbBlok.SelectedIndex = -1;
            cmbBlok.Text = "";
            if (plate.BlockId.HasValue)
            {
                for (int i = 0; i < cmbBlok.Items.Count; i++)
                {
                    var blokItem = (ComboBoxItem)cmbBlok.Items[i];
                    if (blokItem.Id == plate.BlockId.Value)
                    {
                        cmbBlok.SelectedIndex = i;
                        break;
                    }
                }
            }
            else
            {
                cmbBlok.SelectedIndex = -1;
                cmbBlok.Text = "";
            }

            // Daire
            txtDaire.Text = plate.ApartmentNumber ?? "";

            // Cinsiyet
            if (!string.IsNullOrEmpty(plate.Gender))
            {
                int idx = cmbCinsiyet.Items.IndexOf(plate.Gender);
                if (idx >= 0)
                    cmbCinsiyet.SelectedIndex = idx;
                else
                    cmbCinsiyet.SelectedIndex = -1;
            }
            else
            {
                cmbCinsiyet.SelectedIndex = -1;
            }

            // Geçiş Grubu yükle
            int groupId = LoadPlateTransitionGroup(plate.Id);
            cmbGrubu.SelectedIndex = -1;
            cmbGrubu.Text = "";
            for (int i = 0; i < cmbGrubu.Items.Count; i++)
            {
                var item = (ComboBoxItem)cmbGrubu.Items[i];
                if (item.Id == groupId)
                {
                    cmbGrubu.SelectedIndex = i;
                    break;
                }
            }
            if (cmbGrubu.SelectedIndex < 0)
                cmbGrubu.Text = "";

            SetFormMode(FormMode.EditRecord);
        }

        private void BtnExcelImport_Click(object sender, EventArgs e)
        {
            using (var form = new ExcelImportForm())
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    LoadPlates();
                }
            }
        }

        private void BtnExcelExport_Click(object sender, EventArgs e)
        {
            using (var saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Filter = "Excel 2007+ (XLSX)|*.xlsx|Excel 97-2003 (XLS)|*.xls";
                saveFileDialog.Title = "Excel Dosyası Kaydet";
                saveFileDialog.FileName = $"Aboneler_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                saveFileDialog.FilterIndex = 1;

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var plates = _plateRepository.GetAll();

                        if (saveFileDialog.FileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase))
                        {
                            // XLS formatı (HTML olarak kaydet)
                            ExportToXlsHtml(saveFileDialog.FileName, plates);
                        }
                        else
                        {
                            // XLSX formatı (ClosedXML kullan)
                            ExportToXlsx(saveFileDialog.FileName, plates);
                        }

                        MessageBox.Show($"{plates.Count()} abone kaydı başarıyla dışa aktarıldı!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (System.IO.IOException ex)
                    {
                        MessageBox.Show($"Dosya yazma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch (System.Data.SqlClient.SqlException ex)
                    {
                        MessageBox.Show($"Veritabanından veri okuma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch (InvalidOperationException ex)
                    {
                        MessageBox.Show($"Excel yazma işlemi başarısız: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        MessageBox.Show($"Dosya erişim hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ExportToXlsx(string filePath, IEnumerable<Plate> plates)
        {
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Aboneler");

                // Header
                worksheet.Cell(1, 1).Value = "Plaka";
                worksheet.Cell(1, 2).Value = "Adı";
                worksheet.Cell(1, 3).Value = "Soyadı";
                worksheet.Cell(1, 4).Value = "GSM";
                worksheet.Cell(1, 5).Value = "Marka";
                worksheet.Cell(1, 6).Value = "Model";
                worksheet.Cell(1, 7).Value = "Renk";
                worksheet.Cell(1, 8).Value = "Bilgi";
                worksheet.Cell(1, 9).Value = "Durum";

                // Header style
                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightGray;

                // Data
                int row = 2;
                foreach (var plate in plates)
                {
                    string vehicleStatus = !string.IsNullOrEmpty(plate.VehicleStatus) ? plate.VehicleStatus : "Belirsiz";

                    worksheet.Cell(row, 1).Value = plate.PlateNumber;
                    worksheet.Cell(row, 2).Value = plate.OwnerName ?? "";
                    worksheet.Cell(row, 3).Value = plate.OwnerResidentName ?? "";
                    worksheet.Cell(row, 4).Value = plate.OwnerPhone ?? "";
                    worksheet.Cell(row, 5).Value = plate.VehicleBrand ?? "";
                    worksheet.Cell(row, 6).Value = plate.VehicleModel ?? "";
                    worksheet.Cell(row, 7).Value = plate.VehicleColor ?? "";
                    worksheet.Cell(row, 8).Value = plate.Notes ?? "";
                    worksheet.Cell(row, 9).Value = vehicleStatus;

                    row++;
                }

                // Auto fit columns
                worksheet.Columns().AdjustToContents();

                workbook.SaveAs(filePath);
            }
        }

        private void ExportToXlsHtml(string filePath, IEnumerable<Plate> plates)
        {
            // .xls formatını Excel XML olarak kaydet (ClosedXML aracılığıyla)
            // Gerçek binary .xls yerine XML-based format kullan
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Aboneler");

                // Header
                worksheet.Cell(1, 1).Value = "Plaka";
                worksheet.Cell(1, 2).Value = "Adı";
                worksheet.Cell(1, 3).Value = "Soyadı";
                worksheet.Cell(1, 4).Value = "GSM";
                worksheet.Cell(1, 5).Value = "Marka";
                worksheet.Cell(1, 6).Value = "Model";
                worksheet.Cell(1, 7).Value = "Renk";
                worksheet.Cell(1, 8).Value = "Bilgi";
                worksheet.Cell(1, 9).Value = "Durum";

                // Header style
                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightGray;

                // Data
                int row = 2;
                foreach (var plate in plates)
                {
                    string vehicleStatus = !string.IsNullOrEmpty(plate.VehicleStatus) ? plate.VehicleStatus : "Belirsiz";

                    worksheet.Cell(row, 1).Value = plate.PlateNumber;
                    worksheet.Cell(row, 2).Value = plate.OwnerName ?? "";
                    worksheet.Cell(row, 3).Value = plate.OwnerResidentName ?? "";
                    worksheet.Cell(row, 4).Value = plate.OwnerPhone ?? "";
                    worksheet.Cell(row, 5).Value = plate.VehicleBrand ?? "";
                    worksheet.Cell(row, 6).Value = plate.VehicleModel ?? "";
                    worksheet.Cell(row, 7).Value = plate.VehicleColor ?? "";
                    worksheet.Cell(row, 8).Value = plate.Notes ?? "";
                    worksheet.Cell(row, 9).Value = vehicleStatus;

                    row++;
                }

                // Auto fit columns
                worksheet.Columns().AdjustToContents();

                // .xls olarak kaydet (ClosedXML xlsx formatında kaydeder ama .xls uzantısı ile)
                workbook.SaveAs(filePath);
            }
        }

        private void BtnSendToCameras_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Tüm aktif aboneler, tüm aktif kameralara beyaz liste olarak gönderilecek.\n\nDevam etmek istiyor musunuz?",
                "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                // Aktif plakaları al
                var plates = _plateRepository.GetAll().Where(p => p.IsActive).ToList();
                if (plates.Count == 0)
                {
                    MessageBox.Show("Gönderilecek aktif abone bulunamadı!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Aktif kameraları al
                var cameras = new System.Collections.Generic.List<CameraInfo>();
                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloKamera (Turkish) kullan
                    var cmd = new System.Data.SqlClient.SqlCommand("SELECT ID, Adi, IpAdresi, Port, KullaniciAdi, Sifre FROM TabloKamera WHERE Aktif = 1", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            cameras.Add(new CameraInfo
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                IpAddress = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Port = reader.IsDBNull(3) ? 37777 : reader.GetInt32(3),
                                Username = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                Password = reader.IsDBNull(5) ? "" : reader.GetString(5)
                            });
                        }
                    }
                }

                if (cameras.Count == 0)
                {
                    MessageBox.Show("Aktif kamera bulunamadı!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int totalSuccess = 0;
                int totalFailed = 0;

                // Her kameraya bağlan ve plakaları gönder
                foreach (var camera in cameras)
                {
                    try
                    {
                        // Kameraya bağlan
                        var deviceInfo = new NetSDKCS.NET_DEVICEINFO_Ex();
                        IntPtr loginId = NetSDKCS.NETClient.LoginWithHighLevelSecurity(
                            camera.IpAddress,
                            (ushort)camera.Port,
                            camera.Username,
                            camera.Password,
                            NetSDKCS.EM_LOGIN_SPAC_CAP_TYPE.TCP,
                            IntPtr.Zero,
                            ref deviceInfo);

                        if (loginId == IntPtr.Zero)
                        {
                            totalFailed += plates.Count;
                            continue;
                        }

                        // Plakaları gönder
                        foreach (var plate in plates)
                        {
                            bool result = AlphaPTS.UI.Services.CameraPlateService.AddToWhiteList(
                                loginId,
                                plate.PlateNumber,
                                plate.OwnerName ?? "");

                            if (result) totalSuccess++;
                            else totalFailed++;

                            System.Threading.Thread.Sleep(30);
                        }

                        // Bağlantıyı kapat
                        NetSDKCS.NETClient.Logout(loginId);
                    }
                    catch (System.Net.Sockets.SocketException ex)
                    {
                        // Kamera bağlantı hatası - bu kamera atlanır
                        totalFailed += plates.Count;
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        // Kimlik doğrulama hatası - bu kamera atlanır
                        totalFailed += plates.Count;
                    }
                    catch (ArgumentException ex)
                    {
                        // Geçersiz parametre - bu kamera atlanır
                        totalFailed += plates.Count;
                    }
                    catch (System.Runtime.InteropServices.SEHException ex)
                    {
                        // SDK çağrısı hatası - bu kamera atlanır
                        totalFailed += plates.Count;
                    }
                }

                MessageBox.Show($"Kameralara gönderme tamamlandı!\n\nBaşarılı: {totalSuccess}\nBaşarısız: {totalFailed}",
                    "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanından kamera/plaka verisi okuma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"Kamera işlemi başarısız: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Net.Sockets.SocketException ex)
            {
                MessageBox.Show($"Ağ bağlantısı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnQueryCameraList_Click(object sender, EventArgs e)
        {
            try
            {
                var cameras = new System.Collections.Generic.List<CameraInfo>();
                using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloKamera (Turkish) kullan
                    var cmd = new System.Data.SqlClient.SqlCommand("SELECT ID, Adi, IpAdresi, Port, KullaniciAdi, Sifre FROM TabloKamera WHERE Aktif = 1", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            cameras.Add(new CameraInfo
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                IpAddress = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Port = reader.IsDBNull(3) ? 37777 : reader.GetInt32(3),
                                Username = reader.IsDBNull(4) ? "admin" : reader.GetString(4),
                                Password = reader.IsDBNull(5) ? "" : reader.GetString(5)
                            });
                        }
                    }
                }

                if (cameras.Count == 0)
                {
                    MessageBox.Show("Aktif kamera bulunamadı!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var resultBuilder = new System.Text.StringBuilder();
                resultBuilder.AppendLine("=== KAMERALARDA KAYITLI PLAKALAR ===\n");

                foreach (var camera in cameras)
                {
                    resultBuilder.AppendLine($"📷 {camera.Name} ({camera.IpAddress}):");

                    try
                    {
                        NetSDKCS.NET_DEVICEINFO_Ex deviceInfo = new NetSDKCS.NET_DEVICEINFO_Ex();
                        IntPtr loginId = NetSDKCS.NETClient.LoginWithHighLevelSecurity(
                            camera.IpAddress,
                            (ushort)camera.Port,
                            camera.Username,
                            camera.Password,
                            NetSDKCS.EM_LOGIN_SPAC_CAP_TYPE.TCP,
                            IntPtr.Zero,
                            ref deviceInfo);

                        if (loginId == IntPtr.Zero)
                        {
                            resultBuilder.AppendLine("   ❌ Bağlantı başarısız!\n");
                            continue;
                        }

                        var plates = AlphaPTS.UI.Services.CameraPlateService.FindWhiteList(loginId);

                        if (plates.Count == 0)
                        {
                            resultBuilder.AppendLine("   (Kayıtlı plaka yok)\n");
                        }
                        else
                        {
                            resultBuilder.AppendLine($"   ✅ {plates.Count} plaka bulundu:");
                            foreach (var plate in plates.Take(20))
                            {
                                resultBuilder.AppendLine($"      - {plate.PlateNumber} ({plate.OwnerName})");
                            }
                            if (plates.Count > 20)
                            {
                                resultBuilder.AppendLine($"      ... ve {plates.Count - 20} plaka daha");
                            }
                            resultBuilder.AppendLine();
                        }

                        NetSDKCS.NETClient.Logout(loginId);
                    }
                    catch (System.Net.Sockets.SocketException sockEx)
                    {
                        resultBuilder.AppendLine($"   ❌ Socket Hatası: {sockEx.Message}\n");
                    }
                    catch (System.TimeoutException timeEx)
                    {
                        resultBuilder.AppendLine($"   ❌ Zaman Aşımı: {timeEx.Message}\n");
                    }
                    catch (Exception ex)
                    {
                        resultBuilder.AppendLine($"   ❌ Hata: {ex.Message}\n");
                        System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.KameraPlakaSorgula] Inner Exception: {ex}");
                    }
                }

                MessageBox.Show(resultBuilder.ToString(), "Kamera Plaka Listesi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Net.Sockets.SocketException sockEx)
            {
                MessageBox.Show($"Ağ bağlantı hatası: {sockEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.KameraPlakaSorgula] Socket Error: {sockEx}");
            }
            catch (System.TimeoutException timeEx)
            {
                MessageBox.Show($"Zaman aşımı: {timeEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.KameraPlakaSorgula] Timeout: {timeEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Sorgulama işlemi hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.KameraPlakaSorgula] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sorgulama hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.KameraPlakaSorgula] Exception: {ex}");
            }
        }

        private class CameraInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string IpAddress { get; set; }
            public int Port { get; set; }
            public string Username { get; set; }
            public string Password { get; set; }
        }

        #region Görünüm Kaydet/Sıfırla

        private static readonly string ViewSettingsFile = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AlphaPTS", "PlateListViewSettings.txt");

        private Dictionary<string, int> _defaultColumnWidths = new Dictionary<string, int>();

        private void SaveDefaultColumnWidths()
        {
            _defaultColumnWidths.Clear();
            foreach (ColumnHeader col in plateListView.Columns)
            {
                _defaultColumnWidths[col.Text] = col.Width;
            }
        }

        private void MnuGorunumKaydet_Click(object sender, EventArgs e)
        {
            try
            {
                // Ayarlar klasörünü oluştur
                var dir = System.IO.Path.GetDirectoryName(ViewSettingsFile);
                if (!System.IO.Directory.Exists(dir))
                    System.IO.Directory.CreateDirectory(dir);

                var lines = new System.Collections.Generic.List<string>();

                // Her sütunun genişliğini kaydet (0 = gizli)
                foreach (ColumnHeader col in plateListView.Columns)
                {
                    lines.Add($"{col.Text}|{col.Width}|{col.DisplayIndex}");
                }

                System.IO.File.WriteAllLines(ViewSettingsFile, lines, Encoding.UTF8);
                MessageBox.Show("Görünüm ayarları kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.IO.DirectoryNotFoundException dirEx)
            {
                MessageBox.Show($"Dizin bulunamadı: {dirEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuGorunumKaydet_Click] Dir Not Found: {dirEx}");
            }
            catch (System.IO.IOException ioEx)
            {
                MessageBox.Show($"Dosya yazma hatası: {ioEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuGorunumKaydet_Click] IO Error: {ioEx}");
            }
            catch (UnauthorizedAccessException accessEx)
            {
                MessageBox.Show($"Erişim reddedildi: {accessEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuGorunumKaydet_Click] Access Denied: {accessEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Görünüm kaydetme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuGorunumKaydet_Click] Exception: {ex}");
            }
        }

        private void MnuGorunumSifirla_Click(object sender, EventArgs e)
        {
            try
            {
                // Ayar dosyasını sil
                if (System.IO.File.Exists(ViewSettingsFile))
                    System.IO.File.Delete(ViewSettingsFile);

                // Varsayılan genişliklere dön
                ResetColumnWidths();

                LoadPlates();
                MessageBox.Show("Görünüm varsayılana sıfırlandı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.IO.IOException ioEx)
            {
                MessageBox.Show($"Dosya silme hatası: {ioEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuGorunumSifirla_Click] IO Error: {ioEx}");
            }
            catch (UnauthorizedAccessException accessEx)
            {
                MessageBox.Show($"Erişim reddedildi: {accessEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuGorunumSifirla_Click] Access Denied: {accessEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Görünüm sıfırlama hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuGorunumSifirla_Click] Exception: {ex}");
            }
        }

        private void LoadViewSettings()
        {
            try
            {
                if (!System.IO.File.Exists(ViewSettingsFile))
                    return;

                var lines = System.IO.File.ReadAllLines(ViewSettingsFile, Encoding.UTF8);

                foreach (var line in lines)
                {
                    var parts = line.Split('|');
                    if (parts.Length >= 2)
                    {
                        string colName = parts[0];
                        int width = int.Parse(parts[1]);

                        foreach (ColumnHeader col in plateListView.Columns)
                        {
                            if (col.Text == colName)
                            {
                                col.Width = width;
                                break;
                            }
                        }
                    }
                }
            }
            catch (System.IO.FileNotFoundException fileEx)
            {
                System.Diagnostics.Debug.WriteLine($"[LoadViewSettings] Settings file not found: {fileEx.Message}");
            }
            catch (System.IO.IOException ioEx)
            {
                System.Diagnostics.Debug.WriteLine($"[LoadViewSettings] IO Error: {ioEx.Message}");
            }
            catch (FormatException fmtEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.LoadViewSettings] Format Error: {fmtEx}");
            }
            catch (ArgumentException argEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.LoadViewSettings] Argument Error: {argEx}");
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.LoadViewSettings] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.LoadViewSettings] Unexpected Error: {ex}");
            }
        }

        private void ResetColumnWidths()
        {
            // Varsayılan sütun genişlikleri - tüm sütunları göster
            var defaults = new Dictionary<string, int>
            {
                {"Plaka", 100}, {"Adı", 120}, {"Soyadı", 120}, {"Gsm", 120},
                {"Marka", 100}, {"Model", 100}, {"Renk", 80}, {"Grup Adı", 100},
                {"Blok", 70}, {"Antipassback", 90}, {"Daire", 70}, {"Cinsiyet", 80},
                {"Bilgi", 150}, {"Kayıt Eden", 100}, {"Tarih Saat", 130}, {"Araç Durumu", 100}
            };

            foreach (ColumnHeader col in plateListView.Columns)
            {
                if (defaults.ContainsKey(col.Text))
                    col.Width = defaults[col.Text];
            }
        }

        private void MnuAlanlarDuzenle_Click(object sender, EventArgs e)
        {
            try
            {
                // Tüm sütun adlarını al
                var allColumns = new List<string>();
                foreach (ColumnHeader col in plateListView.Columns)
                {
                    allColumns.Add(col.Text);
                }

                // Şu an görünür olan sütunları al (width > 0)
                var visibleColumns = new List<string>();
                foreach (ColumnHeader col in plateListView.Columns)
                {
                    if (col.Width > 0)
                        visibleColumns.Add(col.Text);
                }

                // Dialog aç
                using (var dialog = new ColumnSelectorDialog(allColumns, visibleColumns))
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        // Seçilen sütunları uygula
                        ApplyColumnVisibility(dialog.SelectedColumns);

                        // Otomatik kaydet
                        SaveViewSettingsInternal();

                        MessageBox.Show("Alan seçimi uygulandı ve kaydedildi.", "Bilgi",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (ArgumentException argEx)
            {
                MessageBox.Show($"Geçersiz parametre: {argEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuAlanSec_Click] Argument Error: {argEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"Alan seçimi işlemi hatası: {opEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuAlanSec_Click] InvalidOp: {opEx}");
            }
            catch (System.IO.IOException ioEx)
            {
                MessageBox.Show($"Alan ayarları kaydetme hatası: {ioEx.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuAlanSec_Click] IO Error: {ioEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Alan düzenleme hatası: {ex.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.MnuAlanSec_Click] Exception: {ex}");
            }
        }

        private void ApplyColumnVisibility(List<string> visibleColumns)
        {
            // Varsayılan genişlikler
            var defaults = new Dictionary<string, int>
            {
                {"Plaka", 100}, {"Adı", 120}, {"Soyadı", 120}, {"Gsm", 120},
                {"Marka", 100}, {"Model", 100}, {"Renk", 80}, {"Grup Adı", 100},
                {"Blok", 70}, {"Antipassback", 90}, {"Daire", 70}, {"Cinsiyet", 80},
                {"Bilgi", 150}, {"Kayıt Eden", 100}, {"Tarih Saat", 130}, {"Araç Durumu", 100}
            };

            foreach (ColumnHeader col in plateListView.Columns)
            {
                if (visibleColumns.Contains(col.Text))
                {
                    // Görünür yap - varsayılan genişlik veya mevcut genişlik
                    if (col.Width == 0)
                    {
                        col.Width = defaults.ContainsKey(col.Text) ? defaults[col.Text] : 100;
                    }
                }
                else
                {
                    // Gizle
                    col.Width = 0;
                }
            }
        }

        private void SaveViewSettingsInternal()
        {
            try
            {
                var dir = System.IO.Path.GetDirectoryName(ViewSettingsFile);
                if (!System.IO.Directory.Exists(dir))
                    System.IO.Directory.CreateDirectory(dir);

                var lines = new List<string>();
                foreach (ColumnHeader col in plateListView.Columns)
                {
                    lines.Add($"{col.Text}|{col.Width}|{col.DisplayIndex}");
                }

                System.IO.File.WriteAllLines(ViewSettingsFile, lines, Encoding.UTF8);
            }
            catch (System.IO.DirectoryNotFoundException dirEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.SaveViewSettingsInternal] Directory not found: {dirEx}");
            }
            catch (System.IO.IOException ioEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.SaveViewSettingsInternal] IO Error: {ioEx}");
            }
            catch (UnauthorizedAccessException accessEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.SaveViewSettingsInternal] Access denied: {accessEx}");
            }
            catch (ArgumentException argEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.SaveViewSettingsInternal] Argument Error: {argEx}");
            }
            catch (InvalidOperationException opEx)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.SaveViewSettingsInternal] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlateManagementForm.SaveViewSettingsInternal] Unexpected Error: {ex}");
            }
        }

        /// <summary>
        /// Plakayı önceden doldur ve form'u yeni kayıt moduna al
        /// </summary>
        public void SetPlateNumber(string plateNumber)
        {
            if (string.IsNullOrWhiteSpace(plateNumber))
                return;

            // Önce formun yeni kayıt moduna geçmesini sağla
            plateListView.SelectedItems.Clear(); // Önce seçimi kaldır
            ClearFormFieldsOnly();
            SetFormMode(FormMode.NewRecord); // Yeni Kayıt moduna geç

            // Sonra plakayı doldur
            // Clean plate - remove emojis and special characters
            string cleanPlateNumber = System.Text.RegularExpressions.Regex.Replace(plateNumber.ToUpper(), @"[^A-Z0-9\-]", "");
            txtPlateNumber.Text = cleanPlateNumber;
            txtPlateNumber.Focus();
        }

        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private static void SetCueBanner(TextBox textBox, string text)
        {
            if (textBox == null)
                return;

            if (!textBox.IsHandleCreated)
                return;

            SendMessage(textBox.Handle, EM_SETCUEBANNER, (IntPtr)1, text ?? string.Empty);
        }

        private void RestoreComboItems(ComboBox comboBox, List<ComboBoxItem> source)
        {
            if (comboBox == null || source == null)
                return;

            if (_suppressComboFilter)
                return;

            string currentText = comboBox.Text;
            int selectionStart = comboBox.SelectionStart;

            _suppressComboFilter = true;
            comboBox.BeginUpdate();
            try
            {
                comboBox.Items.Clear();
                for (int i = 0; i < source.Count; i++)
                    comboBox.Items.Add(source[i]);

                comboBox.Text = currentText;
                if (selectionStart >= 0 && selectionStart <= comboBox.Text.Length)
                    comboBox.SelectionStart = selectionStart;
            }
            finally
            {
                comboBox.EndUpdate();
                _suppressComboFilter = false;
            }
        }

        private void FilterComboItems(ComboBox comboBox, List<ComboBoxItem> source)
        {
            if (comboBox == null || source == null)
                return;

            if (_suppressComboFilter)
                return;

            string typed = comboBox.Text ?? string.Empty;
            int selectionStart = comboBox.SelectionStart;

            _suppressComboFilter = true;
            comboBox.BeginUpdate();
            try
            {
                comboBox.Items.Clear();

                for (int i = 0; i < source.Count; i++)
                {
                    var item = source[i];
                    var name = item?.Name ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(typed) ||
                        name.IndexOf(typed, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        comboBox.Items.Add(item);
                    }
                }

                if (!comboBox.DroppedDown)
                    comboBox.DroppedDown = true;

                comboBox.Text = typed;
                if (selectionStart >= 0 && selectionStart <= comboBox.Text.Length)
                    comboBox.SelectionStart = selectionStart;
                comboBox.SelectionLength = 0;
            }
            finally
            {
                comboBox.EndUpdate();
                _suppressComboFilter = false;
            }
        }

        private int? ResolveBlockIdFromCombo(ComboBox comboBox)
        {
            if (comboBox == null)
                return null;

            if (comboBox.SelectedItem is ComboBoxItem selectedItem && selectedItem.Id > 0)
                return selectedItem.Id;

            string typed = (comboBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(typed))
                return null;

            return GetOrCreateBlockId(typed);
        }

        private int ResolveTransitionGroupIdFromCombo(ComboBox comboBox)
        {
            if (comboBox == null)
                return 0;

            if (comboBox.SelectedItem is ComboBoxItem selectedItem && selectedItem.Id > 0)
                return selectedItem.Id;

            string typed = (comboBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(typed))
                return 0;

            return GetOrCreateTransitionGroupId(typed);
        }

        private int? GetOrCreateBlockId(string blockName)
        {
            using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
            {
                conn.Open();

                // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri)
                using (var lookup = new System.Data.SqlClient.SqlCommand(
                    "SELECT TOP 1 ID FROM TabloBloklar WHERE Aktif = 1 AND BlokAdi = @name ORDER BY ID", conn))
                {
                    lookup.Parameters.AddWithValue("@name", blockName);
                    var existing = lookup.ExecuteScalar();
                    if (existing != null && existing != DBNull.Value)
                        return Convert.ToInt32(existing);
                }

                using (var insert = new System.Data.SqlClient.SqlCommand(@"
                    INSERT INTO Blocks (BlockName, Description, IsActive, CreatedDate, UpdatedDate)
                    VALUES (@name, NULL, 1, GETDATE(), GETDATE());
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                {
                    insert.Parameters.AddWithValue("@name", blockName);
                    return (int)insert.ExecuteScalar();
                }
            }
        }

        private int GetOrCreateTransitionGroupId(string groupName)
        {
            using (var conn = new System.Data.SqlClient.SqlConnection(_connectionString))
            {
                conn.Open();

                // ✅ DÜZELTME: TabloGecisGruplari (Turkish) - gerçek column adları
                using (var lookup = new System.Data.SqlClient.SqlCommand(
                    "SELECT TOP 1 ID FROM TabloGecisGruplari WHERE Aktif = 1 AND Adi = @name ORDER BY ID", conn))
                {
                    lookup.Parameters.AddWithValue("@name", groupName);
                    var existing = lookup.ExecuteScalar();
                    if (existing != null && existing != DBNull.Value)
                        return Convert.ToInt32(existing);
                }

                using (var insert = new System.Data.SqlClient.SqlCommand(@"
                    INSERT INTO TabloGecisGruplari (Adi, MaksimumAracSayisi, PaylasimliGrupID, KapasiteyeDahil, Aktif, OlusturmaTarihi, GuncellemeTarihi)
                    VALUES (@name, 0, 0, 0, 1, GETDATE(), GETDATE());
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", conn))
                {
                    insert.Parameters.AddWithValue("@name", groupName);
                    return (int)insert.ExecuteScalar();
                }
            }
        }

        private void ApplySearch()
        {
            string aramaMetni = txtAramaFiltri.Text.ToLower().Trim();

            if (string.IsNullOrEmpty(aramaMetni))
            {
                // Tüm plakaları göster
                RefreshListView(_allPlates);
                return;
            }

            // Arama yap
            var filtrelenmisPlatalar = _allPlates.Where(p =>
                (p.PlateNumber?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.OwnerName?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.OwnerResidentName?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.OwnerPhone?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.VehicleBrand?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.VehicleModel?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.VehicleColor?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.Notes?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.ApartmentNumber?.ToLower().Contains(aramaMetni) ?? false) ||
                (p.Gender?.ToLower().Contains(aramaMetni) ?? false)
            ).ToList();

            RefreshListView(filtrelenmisPlatalar);
        }

        #endregion
    }
}
