using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows.Forms;
using AlphaPTS.Data;

namespace AlphaPTS.UI.Forms
{
    public partial class SelectPlateDialog : Form
    {
        private DatabaseHelper _db;
        public PlateInfo SelectedPlate { get; private set; }

        public SelectPlateDialog()
        {
            InitializeComponent();
            _db = new DatabaseHelper();
        }

        private void SelectPlateDialog_Load(object sender, EventArgs e)
        {
            LoadPlates();
        }

        private void LoadPlates()
        {
            try
            {
                dgvPlates.Rows.Clear();
                using (var conn = _db.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT ab.Plaka AS PlateNumber, ab.Adi AS OwnerName, ab.Soyadi AS OwnerSurname, 
                               ISNULL(ab.Blok, '') AS BlockName, 
                               ISNULL(ab.Daire, '') AS ApartmentNumber
                        FROM TabloAbone ab
                        WHERE ab.Aktif = 1 
                        ORDER BY ab.Adi, ab.Soyadi";
                    
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string rawPlate = reader.IsDBNull(0) ? "" : reader.GetString(0);
                                // Clean plate - remove emojis and special characters
                                string plate = System.Text.RegularExpressions.Regex.Replace(rawPlate, @"[^A-Z0-9\-]", "");
                                string ownerName = reader.IsDBNull(1) ? "" : reader.GetString(1);
                                string ownerSurname = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                string block = reader.IsDBNull(3) ? "" : reader.GetString(3);
                                string apartment = reader.IsDBNull(4) ? "" : reader.GetString(4);

                                dgvPlates.Rows.Add(plate, ownerName, ownerSurname, block, apartment);
                            }
                        }
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SelectPlateDialog.LoadPlates] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"İşlem hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SelectPlateDialog.LoadPlates] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Veri yükleme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[SelectPlateDialog.LoadPlates] Exception: {ex}");
            }
        }

        private void BtnAra_Click(object sender, EventArgs e)
        {
            FilterPlates();
        }

        private void TxtAra_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                FilterPlates();
                e.Handled = true;
            }
        }

        private void FilterPlates()
        {
            string searchText = txtAra.Text.ToLower();
            foreach (DataGridViewRow row in dgvPlates.Rows)
            {
                bool visible = false;
                foreach (DataGridViewCell cell in row.Cells)
                {
                    if (cell.Value != null && cell.Value.ToString().ToLower().Contains(searchText))
                    {
                        visible = true;
                        break;
                    }
                }
                row.Visible = visible;
            }
        }

        private void DgvPlates_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && !dgvPlates.Rows[e.RowIndex].IsNewRow)
            {
                SelectRow(e.RowIndex);
            }
        }

        private void SelectRow(int rowIndex)
        {
            var row = dgvPlates.Rows[rowIndex];
            string rawPlate = row.Cells[0].Value?.ToString() ?? "";
            // Clean plate - remove emojis and special characters
            string cleanPlate = System.Text.RegularExpressions.Regex.Replace(rawPlate, @"[^A-Z0-9\-]", "");
            
            SelectedPlate = new PlateInfo
            {
                Plate = cleanPlate,
                Name = row.Cells[1].Value?.ToString() ?? "",
                Surname = row.Cells[2].Value?.ToString() ?? "",
                Block = row.Cells[3].Value?.ToString() ?? "",
                Floor = row.Cells[4].Value?.ToString() ?? ""
            };
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }

    public class PlateInfo
    {
        public string Plate { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string Block { get; set; }
        public string Floor { get; set; }
    }
}
