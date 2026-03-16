namespace AlphaPTS.UI.Forms
{
    partial class ExcelImportForm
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

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.SuspendLayout();

            // Form
            this.Text = "Abone Excel İmport İşlemleri";
            this.Size = new System.Drawing.Size(1150, 650);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);

            // Main Layout
            var mainPanel = new System.Windows.Forms.Panel
            {
                Dock = System.Windows.Forms.DockStyle.Fill,
                Padding = new System.Windows.Forms.Padding(10)
            };
            this.Controls.Add(mainPanel);

            // ===== TOP PANEL =====
            var topPanel = new System.Windows.Forms.Panel
            {
                Dock = System.Windows.Forms.DockStyle.Top,
                Height = 100
            };
            mainPanel.Controls.Add(topPanel);

            // Sol üst - Excel İmport İşlemleri başlığı ve checkboxlar
            var lblTitle = new System.Windows.Forms.Label
            {
                Text = "📁 Excel İmport İşlemleri",
                Location = new System.Drawing.Point(10, 10),
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold)
            };
            topPanel.Controls.Add(lblTitle);

            // Kayıt Sayısı
            lblRecordCount = new System.Windows.Forms.Label
            {
                Text = "Kayıt Sayısı : 0",
                Location = new System.Drawing.Point(200, 10),
                AutoSize = true,
                ForeColor = System.Drawing.Color.Blue,
                Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold)
            };
            topPanel.Controls.Add(lblRecordCount);

            // Checkbox - Kayıtlı Aboneler Silinsin
            chkDeleteExisting = new System.Windows.Forms.CheckBox
            {
                Text = "Kayıtlı Aboneler Silinsin",
                Location = new System.Drawing.Point(10, 35),
                AutoSize = true,
                ForeColor = System.Drawing.Color.Red,
                Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold)
            };
            topPanel.Controls.Add(chkDeleteExisting);

            // Checkbox - Excel'i Güncel Liste Kabul Et
            chkUpdateExisting = new System.Windows.Forms.CheckBox
            {
                Text = "Excel'i Güncel Liste Kabul Et",
                Location = new System.Drawing.Point(10, 58),
                AutoSize = true,
                Checked = true,
                ForeColor = System.Drawing.Color.Green,
                Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold)
            };
            topPanel.Controls.Add(chkUpdateExisting);

            // Geçiş Grubu
            var lblGecisGrubu = new System.Windows.Forms.Label
            {
                Text = "Geçiş Grubu :",
                Location = new System.Drawing.Point(10, 82),
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold)
            };
            topPanel.Controls.Add(lblGecisGrubu);

            cmbGecisGrubu = new System.Windows.Forms.ComboBox
            {
                Location = new System.Drawing.Point(100, 79),
                Size = new System.Drawing.Size(200, 25),
                DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList,
                Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold)
            };
            topPanel.Controls.Add(cmbGecisGrubu);

            // ===== ARAÇ DURUMLARI GROUPBOX =====
            var grpAracDurumlari = new System.Windows.Forms.GroupBox
            {
                Text = "Araç Durumları",
                Location = new System.Drawing.Point(330, 5),
                Size = new System.Drawing.Size(200, 90),
                Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold)
            };
            topPanel.Controls.Add(grpAracDurumlari);

            rdoIcerde = new System.Windows.Forms.RadioButton
            {
                Text = "İçerde",
                Location = new System.Drawing.Point(15, 25),
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 9F)
            };
            grpAracDurumlari.Controls.Add(rdoIcerde);

            rdoBelirsiz = new System.Windows.Forms.RadioButton
            {
                Text = "Belirsiz",
                Location = new System.Drawing.Point(100, 25),
                AutoSize = true,
                Checked = true,
                Font = new System.Drawing.Font("Segoe UI", 9F)
            };
            grpAracDurumlari.Controls.Add(rdoBelirsiz);

            rdoDisarda = new System.Windows.Forms.RadioButton
            {
                Text = "Dışarda",
                Location = new System.Drawing.Point(15, 55),
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 9F)
            };
            grpAracDurumlari.Controls.Add(rdoDisarda);

            // ===== EXCEL LİSTESİNİ SEÇ BUTONU =====
            btnSelectExcel = new System.Windows.Forms.Button
            {
                Text = "   Excel  Listesini Seç",
                Location = new System.Drawing.Point(560, 20),
                Size = new System.Drawing.Size(180, 70),
                Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold),
                BackColor = System.Drawing.Color.White,
                FlatStyle = System.Windows.Forms.FlatStyle.Standard,
                ImageAlign = System.Drawing.ContentAlignment.MiddleLeft,
                TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText,
                Cursor = System.Windows.Forms.Cursors.Hand
            };
            btnSelectExcel.Click += BtnSelectExcel_Click;
            topPanel.Controls.Add(btnSelectExcel);

            // ===== ARAMA PANELİ =====
            var searchPanel = new System.Windows.Forms.Panel
            {
                Dock = System.Windows.Forms.DockStyle.Top,
                Height = 40
            };
            mainPanel.Controls.Add(searchPanel);
            searchPanel.BringToFront();

            txtSearch = new System.Windows.Forms.TextBox
            {
                Location = new System.Drawing.Point(10, 8),
                Size = new System.Drawing.Size(400, 25),
                Font = new System.Drawing.Font("Segoe UI", 10F)
            };
            txtSearch.Text = "Tüm Alanlarda Ara";
            txtSearch.ForeColor = System.Drawing.Color.Gray;
            txtSearch.GotFocus += (s, e) =>
            {
                if (txtSearch.Text == "Tüm Alanlarda Ara")
                {
                    txtSearch.Text = "";
                    txtSearch.ForeColor = System.Drawing.Color.Black;
                }
            };
            txtSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtSearch.Text))
                {
                    txtSearch.Text = "Tüm Alanlarda Ara";
                    txtSearch.ForeColor = System.Drawing.Color.Gray;
                }
            };
            txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == System.Windows.Forms.Keys.Enter)
                {
                    BtnSearch_Click(s, e);
                    e.SuppressKeyPress = true;
                }
            };
            searchPanel.Controls.Add(txtSearch);

            var btnSearch = new System.Windows.Forms.Button
            {
                Text = "Ara",
                Location = new System.Drawing.Point(420, 6),
                Size = new System.Drawing.Size(60, 28),
                Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold)
            };
            btnSearch.Click += BtnSearch_Click;
            searchPanel.Controls.Add(btnSearch);

            // ===== DATAGRIDVIEW =====
            dataGridView = new System.Windows.Forms.DataGridView
            {
                Dock = System.Windows.Forms.DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Segoe UI", 9F),
                ColumnHeadersDefaultCellStyle = new System.Windows.Forms.DataGridViewCellStyle
                {
                    Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold),
                    BackColor = System.Drawing.Color.FromArgb(240, 240, 240)
                }
            };

            dataGridView.Columns.Add("PlateNumber", "Plaka");
            dataGridView.Columns.Add("OwnerName", "Adı");
            dataGridView.Columns.Add("OwnerSurname", "Soyadı");
            dataGridView.Columns.Add("Phone", "GSM");
            dataGridView.Columns.Add("Brand", "Marka");
            dataGridView.Columns.Add("Model", "Model");
            dataGridView.Columns.Add("Color", "Renk");
            dataGridView.Columns.Add("GroupName", "Geçiş Grubu");
            dataGridView.Columns.Add("Notes", "Bilgi");
            dataGridView.Columns.Add("CreatedBy", "Kayıt Eden");
            dataGridView.Columns.Add("CreatedDate", "Kayıt Tarihi");
            dataGridView.Columns.Add("VehicleStatus", "Araç Durumu");
            dataGridView.Columns.Add("Status", "Durum");

            dataGridView.Columns["PlateNumber"].Width = 90;
            dataGridView.Columns["OwnerName"].Width = 90;
            dataGridView.Columns["OwnerSurname"].Width = 90;
            dataGridView.Columns["Phone"].Width = 90;
            dataGridView.Columns["Brand"].Width = 70;
            dataGridView.Columns["Model"].Width = 70;
            dataGridView.Columns["Color"].Width = 60;
            dataGridView.Columns["GroupName"].Width = 90;
            dataGridView.Columns["Notes"].Width = 80;
            dataGridView.Columns["CreatedBy"].Width = 80;
            dataGridView.Columns["CreatedDate"].Width = 100;
            dataGridView.Columns["VehicleStatus"].Width = 80;
            dataGridView.Columns["Status"].Width = 60;

            mainPanel.Controls.Add(dataGridView);
            dataGridView.BringToFront();

            // ===== ALT PANEL =====
            var bottomPanel = new System.Windows.Forms.Panel
            {
                Dock = System.Windows.Forms.DockStyle.Bottom,
                Height = 60,
                BackColor = System.Drawing.Color.FromArgb(240, 240, 240)
            };
            mainPanel.Controls.Add(bottomPanel);

            // Excel ikonu (placeholder)
            var lblExcelIcon = new System.Windows.Forms.Label
            {
                Text = "📊",
                Location = new System.Drawing.Point(10, 15),
                Size = new System.Drawing.Size(40, 40),
                Font = new System.Drawing.Font("Segoe UI", 20F)
            };
            bottomPanel.Controls.Add(lblExcelIcon);

            // Aktarmaya Başla butonu
            btnStartImport = new System.Windows.Forms.Button
            {
                Text = "Excel Listesini Abone Listesine Aktarmaya Başla",
                Location = new System.Drawing.Point(60, 10),
                Size = new System.Drawing.Size(1050, 40),
                Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold),
                BackColor = System.Drawing.Color.White,
                FlatStyle = System.Windows.Forms.FlatStyle.Standard,
                Cursor = System.Windows.Forms.Cursors.Hand
            };
            btnStartImport.Click += BtnStartImport_Click;
            bottomPanel.Controls.Add(btnStartImport);

            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Label lblRecordCount;
        private System.Windows.Forms.CheckBox chkDeleteExisting;
        private System.Windows.Forms.CheckBox chkUpdateExisting;
        private System.Windows.Forms.ComboBox cmbGecisGrubu;
        private System.Windows.Forms.RadioButton rdoIcerde;
        private System.Windows.Forms.RadioButton rdoBelirsiz;
        private System.Windows.Forms.RadioButton rdoDisarda;
        private System.Windows.Forms.Button btnSelectExcel;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.DataGridView dataGridView;
        private System.Windows.Forms.Button btnStartImport;
    }
}
