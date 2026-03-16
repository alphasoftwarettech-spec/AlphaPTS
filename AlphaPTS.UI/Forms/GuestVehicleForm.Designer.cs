using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    partial class GuestVehicleForm
    {
        private System.ComponentModel.IContainer components = null;

        private Label lblPlaka, lblModel, lblAdi, lblRenk, lblSoyadi, lblNot, lblTcNo, lblMarka;
        private TextBox txtPlaka, txtModel, txtAdi, txtRenk, txtSoyadi, txtNot, txtTcNo, txtMarka;
        private Button btnGenelTemizle;

        private Label lblMisafirAdi, lblMisafirSoyadi, lblBlok, lblDaire;
        private TextBox txtMisafirAdi, txtMisafirSoyadi, txtBlok, txtDaire;
        private Button btnMisafirTemizle, btnAbonelerdenSec;

        private Label lblKapiAc, lblKapiYetkisi, lblGecisTipi, lblZiyaretSuresi;
        private CheckBox chkKapiAc;
        private CheckedListBox clbKapiYetkisi;
        private ComboBox cmbGecisTipi, cmbSureBirimi;
        private NumericUpDown nudZiyaretSuresi;
        private CheckBox chkCikmakIstedigindeDurdur, chkMisafirlikIptal, chkZiyaretSuresiAstigindaCikisIzinVerme;
        private Button btnSonKaydiGetir, btnKaydet;
        private DataGridView dgvMisafirKayitlari;
        private Panel rightPanel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();

            // Form
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1450, 750);
            this.Text = "Misafir Araç Kayıt Formu";
            this.Name = "GuestVehicleForm";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Load += GuestVehicleForm_Load;

            // RIGHT PANEL - Sabit genişlikte sağda
            rightPanel = new Panel
            {
                Width = 550,
                Dock = DockStyle.Right,
                BackColor = System.Drawing.SystemColors.Control,
                Padding = new Padding(5)
            };

            // Sağ panel SearchPanel
            var rightSearchPanel = new Panel
            {
                Height = 55,
                Dock = DockStyle.Top,
                Padding = new Padding(5),
                BackColor = System.Drawing.SystemColors.Control
            };

            var lblAraRight = new Label 
            { 
                Text = "Tüm Alanlarda Ara", 
                Location = new System.Drawing.Point(5, 5), 
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold)
            };

            var txtAraRight = new TextBox 
            { 
                Location = new System.Drawing.Point(5, 26), 
                Width = 450, 
                Height = 24,
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                Tag = "SearchBox"
            };

            var btnAraRight = new Button 
            { 
                Text = "Ara", 
                Location = new System.Drawing.Point(465, 26), 
                Width = 70, 
                Height = 24,
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold)
            };

            rightSearchPanel.Controls.AddRange(new Control[] { lblAraRight, txtAraRight, btnAraRight });

            dgvMisafirKayitlari = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = System.Drawing.Color.White,
                RowHeadersVisible = false
            };

            dgvMisafirKayitlari.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = System.Drawing.Color.Gainsboro,
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft
            };

            dgvMisafirKayitlari.DefaultCellStyle = new DataGridViewCellStyle
            {
                Font = new System.Drawing.Font("Segoe UI", 10),
                Alignment = DataGridViewContentAlignment.MiddleLeft
            };

            dgvMisafirKayitlari.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "Plaka", Width = 90, Name = "Plaka" },
                new DataGridViewTextBoxColumn { HeaderText = "Misafir Adı", Width = 100, Name = "MisafirAdi" },
                new DataGridViewTextBoxColumn { HeaderText = "Blok", Width = 50, Name = "Blok" },
                new DataGridViewTextBoxColumn { HeaderText = "Daire", Width = 50, Name = "Daire" },
                new DataGridViewTextBoxColumn { HeaderText = "Giriş Zamanı", Width = 110, Name = "GirisSaati" },
                new DataGridViewTextBoxColumn { HeaderText = "Durum", Width = 70, Name = "Durum", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill }
            );

            rightPanel.Controls.Add(dgvMisafirKayitlari);
            rightPanel.Controls.Add(rightSearchPanel);

            // LEFT PANEL - Kalan alan
            var leftPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10),
                BackColor = System.Drawing.SystemColors.Control
            };

            // Araç Bilgileri GroupBox
            var grpAracBilgileri = new GroupBox
            {
                Text = "Misafir Araç Kayıt Bilgileri",
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                Width = 860,
                Height = 230,
                Margin = new Padding(0, 0, 0, 10),
                Location = new System.Drawing.Point(10, 10)
            };

            lblPlaka = new Label { Text = "Plaka :", Location = new System.Drawing.Point(15, 30), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtPlaka = new TextBox { Location = new System.Drawing.Point(100, 30), Width = 220, Height = 28, CharacterCasing = CharacterCasing.Upper, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblModel = new Label { Text = "Model :", Location = new System.Drawing.Point(450, 30), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtModel = new TextBox { Location = new System.Drawing.Point(530, 30), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblAdi = new Label { Text = "Adı :", Location = new System.Drawing.Point(15, 65), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtAdi = new TextBox { Location = new System.Drawing.Point(100, 65), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblRenk = new Label { Text = "Renk :", Location = new System.Drawing.Point(450, 65), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtRenk = new TextBox { Location = new System.Drawing.Point(530, 65), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblSoyadi = new Label { Text = "Soyadı :", Location = new System.Drawing.Point(15, 100), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtSoyadi = new TextBox { Location = new System.Drawing.Point(100, 100), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblMarka = new Label { Text = "Marka :", Location = new System.Drawing.Point(450, 100), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtMarka = new TextBox { Location = new System.Drawing.Point(530, 100), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblTcNo = new Label { Text = "TC No :", Location = new System.Drawing.Point(15, 135), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtTcNo = new TextBox { Location = new System.Drawing.Point(100, 135), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblNot = new Label { Text = "Not :", Location = new System.Drawing.Point(450, 135), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtNot = new TextBox 
            { 
                Location = new System.Drawing.Point(530, 135), 
                Width = 220, 
                Height = 70, 
                Multiline = true, 
                ScrollBars = ScrollBars.Vertical,
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold)
            };

            btnGenelTemizle = new Button 
            { 
                Text = "Genel Bilgileri Temizle", 
                Location = new System.Drawing.Point(270, 195), 
                Width = 200, 
                Height = 28,
                ForeColor = System.Drawing.Color.OrangeRed,
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                BackColor = System.Drawing.SystemColors.Control
            };
            btnGenelTemizle.Click += BtnGenelTemizle_Click;

            grpAracBilgileri.Controls.AddRange(new Control[] 
            { 
                lblPlaka, txtPlaka, lblModel, txtModel,
                lblAdi, txtAdi, lblRenk, txtRenk,
                lblSoyadi, txtSoyadi, lblMarka, txtMarka,
                lblTcNo, txtTcNo, lblNot, txtNot,
                btnGenelTemizle
            });
            leftPanel.Controls.Add(grpAracBilgileri);

            // Misafir Bilgileri GroupBox
            var grpMisafirBilgileri = new GroupBox
            {
                Text = "Misafir Gelinen Kişi Bilgileri",
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                Width = 860,
                Height = 140,
                Margin = new Padding(0, 0, 0, 10),
                Location = new System.Drawing.Point(10, 250)
            };

            lblMisafirAdi = new Label { Text = "Adı :", Location = new System.Drawing.Point(15, 30), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtMisafirAdi = new TextBox { Location = new System.Drawing.Point(100, 30), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblBlok = new Label { Text = "Blok :", Location = new System.Drawing.Point(450, 30), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtBlok = new TextBox { Location = new System.Drawing.Point(530, 30), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblMisafirSoyadi = new Label { Text = "Soyadı :", Location = new System.Drawing.Point(15, 65), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtMisafirSoyadi = new TextBox { Location = new System.Drawing.Point(100, 65), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblDaire = new Label { Text = "Daire :", Location = new System.Drawing.Point(450, 65), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            txtDaire = new TextBox { Location = new System.Drawing.Point(530, 65), Width = 220, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            btnMisafirTemizle = new Button 
            { 
                Text = "Temizle", 
                Location = new System.Drawing.Point(15, 100), 
                Width = 200, 
                Height = 28,
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                BackColor = System.Drawing.SystemColors.Control
            };
            btnMisafirTemizle.Click += BtnMisafirTemizle_Click;

            btnAbonelerdenSec = new Button 
            { 
                Text = "Abonelerden Seç", 
                Location = new System.Drawing.Point(430, 100), 
                Width = 200, 
                Height = 28,
                ForeColor = System.Drawing.Color.Blue,
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                BackColor = System.Drawing.SystemColors.Control
            };
            btnAbonelerdenSec.Click += BtnAbonelerdenSec_Click;

            grpMisafirBilgileri.Controls.AddRange(new Control[] 
            { 
                lblMisafirAdi, txtMisafirAdi, lblBlok, txtBlok,
                lblMisafirSoyadi, txtMisafirSoyadi, lblDaire, txtDaire,
                btnMisafirTemizle, btnAbonelerdenSec
            });
            leftPanel.Controls.Add(grpMisafirBilgileri);

            // Geçiş Kontrolleri
            var ctrlPanel = new Panel { Width = 860, Height = 240, Location = new System.Drawing.Point(10, 400), BackColor = System.Drawing.SystemColors.Control };

            lblKapiAc = new Label { Text = "Kapı Aç :", Location = new System.Drawing.Point(15, 10), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            chkKapiAc = new CheckBox { Text = "Aktif", Location = new System.Drawing.Point(100, 10), Checked = true, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblKapiYetkisi = new Label { Text = "Kapı Yetkisi :", Location = new System.Drawing.Point(15, 40), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            clbKapiYetkisi = new CheckedListBox 
            { 
                Location = new System.Drawing.Point(120, 40), 
                Width = 300, 
                Height = 70, 
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                CheckOnClick = true
            };
            clbKapiYetkisi.ItemCheck += ClbKapiYetkisi_ItemCheck;

            lblGecisTipi = new Label { Text = "Geçiş Tipi :", Location = new System.Drawing.Point(450, 40), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            cmbGecisTipi = new ComboBox { Location = new System.Drawing.Point(550, 40), DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            lblZiyaretSuresi = new Label { Text = "Ziyaret Süresi :", Location = new System.Drawing.Point(450, 75), Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), AutoSize = true };
            nudZiyaretSuresi = new NumericUpDown { Location = new System.Drawing.Point(560, 75), Value = 1, Minimum = 1, Maximum = 999, Width = 40, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };
            cmbSureBirimi = new ComboBox { Location = new System.Drawing.Point(605, 75), DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Height = 28, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            chkCikmakIstedigindeDurdur = new CheckBox { Text = "Çıkmak İstediğinde Durdur", Location = new System.Drawing.Point(15, 120), AutoSize = true, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };
            chkMisafirlikIptal = new CheckBox { Text = "Misafirlik İptal", Location = new System.Drawing.Point(15, 145), AutoSize = true, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };
            chkZiyaretSuresiAstigindaCikisIzinVerme = new CheckBox { Text = "Ziyaret Süresini Aştıysa Çıkışına İzin Verme", Location = new System.Drawing.Point(250, 145), AutoSize = true, Checked = true, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold) };

            btnSonKaydiGetir = new Button { Text = "Son Yapılan Kaydı Getir", Location = new System.Drawing.Point(15, 185), Width = 200, Height = 35, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), BackColor = System.Drawing.SystemColors.Control };
            btnSonKaydiGetir.Click += BtnSonKaydiGetir_Click;

            btnKaydet = new Button { Text = "Kayıt İşlemini Tamamla", Location = new System.Drawing.Point(430, 185), Width = 220, Height = 35, ForeColor = System.Drawing.Color.Green, Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold), BackColor = System.Drawing.SystemColors.Control };
            btnKaydet.Click += BtnKaydet_Click;

            ctrlPanel.Controls.AddRange(new Control[] 
            { 
                lblKapiAc, chkKapiAc,
                lblKapiYetkisi, clbKapiYetkisi,
                lblGecisTipi, cmbGecisTipi,
                lblZiyaretSuresi, nudZiyaretSuresi, cmbSureBirimi,
                chkCikmakIstedigindeDurdur, chkMisafirlikIptal, chkZiyaretSuresiAstigindaCikisIzinVerme,
                btnSonKaydiGetir, btnKaydet
            });
            leftPanel.Controls.Add(ctrlPanel);

            // Form'a ekle - önce sağ panel, sonra sol panel (Dock sırası önemli)
            this.Controls.Add(leftPanel);
            this.Controls.Add(rightPanel);
        }
    }
}
