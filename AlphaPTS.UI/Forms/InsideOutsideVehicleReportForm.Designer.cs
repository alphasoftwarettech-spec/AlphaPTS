using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    partial class InsideOutsideVehicleReportForm
    {
        private System.ComponentModel.IContainer components = null;
        private Panel headerPanel;
        private Panel leftCheckboxPanel;
        private Panel middleButtonPanel;
        private Panel rightStatusPanel;
        private FlowLayoutPanel gridSearchPanel;

        private CheckBox chkInsideSubscribers;
        private CheckBox chkOutsideSubscribers;
        private CheckBox chkInactiveSubscribers;
        private CheckBox chkInsideUnknown;

        private Label lblGunSayisi;
        private NumericUpDown nudGunSayisi;
        private Label lblKayitSayisi;
        private CheckBox chkResimliRapor;
        private CheckBox chkFilterleriTemizle;

        private Button btnRaporla;
        private Button btnDisariAktar;
        private Button btnYazdir;


        private TextBox txtGridAra;
        private Button btnGridAra;

        private SplitContainer splitContainer;
        private DataGridView dgvReport;
        private Panel imagePanel;
        private AlphaPTS.UI.Controls.CoverPictureBox picVehicle;
        private Panel leftPanelContainer;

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

            // Main Panels
            this.headerPanel = new Panel();
            this.leftCheckboxPanel = new Panel();
            this.middleButtonPanel = new Panel();
            this.rightStatusPanel = new Panel();
            this.gridSearchPanel = new FlowLayoutPanel();

            // Checkboxes
            this.chkInsideSubscribers = new CheckBox();
            this.chkOutsideSubscribers = new CheckBox();
            this.chkInactiveSubscribers = new CheckBox();
            this.chkInsideUnknown = new CheckBox();

            // Labels & Controls
            this.lblGunSayisi = new Label();
            this.nudGunSayisi = new NumericUpDown();
            this.lblKayitSayisi = new Label();
            this.chkResimliRapor = new CheckBox();
            this.chkFilterleriTemizle = new CheckBox();

            // Buttons
            this.btnRaporla = new Button();
            this.btnDisariAktar = new Button();
            this.btnYazdir = new Button();

            // Grid Search
            this.txtGridAra = new TextBox();
            this.btnGridAra = new Button();

            // Container
            this.splitContainer = new SplitContainer();
            this.dgvReport = new DataGridView();
            this.imagePanel = new Panel();
            this.picVehicle = new AlphaPTS.UI.Controls.CoverPictureBox();
            this.leftPanelContainer = new Panel();

            this.SuspendLayout();

            // ========== HEADER PANEL ==========
            this.headerPanel.Dock = DockStyle.Top;
            this.headerPanel.Height = 195;
            this.headerPanel.BackColor = System.Drawing.Color.White;
            this.headerPanel.Padding = new Padding(8);

            // ========== LEFT CHECKBOX PANEL ==========
            this.leftCheckboxPanel.Location = new System.Drawing.Point(8, 15);
            this.leftCheckboxPanel.Size = new System.Drawing.Size(450, 115);
            this.leftCheckboxPanel.BackColor = System.Drawing.Color.White;
            this.headerPanel.Controls.Add(this.leftCheckboxPanel);

            // chkInsideSubscribers
            this.chkInsideSubscribers.AutoSize = true;
            this.chkInsideSubscribers.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.chkInsideSubscribers.Text = "İçerdeki Abone Araçlar";
            this.chkInsideSubscribers.Location = new System.Drawing.Point(0, 0);
            this.chkInsideSubscribers.Size = new System.Drawing.Size(200, 24);
            this.chkInsideSubscribers.CheckedChanged += this.ChkFilter_CheckedChanged;
            this.leftCheckboxPanel.Controls.Add(this.chkInsideSubscribers);

            // chkOutsideSubscribers
            this.chkOutsideSubscribers.AutoSize = true;
            this.chkOutsideSubscribers.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.chkOutsideSubscribers.Text = "Dışardaki Abone Araçlar";
            this.chkOutsideSubscribers.Location = new System.Drawing.Point(0, 28);
            this.chkOutsideSubscribers.Size = new System.Drawing.Size(210, 24);
            this.chkOutsideSubscribers.CheckedChanged += this.ChkFilter_CheckedChanged;
            this.leftCheckboxPanel.Controls.Add(this.chkOutsideSubscribers);

            // chkInactiveSubscribers
            this.chkInactiveSubscribers.AutoSize = true;
            this.chkInactiveSubscribers.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.chkInactiveSubscribers.Text = "Hareketsiz Abone Araçlar";
            this.chkInactiveSubscribers.Location = new System.Drawing.Point(0, 56);
            this.chkInactiveSubscribers.Size = new System.Drawing.Size(210, 24);
            this.chkInactiveSubscribers.CheckedChanged += this.ChkFilter_CheckedChanged;
            this.leftCheckboxPanel.Controls.Add(this.chkInactiveSubscribers);

            // chkInsideUnknown
            this.chkInsideUnknown.AutoSize = true;
            this.chkInsideUnknown.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.chkInsideUnknown.Text = "İçerdeki Tanımsız Araçlar";
            this.chkInsideUnknown.Location = new System.Drawing.Point(0, 84);
            this.chkInsideUnknown.Size = new System.Drawing.Size(220, 24);
            this.chkInsideUnknown.CheckedChanged += this.ChkInsideUnknown_CheckedChanged;
            this.leftCheckboxPanel.Controls.Add(this.chkInsideUnknown);

            // lblGunSayisi - Sağ panele taşındı, her zaman görünür
            this.lblGunSayisi.AutoSize = true;
            this.lblGunSayisi.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblGunSayisi.Text = "Gün Sayısı:";
            this.lblGunSayisi.Location = new System.Drawing.Point(0, 88);
            this.lblGunSayisi.Size = new System.Drawing.Size(100, 23);
            this.lblGunSayisi.Visible = true;
            this.rightStatusPanel.Controls.Add(this.lblGunSayisi);

            // nudGunSayisi - Sağ panele taşındı, her zaman görünür
            this.nudGunSayisi.Minimum = 1;
            this.nudGunSayisi.Maximum = 365;
            this.nudGunSayisi.Value = 7;
            this.nudGunSayisi.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.nudGunSayisi.Location = new System.Drawing.Point(105, 84);
            this.nudGunSayisi.Size = new System.Drawing.Size(80, 28);
            this.nudGunSayisi.Enabled = true;
            this.nudGunSayisi.Visible = true;
            this.rightStatusPanel.Controls.Add(this.nudGunSayisi);

            // ========== MIDDLE BUTTON PANEL ==========
            this.middleButtonPanel.Location = new System.Drawing.Point(466, 37);
            this.middleButtonPanel.Size = new System.Drawing.Size(400, 60);
            this.middleButtonPanel.BackColor = System.Drawing.Color.White;
            this.headerPanel.Controls.Add(this.middleButtonPanel);

            // btnRaporla
            this.btnRaporla.Text = "Raporla";
            this.btnRaporla.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnRaporla.FlatStyle = FlatStyle.Flat;
            this.btnRaporla.Location = new System.Drawing.Point(0, 0);
            this.btnRaporla.Size = new System.Drawing.Size(120, 50);
            this.btnRaporla.Click += this.BtnRaporla_Click;
            this.middleButtonPanel.Controls.Add(this.btnRaporla);

            // btnDisariAktar
            this.btnDisariAktar.Text = "Dışa Aktar";
            this.btnDisariAktar.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnDisariAktar.FlatStyle = FlatStyle.Flat;
            this.btnDisariAktar.Location = new System.Drawing.Point(130, 0);
            this.btnDisariAktar.Size = new System.Drawing.Size(120, 50);
            this.btnDisariAktar.Click += this.BtnDisariAktar_Click;
            this.middleButtonPanel.Controls.Add(this.btnDisariAktar);

            // btnYazdir
            this.btnYazdir.Text = "Yazdır";
            this.btnYazdir.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnYazdir.FlatStyle = FlatStyle.Flat;
            this.btnYazdir.Location = new System.Drawing.Point(260, 0);
            this.btnYazdir.Size = new System.Drawing.Size(120, 50);
            this.btnYazdir.Click += this.BtnYazdir_Click;
            this.middleButtonPanel.Controls.Add(this.btnYazdir);

            // ========== RIGHT STATUS PANEL ==========
            this.rightStatusPanel.Location = new System.Drawing.Point(880, 15);
            this.rightStatusPanel.Size = new System.Drawing.Size(500, 115);
            this.rightStatusPanel.BackColor = System.Drawing.Color.White;
            this.headerPanel.Controls.Add(this.rightStatusPanel);

            // lblKayitSayisi
            this.lblKayitSayisi.AutoSize = true;
            this.lblKayitSayisi.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblKayitSayisi.ForeColor = System.Drawing.Color.MidnightBlue;
            this.lblKayitSayisi.Text = "Kayıt Sayısı : 0";
            this.lblKayitSayisi.Location = new System.Drawing.Point(0, 0);
            this.lblKayitSayisi.Size = new System.Drawing.Size(150, 20);
            this.rightStatusPanel.Controls.Add(this.lblKayitSayisi);

            // chkFilterleriTemizle
            this.chkFilterleriTemizle.AutoSize = true;
            this.chkFilterleriTemizle.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.chkFilterleriTemizle.Text = "Filtreleri Temizle";
            this.chkFilterleriTemizle.Location = new System.Drawing.Point(0, 28);
            this.chkFilterleriTemizle.Size = new System.Drawing.Size(180, 24);
            this.chkFilterleriTemizle.CheckedChanged += this.ChkFilterleriTemizle_CheckedChanged;
            this.rightStatusPanel.Controls.Add(this.chkFilterleriTemizle);

            // chkResimliRapor
            this.chkResimliRapor.AutoSize = true;
            this.chkResimliRapor.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.chkResimliRapor.Text = "Raporu Resimli Oluştur";
            this.chkResimliRapor.Location = new System.Drawing.Point(0, 56);
            this.chkResimliRapor.Size = new System.Drawing.Size(210, 24);
            this.rightStatusPanel.Controls.Add(this.chkResimliRapor);

            // ========== GRID SEARCH PANEL (Header içinde alt kısımda) ==========
            this.gridSearchPanel.FlowDirection = FlowDirection.LeftToRight;
            this.gridSearchPanel.AutoSize = false;
            this.gridSearchPanel.WrapContents = false;
            this.gridSearchPanel.Padding = new Padding(0);
            this.gridSearchPanel.Margin = new Padding(0);
            this.gridSearchPanel.Location = new System.Drawing.Point(8, 150);
            this.gridSearchPanel.Size = new System.Drawing.Size(750, 55);
            this.gridSearchPanel.Controls.Add(this.txtGridAra);
            this.gridSearchPanel.Controls.Add(this.btnGridAra);
            this.headerPanel.Controls.Add(this.gridSearchPanel);

            // txtGridAra
            this.txtGridAra.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtGridAra.Width = 400;
            this.txtGridAra.Margin = new Padding(0, 6, 8, 0);
            this.txtGridAra.KeyDown += this.TxtGridAra_KeyDown;

            // btnGridAra
            this.btnGridAra.Text = "Ara";
            this.btnGridAra.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.btnGridAra.FlatStyle = FlatStyle.Flat;
            this.btnGridAra.Margin = new Padding(8, 3, 0, 0);
            this.btnGridAra.Size = new System.Drawing.Size(70, 30);
            this.btnGridAra.Click += this.BtnGridAra_Click;

            // ========== GRID & IMAGE ==========
            this.leftPanelContainer.Dock = DockStyle.Fill;
            this.leftPanelContainer.BackColor = System.Drawing.Color.White;

            // dgvReport
            this.dgvReport.Dock = DockStyle.Fill;
            this.dgvReport.AutoGenerateColumns = false;
            this.dgvReport.AllowUserToAddRows = false;
            this.dgvReport.AllowUserToDeleteRows = false;
            this.dgvReport.ReadOnly = true;
            this.dgvReport.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            this.dgvReport.MultiSelect = false;
            this.dgvReport.BackgroundColor = System.Drawing.Color.White;
            this.dgvReport.BorderStyle = BorderStyle.FixedSingle;
            this.dgvReport.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvReport.ColumnHeadersVisible = true;
            this.dgvReport.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvReport.RowHeadersVisible = false;
            this.dgvReport.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = System.Drawing.Color.Gainsboro,
                Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold)
            };
            this.dgvReport.DefaultCellStyle = new DataGridViewCellStyle
            {
                Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold)
            };
            this.dgvReport.CellClick += this.DgvReport_CellClick;

            // Sağ tık menüsü
            var contextMenu = new ContextMenuStrip();
            contextMenu.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);

            var mnuGorunumuKaydet = new ToolStripMenuItem("💾 Görünümü Kaydet");
            mnuGorunumuKaydet.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            mnuGorunumuKaydet.Click += MnuGorunumuKaydet_Click;
            contextMenu.Items.Add(mnuGorunumuKaydet);

            var mnuGorunumuSifirla = new ToolStripMenuItem("🔄 Görünümü Sıfırla");
            mnuGorunumuSifirla.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            mnuGorunumuSifirla.Click += MnuGorunumuSifirla_Click;
            contextMenu.Items.Add(mnuGorunumuSifirla);

            contextMenu.Items.Add(new ToolStripSeparator());

            var mnuSecilenKaydiSil = new ToolStripMenuItem("🗑️ Seçilen Kaydı Sil");
            mnuSecilenKaydiSil.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            mnuSecilenKaydiSil.Click += MnuSecilenKaydiSil_Click;
            contextMenu.Items.Add(mnuSecilenKaydiSil);

            var mnuTumAraclariSil = new ToolStripMenuItem("⚠️ İçerdeki Tüm Araçları Sil");
            mnuTumAraclariSil.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            mnuTumAraclariSil.Click += MnuTumAraclariSil_Click;
            contextMenu.Items.Add(mnuTumAraclariSil);

            this.dgvReport.ContextMenuStrip = contextMenu;

            this.dgvReport.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "Plaka", DataPropertyName = "PlateNumber", MinimumWidth = 80, FillWeight = 70, Name = "PlateNumberColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Adı", DataPropertyName = "OwnerName", MinimumWidth = 90, FillWeight = 90, Name = "OwnerNameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Soyadı", DataPropertyName = "OwnerSurname", MinimumWidth = 90, FillWeight = 90, Name = "OwnerSurnameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "GSM", DataPropertyName = "OwnerPhone", MinimumWidth = 100, FillWeight = 100, Name = "OwnerPhoneColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Marka", DataPropertyName = "VehicleBrand", MinimumWidth = 90, FillWeight = 90, Name = "VehicleBrandColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Model", DataPropertyName = "VehicleModel", MinimumWidth = 90, FillWeight = 90, Name = "VehicleModelColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Renk", DataPropertyName = "VehicleColor", MinimumWidth = 80, FillWeight = 80, Name = "VehicleColorColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Grup Adı", DataPropertyName = "GroupName", MinimumWidth = 90, FillWeight = 90, Name = "GroupNameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Blok", DataPropertyName = "BlockName", MinimumWidth = 70, FillWeight = 70, Name = "BlockNameColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Daire", DataPropertyName = "ApartmentNumber", MinimumWidth = 70, FillWeight = 70, Name = "ApartmentNumberColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Cinsiyet", DataPropertyName = "Gender", MinimumWidth = 70, FillWeight = 70, Name = "GenderColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Bilgi", DataPropertyName = "Info", MinimumWidth = 120, FillWeight = 120, Name = "InfoColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Kayıt Eden", DataPropertyName = "CreatedBy", MinimumWidth = 90, FillWeight = 90, Name = "CreatedByColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Son Geçiş Tarihi", DataPropertyName = "LastEventTimeText", MinimumWidth = 130, FillWeight = 120, Name = "LastEventTimeColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "Araç Durumu", DataPropertyName = "VehicleStatus", MinimumWidth = 90, FillWeight = 90, Name = "VehicleStatusColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "VehicleImagePath", DataPropertyName = "VehicleImagePath", Visible = false, Name = "VehicleImagePathColumn" },
                new DataGridViewTextBoxColumn { HeaderText = "PlateImagePath", DataPropertyName = "PlateImagePath", Visible = false, Name = "PlateImagePathColumn" }
            );

            // imagePanel
            this.imagePanel.Dock = DockStyle.Fill;
            this.imagePanel.Padding = new Padding(10);
            this.imagePanel.BackColor = System.Drawing.Color.White;
            this.imagePanel.Controls.Add(this.picVehicle);

            // picVehicle - Zoom ile fit-to-panel
            this.picVehicle.Dock = DockStyle.Fill;
            this.picVehicle.BackColor = System.Drawing.Color.WhiteSmoke;
            this.picVehicle.BorderStyle = BorderStyle.FixedSingle;
            this.picVehicle.SizeMode = PictureBoxSizeMode.Zoom;

            // splitContainer - Sol liste dar, Sağ resim geniş (kullanıcı ayarlayabilir)
            this.splitContainer.Dock = DockStyle.Fill;
            this.splitContainer.Orientation = Orientation.Vertical;
            this.splitContainer.SplitterDistance = 300;
            this.splitContainer.BackColor = System.Drawing.Color.White;

            this.splitContainer.Panel1.Controls.Add(this.dgvReport);
            this.splitContainer.Panel2.Controls.Add(this.imagePanel);

            this.leftPanelContainer.Controls.Add(this.splitContainer);

            // ========== FORM ==========
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1400, 1000);
            this.Controls.Add(this.leftPanelContainer);
            this.Controls.Add(this.headerPanel);
            this.Name = "InsideOutsideVehicleReportForm";
            this.Text = "İçerideki-Dışarıdaki Araç Raporu";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Load += this.InsideOutsideVehicleReportForm_Load;

            this.ResumeLayout(false);
        }
    }
}
