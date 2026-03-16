using System;
using System.Windows.Forms;
using System.Drawing;

namespace AlphaPTS.UI.Forms
{
    /// <summary>
    /// ✅ Araç Fotoğrafı Viewer (Basit)
    /// - Fotoğraf mavi şerit dahil tam ekranda gösterilir
    /// - Aspect ratio korunur
    /// - ESC ile kapatılır
    /// </summary>
    public class VehicleImageViewerForm : Form
    {
        private Image _vehicleImage;
        private PictureBox _picturebox;
        private Label _infoLabel;

        public VehicleImageViewerForm(Image vehicleImage)
        {
            _vehicleImage = vehicleImage;
            InitializeVehicleViewerForm();
        }

        private void InitializeVehicleViewerForm()
        {
            // ✅ Form boyutu: Resim boyutuna tam otur, başlık 40px + resim
            int formWidth = 937;
            int formHeight = 516 + 40;  // 516 (fotoğraf) + 40 (başlık)
            
            // Form ayarları
            this.Text = "Araç Fotoğrafı";
            this.Icon = SystemIcons.Application;
            this.Size = new Size(formWidth, formHeight);
            this.StartPosition = FormStartPosition.CenterParent;
            this.KeyPreview = true;
            this.BackColor = Color.Black;

            // Info Label
            _infoLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = Color.White,  // ✅ Beyaz arka plan
                ForeColor = Color.Black,  // ✅ Siyah yazı
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Text = "Araç Fotoğrafı | ESC: Kapat"
            };

            // ✅ PictureBox: Fotoğrafı göster (sağdan soldan boşluk yok)
            _picturebox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                SizeMode = PictureBoxSizeMode.StretchImage, // ✅ Tam dol, boşluk kalmaz
                Image = _vehicleImage,
                Cursor = Cursors.Hand
            };

             // ✅ Keyboard shortcuts
             this.KeyDown += (s, e) =>
             {
                 if (e.KeyCode == Keys.Escape)
                 {
                     this.Close();
                     e.Handled = true;
                 }
             };

             this.Controls.Add(_picturebox);
             this.Controls.Add(_infoLabel);
             _infoLabel.BringToFront();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _picturebox?.Image?.Dispose();
                _infoLabel?.Dispose();
                _picturebox?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
