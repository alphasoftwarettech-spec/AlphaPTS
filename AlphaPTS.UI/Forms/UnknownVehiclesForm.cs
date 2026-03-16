using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Models;
using AlphaPTS.UI.Services;

namespace AlphaPTS.UI.Forms
{
    public class UnknownVehiclesForm : Form
    {
        private DataGridView dgvUnknownVehicles;
        private PictureBox pictureBoxVehicle;
        private PictureBox pictureBoxPlate;
        private Button btnRefresh;
        private Button btnApprove;
        private Button btnReject;
        private Button btnDelete;
        private Button btnAddToSystem;
        private Label labelTitle;
        private Label labelStats;
        private Panel imagePanel;
        private TableLayoutPanel mainLayout;

        private readonly IUnknownVehicleRepository _repository;
        private List<UnknownVehicle> _unknownVehicles;

        public UnknownVehiclesForm(IUnknownVehicleRepository repository)
        {
            _repository = repository;
            InitializeComponents();
            LoadData();
            
            // ✅ Form açıldıktan sonra default image seç
            this.Shown += (s, e) =>
            {
                if (dgvUnknownVehicles.Rows.Count > 0)
                {
                    dgvUnknownVehicles.ClearSelection();
                    dgvUnknownVehicles.Rows[0].Selected = true;
                }
            };
        }

        private void InitializeComponents()
        {
            this.Text = "Tanımsız Araçlar Raporu";
            this.Size = new Size(1400, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = ColorScheme.Background;

            mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(10)
            };

            // ✅ Layout: List 30%, Video 70%
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));

            var headerPanel = CreateHeaderPanel();
            mainLayout.Controls.Add(headerPanel, 0, 0);
            mainLayout.SetColumnSpan(headerPanel, 2);

            dgvUnknownVehicles = CreateDataGridView();
            mainLayout.Controls.Add(dgvUnknownVehicles, 0, 1);

            imagePanel = CreateImagePanel();
            mainLayout.Controls.Add(imagePanel, 1, 1);

            var buttonPanel = CreateButtonPanel();
            mainLayout.Controls.Add(buttonPanel, 0, 2);
            mainLayout.SetColumnSpan(buttonPanel, 2);

            this.Controls.Add(mainLayout);
        }

        private Panel CreateHeaderPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ColorScheme.Primary,
                Padding = new Padding(15, 10, 15, 10)
            };

            labelTitle = new Label
            {
                Text = "📋 TANIMLI OLMAYAN ARAÇLAR",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Left,
                AutoSize = true
            };

            labelStats = new Label
            {
                Text = "Toplam: 0",
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.White,
                Dock = DockStyle.Right,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight
            };

            panel.Controls.Add(labelStats);
            panel.Controls.Add(labelTitle);

            return panel;
        }

        private DataGridView CreateDataGridView()
        {
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = ColorScheme.Background,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = ColorScheme.CardBackground,
                    ForeColor = ColorScheme.TextPrimary,
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    Alignment = DataGridViewContentAlignment.MiddleLeft,
                    Padding = new Padding(5)
                },
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Color.White,
                    ForeColor = ColorScheme.TextPrimary,
                    Font = new Font("Segoe UI", 9F),
                    SelectionBackColor = ColorScheme.Primary,
                    SelectionForeColor = Color.White,
                    Padding = new Padding(5)
                },
                RowTemplate = { Height = 35 }
            };

            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "PlateNumber",
                HeaderText = "Plaka No",
                Width = 120,
                DefaultCellStyle = new DataGridViewCellStyle { Font = new Font("Segoe UI", 10F, FontStyle.Bold) }
            });

            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "FirstSeenTime",
                HeaderText = "İlk Görülme",
                Width = 150,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy HH:mm" }
            });

            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "LastSeenTime",
                HeaderText = "Son Görülme",
                Width = 150,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy HH:mm" }
            });

            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "SeenCount",
                HeaderText = "Görülme Sayısı",
                Width = 100,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });

            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "VehicleColor",
                HeaderText = "Renk",
                Width = 100
            });

            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "VehicleType",
                HeaderText = "Araç Tipi",
                Width = 100
            });

            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "CameraChannel",
                HeaderText = "Kamera",
                Width = 80,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });

            var statusColumn = new DataGridViewTextBoxColumn
            {
                HeaderText = "Durum",
                Width = 120,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };
            dgv.Columns.Add(statusColumn);

            // Hidden columns for image paths
            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "VehicleImagePath",
                Name = "VehicleImagePath",
                Visible = false
            });

            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "PlateImagePath",
                Name = "PlateImagePath",
                Visible = false
            });

            dgv.SelectionChanged += DgvUnknownVehicles_SelectionChanged;

            return dgv;
        }

        private Panel CreateImagePanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                BackColor = ColorScheme.CardBackground
            };

            // ✅ Tek büyük resim paneli (Araç için)
            pictureBoxVehicle = new PictureBox
            {
                Name = "Araç Görüntüsü",
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Black,
                BorderStyle = BorderStyle.FixedSingle
            };

            // ✅ Mouse wheel zoom support
            pictureBoxVehicle.MouseWheel += (s, e) => 
            {
                PictureBox_MouseWheel(pictureBoxVehicle, e);
            };

            // Plaka resmi için dummy (uyumluluk için)
            pictureBoxPlate = new PictureBox { Visible = false };

            panel.Controls.Add(pictureBoxVehicle);

            return panel;
        }

        // ✅ Mouse wheel zoom handling - keeps Zoom mode
        private void PictureBox_MouseWheel(PictureBox pictureBox, MouseEventArgs e)
        {
            if (pictureBox.Image == null) return;

            // Toggle between Zoom (fit-to-panel) and normal view on wheel
            // Zoom in: Scale image virtually
            // Zoom out: Return to fit-to-panel
            
            const float zoomFactor = 1.15f;
            
            if (e.Delta > 0)  // Zoom in
            {
                // Switch to StretchImage mode for manual sizing
                if (pictureBox.SizeMode == PictureBoxSizeMode.Zoom)
                {
                    pictureBox.SizeMode = PictureBoxSizeMode.Normal;
                    // Calculate zoomed size
                    int newWidth = (int)(pictureBox.Width * zoomFactor);
                    int newHeight = (int)(pictureBox.Height * zoomFactor);
                    pictureBox.Size = new Size(newWidth, newHeight);
                }
                else if (pictureBox.SizeMode == PictureBoxSizeMode.Normal)
                {
                    int newWidth = (int)(pictureBox.Width * zoomFactor);
                    int newHeight = (int)(pictureBox.Height * zoomFactor);
                    pictureBox.Size = new Size(newWidth, newHeight);
                }
            }
            else  // Zoom out
            {
                if (pictureBox.SizeMode == PictureBoxSizeMode.Normal)
                {
                    int newWidth = (int)(pictureBox.Width / zoomFactor);
                    int newHeight = (int)(pictureBox.Height / zoomFactor);
                    
                    // Get parent to check minimum size
                    var parent = pictureBox.Parent;
                    if (parent != null && newWidth > 100 && newHeight > 100)
                    {
                        pictureBox.Size = new Size(newWidth, newHeight);
                    }
                    else
                    {
                        // Return to Zoom fit mode
                        pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                        pictureBox.Dock = DockStyle.Fill;
                    }
                }
            }
        }

        private Panel CreateButtonPanel()
        {
            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10),
                BackColor = ColorScheme.CardBackground
            };

            btnRefresh = CreateButton("🔄 Yenile", ColorScheme.Primary);
            btnRefresh.Click += BtnRefresh_Click;

            btnApprove = CreateButton("✅ Onayla", ColorScheme.Success);
            btnApprove.Click += BtnApprove_Click;

            btnReject = CreateButton("❌ Reddet", ColorScheme.Danger);
            btnReject.Click += BtnReject_Click;

            btnAddToSystem = CreateButton("➕ Sisteme Ekle", ColorScheme.Info);
            btnAddToSystem.Click += BtnAddToSystem_Click;

            btnDelete = CreateButton("🗑️ Sil", ColorScheme.Secondary);
            btnDelete.Click += BtnDelete_Click;

            panel.Controls.Add(btnRefresh);
            panel.Controls.Add(btnApprove);
            panel.Controls.Add(btnReject);
            panel.Controls.Add(btnAddToSystem);
            panel.Controls.Add(btnDelete);

            return panel;
        }

        private Button CreateButton(string text, Color backColor)
        {
            return new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Size = new Size(140, 40),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(5)
            };
        }

        private void LoadData()
        {
            try
            {
                _unknownVehicles = _repository.GetAll();

                var bindingList = _unknownVehicles.Select(v => new
                {
                    v.Id,
                    v.PlateNumber,
                    FirstSeenTime = v.FirstSeenDate,
                    LastSeenTime = v.LastSeenDate,
                    SeenCount = v.OccurrenceCount,
                    v.VehicleColor,
                    v.VehicleType,
                    CameraChannel = v.CameraChannel,
                    Status = v.IsApproved ? "✅ Onaylı" : "⏳ Beklemede",
                    v.VehicleImagePath,
                    v.PlateImagePath
                }).ToList();

                dgvUnknownVehicles.DataSource = bindingList;
                labelStats.Text = $"Toplam: {_unknownVehicles.Count} | Bekleyen: {_unknownVehicles.Count(v => !v.IsApproved)}";
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Veri yüklenirken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvUnknownVehicles_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvUnknownVehicles.SelectedRows.Count > 0)
            {
                try
                {
                    var row = dgvUnknownVehicles.SelectedRows[0];
                    string vehicleImagePath = null;
                    string plateImagePath = null;

                    // Try to get from DataGridView cells first
                    if (row.Cells.Cast<DataGridViewCell>().Any(c => c.OwningColumn?.Name == "VehicleImagePath"))
                        vehicleImagePath = row.Cells["VehicleImagePath"].Value?.ToString();
                    if (row.Cells.Cast<DataGridViewCell>().Any(c => c.OwningColumn?.Name == "PlateImagePath"))
                        plateImagePath = row.Cells["PlateImagePath"].Value?.ToString();

                    // Fallback: get from the underlying list by Id
                    if (string.IsNullOrEmpty(vehicleImagePath) && string.IsNullOrEmpty(plateImagePath))
                    {
                        var idCell = row.Cells["Id"];
                        if (idCell?.Value != null && _unknownVehicles != null)
                        {
                            var id = Convert.ToInt64(idCell.Value);
                            var vehicle = _unknownVehicles.FirstOrDefault(v => v.Id == id);
                            if (vehicle != null)
                            {
                                vehicleImagePath = vehicle.VehicleImagePath;
                                plateImagePath = vehicle.PlateImagePath;
                            }
                        }
                    }

                    LoadImage(pictureBoxVehicle, vehicleImagePath);
                    LoadImage(pictureBoxPlate, plateImagePath);
                }
                catch (InvalidOperationException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[UNKNOWN_SELECTION] Invalid operation: {ex.Message}");
                    pictureBoxVehicle.Image = null;
                    pictureBoxPlate.Image = null;
                }
                catch (IndexOutOfRangeException ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[UNKNOWN_SELECTION] Index error: {ex.Message}");
                    pictureBoxVehicle.Image = null;
                    pictureBoxPlate.Image = null;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[UNKNOWN_SELECTION] Error: {ex.Message}");
                    pictureBoxVehicle.Image = null;
                    pictureBoxPlate.Image = null;
                }
            }
        }

        private void LoadImage(PictureBox pictureBox, string imagePath)
        {
            pictureBox.Image?.Dispose();
            pictureBox.SizeMode = PictureBoxSizeMode.Zoom;  // Reset to fit-to-panel
            pictureBox.Dock = DockStyle.Fill;

            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                // Load image asynchronously to avoid UI blocking
                _ = ImageLoadingService.LoadImageAsync(pictureBox, imagePath, ex =>
                {
                    System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.LoadImage] Error: {ex.Message}");
                });
            }
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            LoadData();
        }

        private void BtnApprove_Click(object sender, EventArgs e)
        {
            if (dgvUnknownVehicles.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen bir araç seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var id = Convert.ToInt64(dgvUnknownVehicles.SelectedRows[0].Cells["Id"].Value);
                _repository.Approve(id, Environment.UserName);
                LoadData();
                MessageBox.Show("Araç onaylandı.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnApprove] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"İşlem hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnApprove] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Araç onaylanırken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnApprove] Exception: {ex}");
            }
        }

        private void BtnReject_Click(object sender, EventArgs e)
        {
            if (dgvUnknownVehicles.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen bir araç seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var id = Convert.ToInt64(dgvUnknownVehicles.SelectedRows[0].Cells["Id"].Value);
                _repository.Reject(id, "Kullanıcı tarafından reddedildi");
                LoadData();
                MessageBox.Show("Araç reddedildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnReject] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"İşlem hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnReject] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Araç reddedilirken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnReject] Exception: {ex}");
            }
        }

        private void BtnAddToSystem_Click(object sender, EventArgs e)
        {
            if (dgvUnknownVehicles.SelectedRows.Count == 0) return;

            var plateNumber = dgvUnknownVehicles.SelectedRows[0].Cells["PlateNumber"].Value.ToString();
            MessageBox.Show($"Plaka '{plateNumber}' sisteme ekleniyor. Bu özellik PlateManagementForm ile entegre edilecek.", 
                "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvUnknownVehicles.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen bir araç seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Seçili kaydı silmek istediğinizden emin misiniz?", "Onay", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    var id = Convert.ToInt64(dgvUnknownVehicles.SelectedRows[0].Cells["Id"].Value);
                    _repository.Delete(id);
                    LoadData();
                    MessageBox.Show("Araç silindi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (System.Data.SqlClient.SqlException sqlEx)
                {
                    MessageBox.Show($"Veritabanı hatası: {sqlEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnDelete] SQL Error: {sqlEx}");
                }
                catch (InvalidOperationException opEx)
                {
                    MessageBox.Show($"İşlem hatası: {opEx.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnDelete] InvalidOp: {opEx}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Araç silinirken hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    System.Diagnostics.Debug.WriteLine($"[UnknownVehiclesForm.BtnDelete] Exception: {ex}");
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                pictureBoxVehicle?.Image?.Dispose();
                pictureBoxPlate?.Image?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

