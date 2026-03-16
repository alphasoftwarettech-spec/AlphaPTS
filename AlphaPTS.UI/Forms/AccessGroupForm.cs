using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public class AccessGroupForm : Form
    {
        private ListView groupListView;
        private TextBox txtGroupName;
        private TextBox txtGroupDescription;
        private CheckBox chkActive;
        private Button btnAdd;
        private Button btnUpdate;
        private Button btnDelete;
        private Button btnClear;
        
        private readonly string _connectionString;
        private int _selectedGroupId = 0;

        public AccessGroupForm()
        {
            _connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
            InitializeComponent();
            LoadGroups();
        }
        
        public AccessGroupForm(string connectionString)
        {
            _connectionString = connectionString;
            InitializeComponent();
            LoadGroups();
        }

        private void InitializeComponent()
        {
            this.Text = "👥 Geçiş Grubu Yönetimi";
            this.Size = new Size(800, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 10F);

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10)
            };

            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

            // Sol Panel - Grup Listesi
            var listGroup = new GroupBox { Text = "👥 Grup Listesi", Dock = DockStyle.Fill };
            groupListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Font = new Font("Segoe UI", 10F)
            };

            groupListView.Columns.Add("ID", 50);
            groupListView.Columns.Add("Grup Adı", 180);
            groupListView.Columns.Add("Açıklama", 180);
            groupListView.Columns.Add("Durum", 80);
            groupListView.SelectedIndexChanged += GroupListView_SelectedIndexChanged;

            listGroup.Controls.Add(groupListView);
            mainLayout.Controls.Add(listGroup, 0, 0);

            // Sağ Panel - Form
            var formPanel = CreateFormPanel();
            mainLayout.Controls.Add(formPanel, 1, 0);

            this.Controls.Add(mainLayout);
        }

        private GroupBox CreateFormPanel()
        {
            var panel = new GroupBox { Text = "📝 Grup Bilgileri", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                AutoSize = true
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            int row = 0;

            layout.Controls.Add(new Label { Text = "Grup Adı:", Margin = new Padding(5), TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            txtGroupName = new TextBox { Dock = DockStyle.Fill };
            layout.Controls.Add(txtGroupName, 1, row++);

            layout.Controls.Add(new Label { Text = "Açıklama:", Margin = new Padding(5), TextAlign = ContentAlignment.MiddleLeft }, 0, row);
            txtGroupDescription = new TextBox { Dock = DockStyle.Fill, Multiline = true, Height = 80 };
            layout.Controls.Add(txtGroupDescription, 1, row++);

            chkActive = new CheckBox { Text = "Aktif", Checked = true, Dock = DockStyle.Fill };
            layout.Controls.Add(chkActive, 1, row++);

            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 10, 0, 0)
            };

            btnAdd = new Button { Text = "➕ Ekle", Width = 80, Height = 35, BackColor = Color.FromArgb(40, 167, 69), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnAdd.Click += BtnAdd_Click;
            buttonPanel.Controls.Add(btnAdd);

            btnUpdate = new Button { Text = "✏️ Güncelle", Width = 90, Height = 35, BackColor = Color.FromArgb(0, 123, 255), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false };
            btnUpdate.Click += BtnUpdate_Click;
            buttonPanel.Controls.Add(btnUpdate);

            btnDelete = new Button { Text = "🗑️ Sil", Width = 70, Height = 35, BackColor = Color.FromArgb(220, 53, 69), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false };
            btnDelete.Click += BtnDelete_Click;
            buttonPanel.Controls.Add(btnDelete);

            btnClear = new Button { Text = "🔄 Temizle", Width = 90, Height = 35, BackColor = Color.FromArgb(108, 117, 125), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnClear.Click += BtnClear_Click;
            buttonPanel.Controls.Add(btnClear);

            layout.Controls.Add(buttonPanel, 0, row++);
            layout.SetColumnSpan(buttonPanel, 2);

            panel.Controls.Add(layout);
            return panel;
        }

        private void GroupListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (groupListView.SelectedItems.Count == 0)
            {
                _selectedGroupId = 0;
                btnUpdate.Enabled = false;
                btnDelete.Enabled = false;
                btnAdd.Enabled = true;
                return;
            }

            var selectedItem = groupListView.SelectedItems[0];
            _selectedGroupId = int.Parse(selectedItem.SubItems[0].Text);
            txtGroupName.Text = selectedItem.SubItems[1].Text;
            txtGroupDescription.Text = selectedItem.SubItems[2].Text;
            chkActive.Checked = selectedItem.SubItems[3].Text == "Aktif";

            btnUpdate.Enabled = true;
            btnDelete.Enabled = true;
            btnAdd.Enabled = false;
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtGroupName.Text))
            {
                MessageBox.Show("Grup adı gereklidir!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    var sql = @"INSERT INTO AccessGroups (Name, Description, IsActive, CreatedDate, UpdatedDate) 
                                VALUES (@Name, @Description, @IsActive, GETDATE(), GETDATE())";
                    
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", txtGroupName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Description", txtGroupDescription.Text?.Trim() ?? "");
                        cmd.Parameters.AddWithValue("@IsActive", chkActive.Checked);
                        cmd.ExecuteNonQuery();
                    }
                }
                
                MessageBox.Show("Grup başarıyla eklendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadGroups();
                BtnClear_Click(null, null);
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (_selectedGroupId == 0)
            {
                MessageBox.Show("Lütfen güncellenecek bir grup seçin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtGroupName.Text))
            {
                MessageBox.Show("Grup adı gereklidir!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    var sql = @"UPDATE AccessGroups 
                                SET Name = @Name, Description = @Description, IsActive = @IsActive, UpdatedDate = GETDATE() 
                                WHERE Id = @Id";
                    
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", _selectedGroupId);
                        cmd.Parameters.AddWithValue("@Name", txtGroupName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Description", txtGroupDescription.Text?.Trim() ?? "");
                        cmd.Parameters.AddWithValue("@IsActive", chkActive.Checked);
                        cmd.ExecuteNonQuery();
                    }
                }
                
                MessageBox.Show("Grup başarıyla güncellendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadGroups();
                BtnClear_Click(null, null);
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedGroupId == 0)
            {
                MessageBox.Show("Lütfen silinecek bir grup seçin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"'{txtGroupName.Text}' grubunu silmek istediğinizden emin misiniz?",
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
                        var sql = "DELETE FROM AccessGroups WHERE Id = @Id";
                        
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Id", _selectedGroupId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    
                    MessageBox.Show("Grup başarıyla silindi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadGroups();
                    BtnClear_Click(null, null);
                }
                catch (SqlException ex)
                {
                    if (ex.Number == 547) // Foreign key constraint
                    {
                        MessageBox.Show("Bu grup kullanımda olduğu için silinemez. Önce bağlı araçları kaldırın.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            _selectedGroupId = 0;
            txtGroupName.Clear();
            txtGroupDescription.Clear();
            chkActive.Checked = true;
            groupListView.SelectedItems.Clear();
            btnAdd.Enabled = true;
            btnUpdate.Enabled = false;
            btnDelete.Enabled = false;
        }

        private void LoadGroups()
        {
            groupListView.Items.Clear();
            
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    var sql = "SELECT Id, Name, ISNULL(Description, '') as Description, IsActive FROM AccessGroups ORDER BY Name";
                    
                    using (var cmd = new SqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var item = new ListViewItem(reader["Id"].ToString());
                            item.SubItems.Add(reader["Name"].ToString());
                            item.SubItems.Add(reader["Description"].ToString());
                            item.SubItems.Add(Convert.ToBoolean(reader["IsActive"]) ? "Aktif" : "Pasif");
                            
                            if (!Convert.ToBoolean(reader["IsActive"]))
                            {
                                item.ForeColor = Color.Gray;
                            }
                            
                            groupListView.Items.Add(item);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccessGroupForm.LoadGroups] SQL Error: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AccessGroupForm.LoadGroups] Error: {ex.Message}");
            }
        }
    }
}
