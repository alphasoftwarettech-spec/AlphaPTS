using System;
using System.Windows.Forms;
using System.Drawing;
using AlphaPTS.Data;
using AlphaPTS.Models;

namespace AlphaPTS.UI.Forms
{
    /// <summary>
    /// ✅ Tam Ekran Kamera Görüntüsü
    /// - Double-click ile açılır
    /// - Border/Menü/Panel yok
    /// - En-boy oranı korunur
    /// - ESC veya Double-click ile çıkılır
    /// - SDK kameraları (Dahua): Parent panel screenshot ile destek
    /// </summary>
    public class FullscreenCameraForm : Form
    {
        private int _cameraId;
        private string _cameraName;
        private string _cameraIp;
        private PictureBox _streamPicture; // Orijinal stream PictureBox
        private Control _parentPanel;     // ✅ Parent panel (SDK kameraları için)
        private PictureBox _fullscreenPictureBox;
        private System.Windows.Forms.Timer _updateTimer; // ✅ Live image güncelleme
        private dynamic _multiCameraManager; // ✅ SDK kamerası kontrol için (dynamic - reflection'ı önle)
        private DatabaseHelper _databaseHelper; // ✅ CameraRepository için gerekli

        public FullscreenCameraForm(int cameraId, string cameraName, string cameraIp, PictureBox streamPicture, DatabaseHelper databaseHelper = null)
        {
            _cameraId = cameraId;
            _cameraName = cameraName;
            _cameraIp = cameraIp;
            _streamPicture = streamPicture;
            _parentPanel = streamPicture?.Parent; // ✅ Parent panel'i al (SDK rendering için)
            _databaseHelper = databaseHelper ?? new DatabaseHelper();

            // ✅ MultiCameraManager instance al (MainFormV2'den geçilecek, şimdilik null check)
            _multiCameraManager = null;

            InitializeFullscreenForm();
        }

        // ✅ MultiCameraManager'ı set et (MainFormV2'den çağrılacak)
        public void SetMultiCameraManager(dynamic manager)
        {
            _multiCameraManager = manager;
        }

        private void InitializeFullscreenForm()
        {
            // ✅ Gerçek tam ekran: Border yok, Menü yok
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Color.Black;
            this.StartPosition = FormStartPosition.Manual;
            this.Location = Screen.PrimaryScreen.Bounds.Location;
            this.Size = Screen.PrimaryScreen.Bounds.Size;
            this.TopMost = true;

            // ✅ RTSP kameraları için managed image PictureBox kullan
            _fullscreenPictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = _streamPicture.Image
            };

            _fullscreenPictureBox.DoubleClick += (s, e) => this.Close();
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    this.Close();
                    e.Handled = true;
                }
            };

            this.Controls.Add(_fullscreenPictureBox);

            // ✅ Form tam render olduktan sonra SDK stream'i redirect et
            this.Shown += (s, e) =>
            {
                try
                {
                    var cameraRepository = new CameraRepository(_databaseHelper);
                    var camera = cameraRepository.GetById(_cameraId);

                    if (camera != null && !camera.Brand?.Equals("RssCamera", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        // ✅ Dahua (SDK) kameraları: SDK handle'ına fullscreen PictureBox'u redirect et
                        if (_multiCameraManager != null)
                        {
                            // SDK'ya fullscreen PictureBox handle'ını ver
                            bool redirectResult = _multiCameraManager.StartCameraLiveView(_cameraId, _fullscreenPictureBox.Handle);
                        }
                    }
                    else
                    {
                        // ✅ RTSP kameraları: Timer ile image güncelleme
                        _updateTimer = new System.Windows.Forms.Timer();
                        _updateTimer.Interval = 33;
                        _updateTimer.Tick += (s2, e2) =>
                        {
                            try
                            {
                                if (_streamPicture?.Image != null)
                                {
                                    _fullscreenPictureBox.Image = _streamPicture.Image;
                                }
                            }
                            catch (ObjectDisposedException ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"[FULLSCREEN_UPDATE] Control disposed: {ex.Message}");
                            }
                            catch (InvalidOperationException ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"[FULLSCREEN_UPDATE] Invalid operation: {ex.Message}");
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"[FULLSCREEN_UPDATE] Error: {ex.Message}");
                            }
                        };
                        _updateTimer.Start();
                    }
                }
                catch (Exception ex)
                {
                    // Log error via ILogger
                }
            };
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                // ✅ Timer'ı durdur
                _updateTimer?.Stop();
                _updateTimer?.Dispose();
                
                // ✅ Dahua kameraları: Normal grid'deki handle'a stream'i geri yönlendir
                var cameraRepository = new CameraRepository(_databaseHelper);
                var camera = cameraRepository.GetById(_cameraId);
                
                if (camera != null && !camera.Brand?.Equals("RssCamera", StringComparison.OrdinalIgnoreCase) == true)
                {
                    if (_multiCameraManager != null && _streamPicture != null)
                    {
                        // ✅ Normal grid'deki original PictureBox handle'ına geri yönlendir
                        bool restoreResult = _multiCameraManager.StartCameraLiveView(_cameraId, _streamPicture.Handle);
                    }
                }
            }
            catch (ObjectDisposedException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[FULLSCREEN_CLOSE] Control disposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[FULLSCREEN_CLOSE] Invalid operation: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[FULLSCREEN_CLOSE] Error: {ex.Message}");
            }
            finally
            {
                base.OnFormClosing(e);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _updateTimer?.Stop();
                _updateTimer?.Dispose();
                _fullscreenPictureBox?.Image?.Dispose();
                _fullscreenPictureBox?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
