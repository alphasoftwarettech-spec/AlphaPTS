using System;
using System.Drawing;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public class EditPlateDialog : Form
    {
        private readonly string _originalPlate;
        private readonly int _cameraChannel;

        private TextBox txtPlateNumber;
        private CheckBox chkOpenBarrier;
        private Button btnSave;
        private Button btnCancel;

        public string NewPlateNumber { get; private set; }
        public bool OpenBarrier { get; private set; }

        public EditPlateDialog(string currentPlate, int cameraChannel)
        {
            _originalPlate = currentPlate;
            _cameraChannel = cameraChannel;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Plakayı Düzenle";
            this.Size = new Size(400, 250);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.White;

            var font = new Font("Segoe UI", 11, FontStyle.Bold);

            // Başlık
            var lblTitle = new Label
            {
                Text = "✏️ Plaka Düzenleme",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 100, 180),
                Location = new Point(20, 15),
                AutoSize = true
            };

            // Kamera bilgisi
            var lblCamera = new Label
            {
                Text = $"Kamera: {_cameraChannel}",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.Gray,
                Location = new Point(20, 45),
                AutoSize = true
            };

            // Plaka Label
            var lblPlate = new Label
            {
                Text = "Plaka :",
                Font = font,
                Location = new Point(20, 80),
                AutoSize = true
            };

            // Plaka TextBox
            txtPlateNumber = new TextBox
            {
                Text = _originalPlate,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Location = new Point(100, 75),
                Size = new Size(250, 35),
                CharacterCasing = CharacterCasing.Upper
            };
            txtPlateNumber.SelectAll();

            // Kapı Aç CheckBox
            chkOpenBarrier = new CheckBox
            {
                Text = "Kapıyı Aç",
                Font = font,
                Location = new Point(100, 115),
                AutoSize = true,
                Checked = true
            };

            // Kaydet Butonu
            btnSave = new Button
            {
                Text = "✔  Kaydet ve Kapat",
                Font = font,
                Size = new Size(170, 45),
                Location = new Point(20, 155),
                BackColor = Color.FromArgb(76, 175, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            // İptal Butonu
            btnCancel = new Button
            {
                Text = "✖  İptal",
                Font = font,
                Size = new Size(170, 45),
                Location = new Point(200, 155),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            this.Controls.AddRange(new Control[] {
                lblTitle, lblCamera, lblPlate, txtPlateNumber, 
                chkOpenBarrier, btnSave, btnCancel
            });

            this.AcceptButton = btnSave;
            this.CancelButton = btnCancel;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            string newPlate = txtPlateNumber.Text.Trim().ToUpper().Replace(" ", "");

            if (string.IsNullOrEmpty(newPlate))
            {
                MessageBox.Show("Plaka numarası boş olamaz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (newPlate.Length < 5 || newPlate.Length > 12)
            {
                MessageBox.Show("Plaka numarası 5-12 karakter arasında olmalıdır!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            NewPlateNumber = newPlate;
            OpenBarrier = chkOpenBarrier.Checked;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
