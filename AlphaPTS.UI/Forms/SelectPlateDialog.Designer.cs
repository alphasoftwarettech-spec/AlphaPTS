using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    partial class SelectPlateDialog
    {
        private System.ComponentModel.IContainer components = null;
        protected Label lblAra;
        protected TextBox txtAra;
        protected Button btnAra;
        protected DataGridView dgvPlates;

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
            this.ClientSize = new System.Drawing.Size(750, 500);
            this.Text = "Kayıtlı Abone Araç Listesi";
            this.Name = "SelectPlateDialog";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Load += SelectPlateDialog_Load;

            // Arama Panel
            var searchPanel = new Panel
            {
                Height = 55,
                Dock = DockStyle.Top,
                Padding = new Padding(10),
                BackColor = System.Drawing.SystemColors.Control
            };

            lblAra = new Label 
            { 
                Text = "Tüm Alanlarda Ara", 
                Location = new System.Drawing.Point(10, 8), 
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold)
            };

            txtAra = new TextBox 
            { 
                Location = new System.Drawing.Point(10, 28), 
                Width = 600, 
                Height = 24,
                Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold)
            };
            txtAra.KeyDown += TxtAra_KeyDown;

            btnAra = new Button 
            { 
                Text = "Ara", 
                Location = new System.Drawing.Point(620, 28), 
                Width = 70, 
                Height = 24,
                Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold)
            };
            btnAra.Click += BtnAra_Click;

            searchPanel.Controls.AddRange(new Control[] { lblAra, txtAra, btnAra });

            // DataGridView
            dgvPlates = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = System.Drawing.Color.White,
                RowHeadersVisible = false
            };

            dgvPlates.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = System.Drawing.Color.Gainsboro,
                Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold)
            };

            dgvPlates.DefaultCellStyle = new DataGridViewCellStyle
            {
                Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold)
            };

            dgvPlates.Columns.AddRange(
                new DataGridViewTextBoxColumn { HeaderText = "Plaka", Width = 130, Name = "Plaka", AutoSizeMode = DataGridViewAutoSizeColumnMode.None },
                new DataGridViewTextBoxColumn { HeaderText = "Adı", Width = 150, Name = "Adi", AutoSizeMode = DataGridViewAutoSizeColumnMode.None },
                new DataGridViewTextBoxColumn { HeaderText = "Soyadı", Width = 150, Name = "Soyadi", AutoSizeMode = DataGridViewAutoSizeColumnMode.None },
                new DataGridViewTextBoxColumn { HeaderText = "Blok", Width = 80, Name = "Blok", AutoSizeMode = DataGridViewAutoSizeColumnMode.None },
                new DataGridViewTextBoxColumn { HeaderText = "Daire", Width = 80, Name = "Daire", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill }
            );
            dgvPlates.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

            dgvPlates.CellDoubleClick += DgvPlates_CellDoubleClick;

            // Controls
            this.Controls.Add(dgvPlates);
            this.Controls.Add(searchPanel);
        }
    }
}
