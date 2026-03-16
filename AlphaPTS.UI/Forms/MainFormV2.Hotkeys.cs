using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AlphaPTS.Models;
using AlphaPTS.Services;
using AlphaPTS.UI.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        #region Hotkeys - Klavye Kısayolları

        private void MainFormV2_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode >= Keys.F1 && e.KeyCode <= Keys.F12)
            {
                string pressedKey = e.KeyCode.ToString();
                _logger?.Debug($"[F TUŞU] {pressedKey} basıldı");
                
                var cameras = _cameraRepository.GetActive();
                _logger?.Debug($"[F TUŞU] Aktif kamera sayısı: {cameras.Count}");
                
                foreach (var cam in cameras)
                {
                    _logger?.Debug($"[F TUŞU] Kamera: {cam.Name}, HotKey: '{cam.HotKey}'");
                }
                
                var camera = cameras.FirstOrDefault(c => c.HotKey == pressedKey);
                
                if (camera != null)
                {
                    _logger?.Debug($"[F TUŞU] ✓ Eşleşme bulundu - Camera: {camera.Name} (Channel: {camera.Channel}, HotKey: {camera.HotKey})");
                    TriggerCameraBarrier(camera);
                    e.Handled = true;
                }
                else
                {
                    _logger?.Debug($"[F TUŞU] ✗ Eşleşme bulunamadı - {pressedKey} tuşuna atanmış kamera yok");
                }
            }
        }

        private void TriggerCameraBarrier(Camera camera)
        {
            try
            {
                bool result = _multiCameraManager.ManualTriggerBarrier(camera.Channel);
                
                if (result)
                {
                    _logger?.Debug($"[F TUŞU TETIK] Camera: {camera.Name}, Channel: {camera.Channel}, HotKey: {camera.HotKey}");
                    FlashCameraPanel(camera.Id, Color.FromArgb(255, 152, 0));
                    
                    statusLabel.BackColor = Color.FromArgb(192, 57, 43);
                    statusLabel.ForeColor = Color.White;
                    statusLabel.Text = $"⚠️  MANUEL İŞLEM - Tetik Verildi ({camera.Name}) - 5sn sonra kapanacak";
                    
                    System.Threading.Tasks.Task.Delay(5500).ContinueWith(_ =>
                    {
                        if (!statusLabel.IsDisposed)
                        {
                            statusLabel.Invoke(new Action(() =>
                            {
                                statusLabel.BackColor = Color.FromArgb(39, 174, 96);
                                statusLabel.ForeColor = Color.White;
                                statusLabel.Text = "✅ Tetik Kapandı - Normal Çalışma Moduna Dönüldü";
                                
                                System.Threading.Tasks.Task.Delay(2000).ContinueWith(__ =>
                                {
                                    if (!statusLabel.IsDisposed)
                                    {
                                        statusLabel.Invoke(new Action(() =>
                                        {
                                            statusLabel.BackColor = Color.FromArgb(44, 62, 80);
                                            statusLabel.ForeColor = Color.White;
                                            statusLabel.Text = "Normal Çalışma";
                                        }));
                                    }
                                });
                            }));
                        }
                    });
                }
                else
                {
                    _logger?.Warning($"[F TUŞU TETIK BAŞARISIZ] Camera: {camera.Name}, Channel: {camera.Channel}");
                    statusLabel.BackColor = Color.FromArgb(192, 57, 43);
                    statusLabel.ForeColor = Color.White;
                    statusLabel.Text = "❌ Tetik Başarısız - Kameraya Bağlantı Kurulamadı";
                }
            }
            catch (NullReferenceException ex)
            {
                _logger?.Error($"[F TUŞU TETIK HATA] NullReference: {ex.Message}");
                statusLabel.BackColor = Color.FromArgb(192, 57, 43);
                statusLabel.ForeColor = Color.White;
                statusLabel.Text = "❌ Hata: Kamera bulunamadı";
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                _logger?.Error($"[F TUŞU TETIK HATA] SqlException: {ex.Message}");
                statusLabel.BackColor = Color.FromArgb(192, 57, 43);
                statusLabel.ForeColor = Color.White;
                statusLabel.Text = $"❌ Veritabanı hatası: {ex.Message}";
            }
            catch (System.IO.IOException ex)
            {
                _logger?.Error($"[F TUŞU TETIK HATA] IOException: {ex.Message}");
                statusLabel.BackColor = Color.FromArgb(192, 57, 43);
                statusLabel.ForeColor = Color.White;
                statusLabel.Text = $"❌ IO hatası: {ex.Message}";
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[F TUŞU TETIK HATA] ObjectDisposed: {ex.Message}");
                statusLabel.BackColor = Color.FromArgb(192, 57, 43);
                statusLabel.ForeColor = Color.White;
                statusLabel.Text = "❌ Hata: Nesne disposed";
            }
            catch (Exception ex)
            {
                _logger?.Error($"[F TUŞU TETIK HATA] {ex.Message}");
                statusLabel.BackColor = Color.FromArgb(192, 57, 43);
                statusLabel.ForeColor = Color.White;
                statusLabel.Text = $"❌ Hata: {ex.Message}";
            }
        }

        private void FlashCameraPanel(int cameraId, Color flashColor)
        {
            if (cameraPlateLabels.ContainsKey(cameraId))
            {
                var label = cameraPlateLabels[cameraId];
                var originalColor = label.BackColor;
                
                label.BackColor = flashColor;
                
                System.Threading.Tasks.Task.Delay(500).ContinueWith(_ =>
                {
                    if (!label.IsDisposed)
                    {
                        label.Invoke(new Action(() =>
                        {
                            label.BackColor = originalColor;
                        }));
                    }
                });
            }
        }

        // ✨ F1 HOTKEY - Manuel Tetik
        private void HotkeyManager_OnF1Pressed(object sender, EventArgs e)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => HotkeyManager_OnF1Pressed(sender, e)));
                    return;
                }

                // Manuel tetik - ilk aktif kameraya tetik ver
                var cameras = _cameraRepository.GetAll().Where(c => c.IsActive).ToList();
                if (cameras.Count > 0)
                {
                    bool result = _multiCameraManager.ManualTriggerBarrier(cameras[0].Channel);
                    FlashCameraPanel(cameras[0].Id, Color.FromArgb(255, 152, 0));
                    _logger?.Info($"[F1 HOTKEY] Manual Trigger - Camera: {cameras[0].Name}");
                    
                    // ✅ Status bar - Manuel İşlem mesajı (5sn)
                    statusLabel.ForeColor = Color.FromArgb(192, 57, 43);  // Kırmızı
                    statusLabel.Text = "⚠️ Manuel İşlem 5 sn Tetik verildi...";

                    // 5sn sonra normale dön
                    System.Threading.Tasks.Task.Delay(5000).ContinueWith(_ =>
                    {
                        if (!statusLabel.IsDisposed)
                        {
                            statusLabel.Invoke(new Action(() =>
                            {
                                // Eğer acil durum aktifse o mesajı göster
                                if (isEmergencyModeActive)
                                {
                                    statusLabel.ForeColor = Color.FromArgb(192, 57, 43);  // Kırmızı
                                    statusLabel.Text = "🚨 Acil Durum Aktif Bariyerler açıldı";
                                }
                                else
                                {
                                    // Değilse boş (temiz)
                                    statusLabel.ForeColor = Color.FromArgb(64, 64, 64);
                                    statusLabel.Text = "";
                                }
                            }));
                        }
                    });
                }
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[F1 HOTKEY ERROR] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[F1 HOTKEY ERROR] InvalidOperation: {ex.Message}");
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                _logger?.Error($"[F1 HOTKEY ERROR] SqlException: {ex.Message}");
            }
            catch (System.IO.IOException ex)
            {
                _logger?.Error($"[F1 HOTKEY ERROR] IOException: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[F1 HOTKEY ERROR] {ex.Message}");
            }
        }

        private void HotkeyManager_OnCameraTrigger(object sender, CameraHotkeyEventArgs e)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => HotkeyManager_OnCameraTrigger(sender, e)));
                    return;
                }

                // F3-F12 (ve Shift+F tuşları) - Kanal bazında tetik
                var camera = _cameraRepository.GetAll().FirstOrDefault(c => c.Channel == e.CameraChannel);
                
                if (camera != null)
                {
                    _multiCameraManager.ManualTriggerBarrier(camera.Channel);
                    FlashCameraPanel(camera.Id, Color.FromArgb(255, 152, 0));
                    _logger?.Info($"[HOTKEY] Manual Trigger - Key: {e.Key}, Camera: {camera.Name}");
                }
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[HOTKEY ERROR] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[HOTKEY ERROR] InvalidOperation: {ex.Message}");
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                _logger?.Error($"[HOTKEY ERROR] SqlException: {ex.Message}");
            }
            catch (System.IO.IOException ex)
            {
                _logger?.Error($"[HOTKEY ERROR] IOException: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[HOTKEY ERROR] {ex.Message}");
            }
        }

        #endregion
    }
}
