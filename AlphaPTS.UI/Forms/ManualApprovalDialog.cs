using System;
using System.Drawing;
using System.Windows.Forms;
using AlphaPTS.Models;
using AlphaPTS.UI.Services;

namespace AlphaPTS.UI.Forms
{
    public class ManualApprovalDialog : Form
    {
        private PictureBox pictureBoxVehicle;
        private PictureBox pictureBoxPlate;
        private Label labelPlateNumber;
        private Label labelMessage;
        private Button btnApprove;
        private Button btnReject;
        private Button btnCancel;
        private TableLayoutPanel mainPanel;

        public bool Approved { get; private set; }
        public string PlateNumber { get; private set; }

        public ManualApprovalDialog(string plateNumber, string vehicleImagePath, string plateImagePath)
        {
            PlateNumber = plateNumber;
            InitializeComponents();
            LoadImages(vehicleImagePath, plateImagePath);
        }

        private void InitializeComponents()
        {
            this.Text = "Tanımsız Araç - Manuel Onay";
            this.Size = new Size(700, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = ColorScheme.Background;

            mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(20),
                BackColor = ColorScheme.Background
            };

            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));

            labelMessage = new Label
            {
                Text = "⚠️ SİSTEMDE TANIMLI OLMAYAN BİR ARAÇ TESPİT EDİLDİ",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = ColorScheme.Warning,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            mainPanel.Controls.Add(labelMessage, 0, 0);
            mainPanel.SetColumnSpan(labelMessage, 2);

            labelPlateNumber = new Label
            {
                Text = $"PLAKA: {PlateNumber}",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = ColorScheme.Primary,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            mainPanel.Controls.Add(labelPlateNumber, 0, 2);
            mainPanel.SetColumnSpan(labelPlateNumber, 2);

            var vehiclePanel = CreateImagePanel("Araç Görüntüsü");
            pictureBoxVehicle = vehiclePanel.Controls[1] as PictureBox;
            mainPanel.Controls.Add(vehiclePanel, 0, 1);

            var platePanel = CreateImagePanel("Plaka Görüntüsü");
            pictureBoxPlate = platePanel.Controls[1] as PictureBox;
            mainPanel.Controls.Add(platePanel, 1, 1);

            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(10)
            };

            btnCancel = CreateButton("İPTAL", ColorScheme.Secondary, DialogResult.Cancel);
            btnReject = CreateButton("REDDET", ColorScheme.Danger, DialogResult.No);
            btnApprove = CreateButton("BARİYER AÇ", ColorScheme.Success, DialogResult.OK);

            buttonPanel.Controls.Add(btnCancel);
            buttonPanel.Controls.Add(btnReject);
            buttonPanel.Controls.Add(btnApprove);

            mainPanel.Controls.Add(buttonPanel, 0, 3);
            mainPanel.SetColumnSpan(buttonPanel, 2);

            this.Controls.Add(mainPanel);
            this.AcceptButton = btnApprove;
            this.CancelButton = btnCancel;
        }

        private Panel CreateImagePanel(string title)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            var label = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ColorScheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 30,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = ColorScheme.CardBackground,
                BorderStyle = BorderStyle.FixedSingle
            };

            panel.Controls.Add(pictureBox);
            panel.Controls.Add(label);

            return panel;
        }

        private Button CreateButton(string text, Color backColor, DialogResult result)
        {
            var button = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Size = new Size(150, 40),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                DialogResult = result,
                Margin = new Padding(5)
            };

            button.FlatAppearance.BorderSize = 0;
            button.Click += Button_Click;

            return button;
        }

        private async void LoadImages(string vehicleImagePath, string plateImagePath)
        {
            try
            {
                if (pictureBoxVehicle != null)
                {
                    if (!string.IsNullOrEmpty(vehicleImagePath) && System.IO.File.Exists(vehicleImagePath))
                    {
                        await ImageLoadingService.LoadImageAsync(pictureBoxVehicle, vehicleImagePath);
                    }
                    else
                    {
                        pictureBoxVehicle.Image = CreatePlaceholderImage("Araç görüntüsü yok");
                    }
                }

                if (pictureBoxPlate != null)
                {
                    if (!string.IsNullOrEmpty(plateImagePath) && System.IO.File.Exists(plateImagePath))
                    {
                        await ImageLoadingService.LoadImageAsync(pictureBoxPlate, plateImagePath);
                    }
                    else
                    {
                        pictureBoxPlate.Image = CreatePlaceholderImage("Plaka görüntüsü yok");
                    }
                }
            }
            catch (System.IO.FileNotFoundException ex)
            {
                MessageBox.Show($"Görüntü dosyası bulunamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show($"Dosya okuma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"İşlem hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Görüntü yüklenemedi: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private Image CreatePlaceholderImage(string text)
        {
            var bitmap = new Bitmap(320, 240);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(ColorScheme.CardBackground);
                g.DrawString(text, new Font("Segoe UI", 12F), new SolidBrush(ColorScheme.TextSecondary), 
                    new RectangleF(0, 0, 320, 240), new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            }
            return bitmap;
        }

        private void Button_Click(object sender, EventArgs e)
        {
            var button = sender as Button;

            if (button == btnApprove)
            {
                Approved = true;
            }
            else if (button == btnReject)
            {
                Approved = false;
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
