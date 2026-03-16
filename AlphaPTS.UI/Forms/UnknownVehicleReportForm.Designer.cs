namespace AlphaPTS.UI.Forms
{
    partial class UnknownVehicleReportForm
    {
        private System.ComponentModel.IContainer components = null;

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
            
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.pnlSearch = new System.Windows.Forms.Panel();
            this.pnlContent = new System.Windows.Forms.Panel();
            
            this.pnlHeaderLeft = new System.Windows.Forms.Panel();
            this.pnlHeaderCenter = new System.Windows.Forms.Panel();
            this.pnlHeaderRight = new System.Windows.Forms.Panel();
            
            this.lblBaslangic = new System.Windows.Forms.Label();
            this.dtpBaslangic = new System.Windows.Forms.DateTimePicker();
            this.lblBitis = new System.Windows.Forms.Label();
            this.dtpBitis = new System.Windows.Forms.DateTimePicker();
            
            this.btnRaporla = new System.Windows.Forms.Button();
            this.btnDisariAktar = new System.Windows.Forms.Button();
            this.btnYazdir = new System.Windows.Forms.Button();
            
            this.lblKayitSayisi = new System.Windows.Forms.Label();
            this.chkFilterleriTemizle = new System.Windows.Forms.CheckBox();
            this.chkResimliRapor = new System.Windows.Forms.CheckBox();
            this.chkParklamaSitesi = new System.Windows.Forms.CheckBox();
            
            this.lblAra = new System.Windows.Forms.Label();
            this.txtAra = new System.Windows.Forms.TextBox();
            this.btnAra = new System.Windows.Forms.Button();
            
            this.splitContainer = new System.Windows.Forms.SplitContainer();
            this.dgvReport = new System.Windows.Forms.DataGridView();
            this.picVehicle = new AlphaPTS.UI.Controls.CoverPictureBox();

            this.pnlHeader.SuspendLayout();
            this.pnlSearch.SuspendLayout();
            this.pnlContent.SuspendLayout();
            this.pnlHeaderLeft.SuspendLayout();
            this.pnlHeaderCenter.SuspendLayout();
            this.pnlHeaderRight.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).BeginInit();
            this.splitContainer.Panel1.SuspendLayout();
            this.splitContainer.Panel2.SuspendLayout();
            this.splitContainer.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvReport)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.picVehicle)).BeginInit();
            this.SuspendLayout();

            // HEADER PANEL
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Height = 105;
            this.pnlHeader.BackColor = System.Drawing.Color.White;
            this.pnlHeader.Controls.Add(this.pnlHeaderRight);
            this.pnlHeader.Controls.Add(this.pnlHeaderCenter);
            this.pnlHeader.Controls.Add(this.pnlHeaderLeft);
            this.pnlHeader.Name = "pnlHeader";

            // LEFT PANEL (Dates)
            this.pnlHeaderLeft.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlHeaderLeft.Width = 420;
            this.pnlHeaderLeft.BackColor = System.Drawing.Color.White;
            this.pnlHeaderLeft.Padding = new System.Windows.Forms.Padding(8);
            this.pnlHeaderLeft.Name = "pnlHeaderLeft";

            // Başlangıç
            this.lblBaslangic.AutoSize = true;
            this.lblBaslangic.Font = new System.Drawing.Font("Segoe UI", 12f, System.Drawing.FontStyle.Bold);
            this.lblBaslangic.Text = "Başlangıç Tarihi :";
            this.lblBaslangic.Location = new System.Drawing.Point(8, 8);
            this.pnlHeaderLeft.Controls.Add(this.lblBaslangic);

            this.dtpBaslangic.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpBaslangic.CustomFormat = "dd.MM.yyyy HH:mm";
            this.dtpBaslangic.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold);
            this.dtpBaslangic.Value = System.DateTime.Today.AddDays(-30);
            this.dtpBaslangic.Location = new System.Drawing.Point(160, 8);
            this.dtpBaslangic.Size = new System.Drawing.Size(190, 25);
            this.pnlHeaderLeft.Controls.Add(this.dtpBaslangic);

            // Bitiş
            this.lblBitis.AutoSize = true;
            this.lblBitis.Font = new System.Drawing.Font("Segoe UI", 12f, System.Drawing.FontStyle.Bold);
            this.lblBitis.Text = "Bitiş Tarihi :";
            this.lblBitis.Location = new System.Drawing.Point(8, 48);
            this.pnlHeaderLeft.Controls.Add(this.lblBitis);

            this.dtpBitis.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpBitis.CustomFormat = "dd.MM.yyyy HH:mm";
            this.dtpBitis.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold);
            this.dtpBitis.Value = System.DateTime.Today.AddHours(23).AddMinutes(59);
            this.dtpBitis.Location = new System.Drawing.Point(160, 48);
            this.dtpBitis.Size = new System.Drawing.Size(190, 25);
            this.pnlHeaderLeft.Controls.Add(this.dtpBitis);

            // CENTER PANEL (Buttons)
            this.pnlHeaderCenter.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlHeaderCenter.BackColor = System.Drawing.Color.White;
            this.pnlHeaderCenter.Padding = new System.Windows.Forms.Padding(8);
            this.pnlHeaderCenter.Name = "pnlHeaderCenter";

            this.btnRaporla.Text = "Raporla";
            this.btnRaporla.Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold);
            this.btnRaporla.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRaporla.Width = 100;
            this.btnRaporla.Height = 38;
            this.btnRaporla.Location = new System.Drawing.Point(20, 25);
            this.btnRaporla.Click += this.BtnRaporla_Click;
            this.pnlHeaderCenter.Controls.Add(this.btnRaporla);

            this.btnDisariAktar.Text = "Dışa Aktar";
            this.btnDisariAktar.Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold);
            this.btnDisariAktar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDisariAktar.Width = 115;
            this.btnDisariAktar.Height = 38;
            this.btnDisariAktar.Location = new System.Drawing.Point(130, 25);
            this.pnlHeaderCenter.Controls.Add(this.btnDisariAktar);

            this.btnYazdir.Text = "Yazdır";
            this.btnYazdir.Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold);
            this.btnYazdir.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnYazdir.Width = 100;
            this.btnYazdir.Height = 38;
            this.btnYazdir.Location = new System.Drawing.Point(255, 25);
            this.pnlHeaderCenter.Controls.Add(this.btnYazdir);

            // RIGHT PANEL (Options)
            this.pnlHeaderRight.Dock = System.Windows.Forms.DockStyle.Right;
            this.pnlHeaderRight.Width = 300;
            this.pnlHeaderRight.BackColor = System.Drawing.Color.White;
            this.pnlHeaderRight.Padding = new System.Windows.Forms.Padding(8);
            this.pnlHeaderRight.Name = "pnlHeaderRight";

            this.lblKayitSayisi.AutoSize = true;
            this.lblKayitSayisi.Font = new System.Drawing.Font("Segoe UI", 12f, System.Drawing.FontStyle.Bold);
            this.lblKayitSayisi.ForeColor = System.Drawing.Color.MidnightBlue;
            this.lblKayitSayisi.Text = "Kayıt Sayısı : 0";
            this.lblKayitSayisi.Location = new System.Drawing.Point(8, 8);
            this.pnlHeaderRight.Controls.Add(this.lblKayitSayisi);

            this.chkFilterleriTemizle.AutoSize = true;
            this.chkFilterleriTemizle.Font = new System.Drawing.Font("Segoe UI", 11f, System.Drawing.FontStyle.Bold);
            this.chkFilterleriTemizle.Text = "Filtreleri Temizle";
            this.chkFilterleriTemizle.Location = new System.Drawing.Point(8, 30);
            this.chkFilterleriTemizle.CheckedChanged += this.ChkFilterleriTemizle_CheckedChanged;
            this.pnlHeaderRight.Controls.Add(this.chkFilterleriTemizle);

            this.chkResimliRapor.AutoSize = true;
            this.chkResimliRapor.Checked = true;
            this.chkResimliRapor.Font = new System.Drawing.Font("Segoe UI", 11f, System.Drawing.FontStyle.Bold);
            this.chkResimliRapor.Text = "Raporu Resimli Oluştur";
            this.chkResimliRapor.Location = new System.Drawing.Point(8, 52);
            this.pnlHeaderRight.Controls.Add(this.chkResimliRapor);

            this.chkParklamaSitesi.AutoSize = true;
            this.chkParklamaSitesi.Font = new System.Drawing.Font("Segoe UI", 11f, System.Drawing.FontStyle.Bold);
            this.chkParklamaSitesi.Text = "Parklanma Süresini Göster";
            this.chkParklamaSitesi.Location = new System.Drawing.Point(8, 74);
            this.pnlHeaderRight.Controls.Add(this.chkParklamaSitesi);

            // SEARCH PANEL
            this.pnlSearch.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlSearch.Height = 45;
            this.pnlSearch.BackColor = System.Drawing.Color.White;
            this.pnlSearch.Padding = new System.Windows.Forms.Padding(8);
            this.pnlSearch.Name = "pnlSearch";

            this.txtAra.Font = new System.Drawing.Font("Segoe UI", 12f);
            this.txtAra.Location = new System.Drawing.Point(8, 8);
            this.txtAra.Size = new System.Drawing.Size(400, 30);
            this.pnlSearch.Controls.Add(this.txtAra);

            this.btnAra.Text = "Ara";
            this.btnAra.Font = new System.Drawing.Font("Segoe UI", 12, System.Drawing.FontStyle.Bold);
            this.btnAra.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAra.Location = new System.Drawing.Point(418, 8);
            this.btnAra.Size = new System.Drawing.Size(80, 30);
            this.btnAra.Click += this.BtnAra_Click;
            this.pnlSearch.Controls.Add(this.btnAra);

            // CONTENT PANEL
            this.pnlContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlContent.BackColor = System.Drawing.Color.White;
            this.pnlContent.Controls.Add(this.splitContainer);
            this.pnlContent.Name = "pnlContent";

            // SPLIT CONTAINER - Sol liste dar, Sağ resim geniş (kullanıcı ayarlayabilir)
            this.splitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer.Orientation = System.Windows.Forms.Orientation.Vertical;
            this.splitContainer.SplitterDistance = 300;
            this.splitContainer.BackColor = System.Drawing.Color.White;
            this.splitContainer.Panel1.Controls.Add(this.dgvReport);
            this.splitContainer.Panel2.Controls.Add(this.picVehicle);
            this.splitContainer.Name = "splitContainer";

            // DATA GRID VIEW
            this.dgvReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvReport.AutoGenerateColumns = false;
            this.dgvReport.AllowUserToAddRows = false;
            this.dgvReport.ReadOnly = true;
            this.dgvReport.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvReport.BackgroundColor = System.Drawing.Color.White;
            this.dgvReport.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.dgvReport.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvReport.ColumnHeadersDefaultCellStyle = new System.Windows.Forms.DataGridViewCellStyle
            {
                BackColor = System.Drawing.Color.Gainsboro,
                Font = new System.Drawing.Font("Segoe UI", 11, System.Drawing.FontStyle.Bold)
            };
            this.dgvReport.DefaultCellStyle = new System.Windows.Forms.DataGridViewCellStyle
            {
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold)
            };
            this.dgvReport.CellClick += this.DgvReport_CellClick;
            this.dgvReport.Name = "dgvReport";

            this.dgvReport.Columns.AddRange(
                new System.Windows.Forms.DataGridViewTextBoxColumn { HeaderText = "Plaka", DataPropertyName = "PlateNumber", FillWeight = 80, MinimumWidth = 70, Name = "PlateNumberColumn" },
                new System.Windows.Forms.DataGridViewTextBoxColumn { HeaderText = "Açıklama", DataPropertyName = "Notes", FillWeight = 100, MinimumWidth = 90, Name = "NotesColumn" },
                new System.Windows.Forms.DataGridViewTextBoxColumn { HeaderText = "Tarih Saat", DataPropertyName = "LastSeenDate", FillWeight = 120, MinimumWidth = 110, Name = "LastSeenDateColumn" },
                new System.Windows.Forms.DataGridViewTextBoxColumn { HeaderText = "Geçiş Noktası", DataPropertyName = "Location", FillWeight = 100, MinimumWidth = 90, Name = "LocationColumn" },
                new System.Windows.Forms.DataGridViewTextBoxColumn { HeaderText = "Giriş/Çıkış", DataPropertyName = "EventType", FillWeight = 80, MinimumWidth = 70, Name = "EventTypeColumn" },
                new System.Windows.Forms.DataGridViewTextBoxColumn { HeaderText = "İşlem Durumu", DataPropertyName = "Status", FillWeight = 90, MinimumWidth = 80, Name = "StatusColumn" },
                new System.Windows.Forms.DataGridViewTextBoxColumn { HeaderText = "PlateImagePath", DataPropertyName = "PlateImagePath", Name = "PlateImagePath", Visible = false, Width = 1 }
            );

            // PICTURE BOX - Zoom ile fit-to-panel, scroll ile kaydırma
            this.picVehicle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.picVehicle.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picVehicle.BackColor = System.Drawing.Color.WhiteSmoke;
            this.picVehicle.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.picVehicle.Name = "picVehicle";

            // FORM
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1400, 800);
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlSearch);
            this.Controls.Add(this.pnlHeader);
            this.Name = "UnknownVehicleReportForm";
            this.Text = "Tanımsız Araç Raporlama İşlemleri";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;

            this.pnlHeader.ResumeLayout(false);
            this.pnlSearch.ResumeLayout(false);
            this.pnlSearch.PerformLayout();
            this.pnlContent.ResumeLayout(false);
            this.pnlHeaderLeft.ResumeLayout(false);
            this.pnlHeaderLeft.PerformLayout();
            this.pnlHeaderCenter.ResumeLayout(false);
            this.pnlHeaderRight.ResumeLayout(false);
            this.pnlHeaderRight.PerformLayout();
            this.splitContainer.Panel1.ResumeLayout(false);
            this.splitContainer.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).EndInit();
            this.splitContainer.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvReport)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.picVehicle)).EndInit();
            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Panel pnlSearch;
        private System.Windows.Forms.Panel pnlContent;
        private System.Windows.Forms.Panel pnlHeaderLeft;
        private System.Windows.Forms.Panel pnlHeaderCenter;
        private System.Windows.Forms.Panel pnlHeaderRight;
        private System.Windows.Forms.Label lblBaslangic;
        private System.Windows.Forms.DateTimePicker dtpBaslangic;
        private System.Windows.Forms.Label lblBitis;
        private System.Windows.Forms.DateTimePicker dtpBitis;
        private System.Windows.Forms.Button btnRaporla;
        private System.Windows.Forms.Button btnDisariAktar;
        private System.Windows.Forms.Button btnYazdir;
        private System.Windows.Forms.Label lblKayitSayisi;
        private System.Windows.Forms.CheckBox chkFilterleriTemizle;
        private System.Windows.Forms.CheckBox chkResimliRapor;
        private System.Windows.Forms.CheckBox chkParklamaSitesi;
        private System.Windows.Forms.Label lblAra;
        private System.Windows.Forms.TextBox txtAra;
        private System.Windows.Forms.Button btnAra;
        private System.Windows.Forms.SplitContainer splitContainer;
        private System.Windows.Forms.DataGridView dgvReport;
        private AlphaPTS.UI.Controls.CoverPictureBox picVehicle;
    }
}
