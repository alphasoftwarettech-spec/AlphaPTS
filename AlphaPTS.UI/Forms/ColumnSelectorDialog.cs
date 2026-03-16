using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class ColumnSelectorDialog : Form
    {
        private CheckedListBox checkedListBox;
        private Button btnTumunuSec;
        private Button btnTumunuKaldir;
        private Button btnTamam;
        private Button btnIptal;
        
        public List<string> SelectedColumns { get; private set; } = new List<string>();
        
        public ColumnSelectorDialog(List<string> allColumns, List<string> visibleColumns)
        {
            InitializeComponent();
            LoadColumns(allColumns, visibleColumns);
        }
        
        private void InitializeComponent()
        {
            this.Text = "Görünür Alanları Seç";
            this.Size = new Size(350, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.BackColor = Color.White;
            
            // Başlık Label
            var lblTitle = new Label
            {
                Text = "Görmek istediğiniz alanları seçin:",
                Location = new Point(15, 15),
                Size = new Size(300, 25),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            this.Controls.Add(lblTitle);
            
            // CheckedListBox
            checkedListBox = new CheckedListBox
            {
                Location = new Point(15, 45),
                Size = new Size(305, 330),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                CheckOnClick = true,
                BorderStyle = BorderStyle.FixedSingle
            };
            this.Controls.Add(checkedListBox);
            
            // Tümünü Seç butonu
            btnTumunuSec = new Button
            {
                Text = "Tümünü Seç",
                Location = new Point(15, 385),
                Size = new Size(145, 32),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(52, 152, 219),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnTumunuSec.FlatAppearance.BorderSize = 0;
            btnTumunuSec.Click += BtnTumunuSec_Click;
            this.Controls.Add(btnTumunuSec);
            
            // Tümünü Kaldır butonu
            btnTumunuKaldir = new Button
            {
                Text = "Tümünü Kaldır",
                Location = new Point(175, 385),
                Size = new Size(145, 32),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(231, 76, 60),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnTumunuKaldir.FlatAppearance.BorderSize = 0;
            btnTumunuKaldir.Click += BtnTumunuKaldir_Click;
            this.Controls.Add(btnTumunuKaldir);
            
            // Tamam butonu
            btnTamam = new Button
            {
                Text = "Tamam",
                Location = new Point(15, 425),
                Size = new Size(145, 35),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK
            };
            btnTamam.FlatAppearance.BorderSize = 0;
            btnTamam.Click += BtnTamam_Click;
            this.Controls.Add(btnTamam);
            
            // İptal butonu
            btnIptal = new Button
            {
                Text = "İptal",
                Location = new Point(175, 425),
                Size = new Size(145, 35),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Color.FromArgb(149, 165, 166),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel
            };
            btnIptal.FlatAppearance.BorderSize = 0;
            this.Controls.Add(btnIptal);
            
            this.AcceptButton = btnTamam;
            this.CancelButton = btnIptal;
        }
        
        private void LoadColumns(List<string> allColumns, List<string> visibleColumns)
        {
            checkedListBox.Items.Clear();
            
            foreach (var col in allColumns)
            {
                bool isVisible = visibleColumns.Contains(col);
                checkedListBox.Items.Add(col, isVisible);
            }
        }
        
        private void BtnTumunuSec_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < checkedListBox.Items.Count; i++)
            {
                checkedListBox.SetItemChecked(i, true);
            }
        }
        
        private void BtnTumunuKaldir_Click(object sender, EventArgs e)
        {
            for (int i = 0; i < checkedListBox.Items.Count; i++)
            {
                checkedListBox.SetItemChecked(i, false);
            }
        }
        
        private void BtnTamam_Click(object sender, EventArgs e)
        {
            SelectedColumns.Clear();
            
            foreach (var item in checkedListBox.CheckedItems)
            {
                SelectedColumns.Add(item.ToString());
            }
            
            if (SelectedColumns.Count == 0)
            {
                MessageBox.Show("En az bir alan seçmelisiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                this.DialogResult = DialogResult.None;
                return;
            }
        }
    }
}
