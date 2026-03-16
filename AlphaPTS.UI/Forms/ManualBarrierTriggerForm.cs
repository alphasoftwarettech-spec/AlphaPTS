using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AlphaPTS.Core.Models;
using AlphaPTS.Core.Repositories;
using DahuaLPRSystem.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class ManualBarrierTriggerForm : Form
    {
        private readonly MultiCameraManager _cameraManager;
        private readonly CameraRepository _cameraRepository;
        private List<Camera> _cameras;

        public ManualBarrierTriggerForm(MultiCameraManager cameraManager, CameraRepository cameraRepository)
        {
            InitializeComponent();
            _cameraManager = cameraManager;
            _cameraRepository = cameraRepository;
            _cameras = new List<Camera>();
            
            ApplyTheme();
            LoadCameras();
        }

        private void InitializeComponent()
        {
            this.Text = "Manuel Bariyer Tetikleme";
            this.Size = new Size(500, 400);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 10);

            // Başlık Label
            var lblTitle = new Label
            {
                Text = "Bariyer Tetikleme Sistemi",
                Location = new Point(15, 15),
                Size = new Size(450, 30),
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White
            };
            this.Controls.Add(lblTitle);

            // Kamera Listesi Label
            var lblCameras = new Label
            {
                Text = "Kameralar:",
                Location = new Point(15, 55),
                Size = new Size(100, 25),
                Font = new Font("Segoe UI", 10)
            };
            this.Controls.Add(lblCameras);

            // Kamera ListBox
            CameraListBox = new ListBox
            {
                Location = new Point(15, 85),
                Size = new Size(450, 150),
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10),
                SelectionMode = SelectionMode.One
            };
            this.Controls.Add(CameraListBox);

            // Status Label
            StatusLabel = new Label
            {
                Text = "Hazır",
                Location = new Point(15, 245),
                Size = new Size(450, 50),
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.LimeGreen,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(30, 30, 30),
                Padding = new Padding(5)
            };
            this.Controls.Add(StatusLabel);

            // Tetikle Butonu
            var btnTrigger = new Button
            {
                Text = "TETİKLE",
                Location = new Point(15, 305),
                Size = new Size(215, 45),
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnTrigger.Click += BtnTrigger_Click;
            this.Controls.Add(btnTrigger);

            // Kapat Butonu
            var btnClose = new Button
            {
                Text = "Kapat",
                Location = new Point(250, 305),
                Size = new Size(215, 45),
                BackColor = Color.FromArgb(64, 64, 64),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnClose.Click += (s, e) => this.Close();
            this.Controls.Add(btnClose);
        }

        private void ApplyTheme()
        {
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.ForeColor = Color.White;
        }

        private void LoadCameras()
        {
            try
            {
                _cameras = _cameraRepository.GetAll().Where(c => c.IsActive).ToList();
                CameraListBox.Items.Clear();

                foreach (var camera in _cameras)
                {
                    var displayText = $"[{camera.Channel}] {camera.Name} - {camera.Location}";
                    CameraListBox.Items.Add(displayText);
                }

                if (_cameras.Count > 0)
                {
                    CameraListBox.SelectedIndex = 0;
                    UpdateStatus($"{_cameras.Count} aktif kamera yüklendi", Color.LimeGreen);
                }
                else
                {
                    UpdateStatus("Aktif kamera bulunamadı", Color.Orange);
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                UpdateStatus($"Veritabanı Hatası: {ex.Message}", Color.Red);
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatus($"İşlem Hatası: {ex.Message}", Color.Red);
            }
            catch (Exception ex)
            {
                UpdateStatus($"Hata: {ex.Message}", Color.Red);
            }
        }

        private void BtnTrigger_Click(object sender, EventArgs e)
        {
            if (CameraListBox.SelectedIndex < 0)
            {
                UpdateStatus("Lütfen bir kamera seçiniz", Color.Orange);
                return;
            }

            try
            {
                var selectedCamera = _cameras[CameraListBox.SelectedIndex];
                UpdateStatus($"Tetik gönderiliyor: {selectedCamera.Name} (Channel:{selectedCamera.Channel})", Color.Yellow);
                Application.DoEvents();

                var success = _cameraManager.ManualTriggerBarrier(selectedCamera.Channel);

                if (success)
                {
                    UpdateStatus($"✓ Tetik başarılı: {selectedCamera.Name} - Channel:{selectedCamera.Channel}", Color.LimeGreen);
                }
                else
                {
                    UpdateStatus($"✗ Tetik başarısız: {selectedCamera.Name}", Color.Red);
                }
            }
            catch (System.IO.IOException ex)
            {
                UpdateStatus($"IO Hatası: {ex.Message}", Color.Red);
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatus($"İşlem Hatası: {ex.Message}", Color.Red);
            }
            catch (IndexOutOfRangeException ex)
            {
                UpdateStatus($"Kamera Seçme Hatası: {ex.Message}", Color.Red);
            }
            catch (Exception ex)
            {
                UpdateStatus($"Hata: {ex.Message}", Color.Red);
            }
        }

        private void UpdateStatus(string message, Color color)
        {
            StatusLabel.Text = $"[{DateTime.Now:HH:mm:ss}] {message}";
            StatusLabel.ForeColor = color;
        }

        private ListBox CameraListBox { get; set; }
        private Label StatusLabel { get; set; }
    }
}

