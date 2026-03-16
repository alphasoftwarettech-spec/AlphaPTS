using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace AlphaPTS.UI.Forms
{
    public class BlockDefinitionForm : Form
    {
        private readonly string _connectionString;
        private int _selectedBlockId = 0;
        
        private ListView blockListView;
        private TextBox txtBlockName;
        private TextBox txtBlockDescription;
        private CheckBox chkActive;
        private Button btnAdd;
        private Button btnUpdate;
        private Button btnDelete;
        private Button btnClear;

        public BlockDefinitionForm(string connectionString)
        {
            _connectionString = connectionString;
            EnsureBlocksTable();
            InitializeComponent();
            LoadBlocks();
        }

        private void InitializeComponent()
        {
            this.Text = "🔒 Blok Tanımlama";
            this.Size = new Size(800, 450); 
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(800, 450);
            this.FormBorderStyle = FormBorderStyle.FixedSingle; // Formu sabitle
            this.MaximizeBox = false; // Büyütme butonunu gizle

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10)
            };

            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F)); // Sol panel %45
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F)); // Sağ panel %55
            
            // Sol Panel - Liste
            var listGroup = new GroupBox { Text = "🔒 Blok Listesi", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            blockListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            blockListView.Columns.Add("Blok Adı", 100);
            blockListView.Columns.Add("Açıklama", 150);
            blockListView.Columns.Add("Durum", 60);
            blockListView.SelectedIndexChanged += BlockListView_SelectedIndexChanged;

            listGroup.Controls.Add(blockListView);
            mainLayout.Controls.Add(listGroup, 0, 0);

            // Sağ Panel - Form
            var formPanel = CreateFormPanel();
            mainLayout.Controls.Add(formPanel, 1, 0);

            this.Controls.Add(mainLayout);
        }

        private GroupBox CreateFormPanel()
        {
            var panel = new GroupBox { Text = "Blok Bilgileri", Dock = DockStyle.Fill, Padding = new Padding(10), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                AutoSize = false
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            // Satır yükseklikleri
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); // Blok Adı
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F)); // Açıklama
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); // Aktif
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Butonlar

            var labelFont = new Font("Segoe UI", 9F, FontStyle.Bold);
            var textFont = new Font("Segoe UI", 9F, FontStyle.Bold);
            
            int row = 0;

            layout.Controls.Add(new Label { Text = "Blok Adı:", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            txtBlockName = new TextBox { Dock = DockStyle.Fill, Font = textFont, Height = 30 };
            layout.Controls.Add(txtBlockName, 1, row++);

            layout.Controls.Add(new Label { Text = "Açıklama:", Margin = new Padding(5), Font = labelFont, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            txtBlockDescription = new TextBox { Dock = DockStyle.Fill, Multiline = true, Font = textFont };
            layout.Controls.Add(txtBlockDescription, 1, row++);

            chkActive = new CheckBox { Text = "Aktif", Checked = true, Dock = DockStyle.Fill, Font = labelFont };
            layout.Controls.Add(chkActive, 1, row++);

            // Butonlar için FlowLayoutPanel (Yan yana)
            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(20, 10, 0, 0), // Soldan boşluğu azalttım (60 -> 20)
                AutoSize = true
            };

            btnAdd = CreateRoundButton("Ekle", Color.FromArgb(70, 130, 180));
            btnAdd.Click += BtnAdd_Click;
            buttonPanel.Controls.Add(btnAdd);

            btnUpdate = CreateRoundButton("Güncelle", Color.FromArgb(40, 167, 69));
            btnUpdate.Enabled = false;
            btnUpdate.Click += BtnUpdate_Click;
            buttonPanel.Controls.Add(btnUpdate);

            btnDelete = CreateRoundButton("Sil", Color.FromArgb(220, 53, 69));
            btnDelete.Enabled = false;
            btnDelete.Click += BtnDelete_Click;
            buttonPanel.Controls.Add(btnDelete);

            btnClear = CreateRoundButton("Temizle", Color.FromArgb(149, 165, 166));
            btnClear.Click += BtnClear_Click;
            buttonPanel.Controls.Add(btnClear);

            layout.Controls.Add(buttonPanel, 0, row++); // 0. sütuna ekle (en sol)
            layout.SetColumnSpan(buttonPanel, 2); // 2 sütuna yay

            panel.Controls.Add(layout);
            return panel;
        }

        private Button CreateRoundButton(string text, Color bgColor)
        {
            var btn = new Button
            {
                Text = text,
                Width = 85, // Küçük boyut
                Height = 35,
                BackColor = bgColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3) // Küçük boşluk
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.BorderColor = bgColor;
            
            // Oval köşeler
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(0, 0, 15, 15, 180, 90);
            path.AddArc(btn.Width - 15, 0, 15, 15, 270, 90);
            path.AddArc(btn.Width - 15, btn.Height - 15, 15, 15, 0, 90);
            path.AddArc(0, btn.Height - 15, 15, 15, 90, 90);
            path.CloseFigure();
            btn.Region = new System.Drawing.Region(path);
            
            return btn;
        }

        private void BlockListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (blockListView.SelectedItems.Count == 0)
            {
                btnUpdate.Enabled = false;
                btnDelete.Enabled = false;
                _selectedBlockId = 0;
                return;
            }

            _selectedBlockId = (int)blockListView.SelectedItems[0].Tag;
            
            // Seçili bloğu forma yükle
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri)
                    var cmd = new SqlCommand("SELECT BlokAdi, Aciklama, Aktif FROM TabloBloklar WHERE ID = @id", conn);
                    cmd.Parameters.AddWithValue("@id", _selectedBlockId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtBlockName.Text = reader.GetString(0);
                            txtBlockDescription.Text = reader.IsDBNull(1) ? "" : reader.GetString(1);
                            chkActive.Checked = reader.GetBoolean(2);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                // Blok detayları yüklenirken SQL hatası
                Debug.WriteLine($"BlockDefinitionForm: Blok detayları yüklenirken SQL hatası - {ex.Message}");
            }
            
            btnUpdate.Enabled = true;
            btnDelete.Enabled = true;
            btnAdd.Enabled = false;
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBlockName.Text))
            {
                MessageBox.Show("Blok adı gereklidir!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri)
                    var cmd = new SqlCommand("INSERT INTO TabloBloklar (BlokAdi, Aciklama, Aktif, OlusturmaTarihi, GuncellemeTarihi) VALUES (@name, @desc, @active, GETDATE(), GETDATE())", conn);
                    cmd.Parameters.AddWithValue("@name", txtBlockName.Text.Trim());
                    cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(txtBlockDescription.Text) ? (object)DBNull.Value : txtBlockDescription.Text.Trim());
                    cmd.Parameters.AddWithValue("@active", chkActive.Checked);
                    cmd.ExecuteNonQuery();
                }
                
                MessageBox.Show("Blok başarıyla eklendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadBlocks();
                BtnClear_Click(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (_selectedBlockId == 0)
            {
                MessageBox.Show("Lütfen güncellemek istediğiniz bloğu seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri)
                    var cmd = new SqlCommand("UPDATE TabloBloklar SET BlokAdi = @name, Aciklama = @desc, Aktif = @active, GuncellemeTarihi = GETDATE() WHERE ID = @id", conn);
                    cmd.Parameters.AddWithValue("@id", _selectedBlockId);
                    cmd.Parameters.AddWithValue("@name", txtBlockName.Text.Trim());
                    cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(txtBlockDescription.Text) ? (object)DBNull.Value : txtBlockDescription.Text.Trim());
                    cmd.Parameters.AddWithValue("@active", chkActive.Checked);
                    cmd.ExecuteNonQuery();
                }
                
                MessageBox.Show("Blok başarıyla güncellendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadBlocks();
                BtnClear_Click(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedBlockId == 0)
            {
                MessageBox.Show("Lütfen silmek istediğiniz bloğu seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            var result = MessageBox.Show(
                "Bloğu silmek istediğinizden emin misiniz?",
                "Silme Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                try
                {
                    using (var conn = new SqlConnection(_connectionString))
                    {
                        conn.Open();
                        // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri)
                        var cmd = new SqlCommand("UPDATE TabloBloklar SET Aktif = 0 WHERE ID = @id", conn);
                        cmd.Parameters.AddWithValue("@id", _selectedBlockId);
                        cmd.ExecuteNonQuery();
                    }
                    
                    MessageBox.Show("Blok başarıyla silindi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadBlocks();
                    BtnClear_Click(null, null);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            txtBlockName.Clear();
            txtBlockDescription.Clear();
            chkActive.Checked = true;
            blockListView.SelectedItems.Clear();
            btnAdd.Enabled = true;
            btnUpdate.Enabled = false;
            btnDelete.Enabled = false;
        }

        private void EnsureBlocksTable()
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri) - fallback
                    var cmd = new SqlCommand(@"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'TabloBloklar')
                        BEGIN
                            CREATE TABLE TabloBloklar (
                                ID INT IDENTITY(1,1) PRIMARY KEY,
                                BlokAdi NVARCHAR(100) NOT NULL,
                                Aciklama NVARCHAR(500),
                                Aktif BIT NOT NULL DEFAULT 1,
                                OlusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
                                GuncellemeTarihi DATETIME NOT NULL DEFAULT GETDATE()
                            )
                        END", conn);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException ex)
            {
                // TabloBloklar tablosu oluşturulurken SQL hatası
                Debug.WriteLine($"BlockDefinitionForm: TabloBloklar tablosu oluşturulurken SQL hatası - {ex.Message}");
            }
        }

        private void LoadBlocks()
        {
            blockListView.Items.Clear();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // ✅ DÜZELTME: TabloBloklar (gerçek blok verileri)
                    var cmd = new SqlCommand("SELECT ID, BlokAdi, Aciklama, Aktif FROM TabloBloklar WHERE Aktif = 1 ORDER BY BlokAdi", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var item = new ListViewItem(reader.GetString(1));
                            item.SubItems.Add(reader.IsDBNull(2) ? "" : reader.GetString(2));
                            item.SubItems.Add(reader.GetBoolean(3) ? "Aktif" : "Pasif");
                            item.Tag = reader.GetInt32(0);
                            blockListView.Items.Add(item);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                // Blok listesi yüklenirken SQL hatası
                Debug.WriteLine($"BlockDefinitionForm: Blok listesi yüklenirken SQL hatası - {ex.Message}");
            }
        }
    }
}
