using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using AlphaPTS.Models;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        #region Emergency Mode - Acil Durum

        private void BtnEmergencyToggle_Click(object sender, EventArgs e)
        {
            isEmergencyPanelVisible = !isEmergencyPanelVisible;
            
            if (isEmergencyPanelVisible)
            {
                btnEmergencyToggle.Text = "🚪 ACİL DURUM";
                btnEmergency.Visible = true;
            }
            else
            {
                btnEmergencyToggle.Text = "🚪 ACİL DURUM";
                btnEmergency.Visible = false;
            }
        }

        private void BtnEmergency_Click(object sender, EventArgs e)
        {
            if (!isEmergencyModeActive)
            {
                // Acil durumu başlat
                var result = MessageBox.Show(
                    "⚠️ ACİL DURUM MODU BAŞLATILACAK!\n\n" +
                    "Tüm bariyerler/kapılar açık kalacak.\n" +
                    "Devam etmek istiyor musunuz?",
                    "Acil Durum Onayı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.Yes)
                {
                    StartEmergencyMode();
                }
            }
            else
            {
                // Acil durumu durdur
                var result = MessageBox.Show(
                    "Acil durum modunu kapatmak istiyor musunuz?\n\n" +
                    "Bariyerler normal çalışmaya dönecek.",
                    "Acil Durum Kapat",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    StopEmergencyMode();
                }
            }
        }

        private void StartEmergencyMode()
        {
            isEmergencyModeActive = true;
            
            // Buton görünümünü değiştir
            btnEmergency.Text = "🛑 DURDUR";
            btnEmergency.BackColor = Color.FromArgb(39, 174, 96);
            btnEmergencyToggle.BackColor = Color.FromArgb(192, 57, 43);
            
            // Timer başlat - röleyi sürekli açık tutmak için sık sık tetik gönder
            emergencyTimer = new System.Windows.Forms.Timer();
            emergencyTimer.Interval = AppSettings.Instance.EmergencyModeInterval;
            emergencyTimer.Tick += EmergencyTimer_Tick;
            emergencyTimer.Start();
            
            // İlk tetik
            SendEmergencyTriggerToAllCameras();
            
            // Kamera panellerinin altına "ACİL DURUM AKTİF" uyarısı ekle
            foreach (var cameraId in cameraPlateLabels.Keys)
            {
                var label = cameraPlateLabels[cameraId];
                label.BackColor = Color.FromArgb(192, 57, 43);
                label.ForeColor = Color.White;
                label.Text = "🚨 ACİL DURUM AKTİF";
                label.Font = new Font("Consolas", 11, FontStyle.Bold);
            }
            
            _logger?.Debug($"[EMERGENCY] Acil durum modu BAŞLATILDI (Interval: {AppSettings.Instance.EmergencyModeInterval}ms)");
            
            statusLabel.ForeColor = Color.FromArgb(192, 57, 43);
            statusLabel.Text = "🚨 Acil Durum Aktif Bariyerler açıldı";
        }

        private void StopEmergencyMode()
        {
            isEmergencyModeActive = false;
            
            // Timer durdur
            if (emergencyTimer != null)
            {
                emergencyTimer.Stop();
                emergencyTimer.Dispose();
                emergencyTimer = null;
            }

            // Tüm röleleri kapat
            try
            {
                if (_multiCameraManager != null)
                {
                    var activeCameras = _multiCameraManager.GetConnectedCameras();
                    foreach (var cam in activeCameras)
                    {
                        try
                        {
                            _multiCameraManager.CloseBarrierEmergency(cam.Channel);
                            _logger?.Debug($"[EMERGENCY_STOP] Kamera {cam.Channel} - Röle KAPANDI");
                        }
                        catch (ObjectDisposedException ex)
                        {
                            _logger?.Error($"[EMERGENCY_STOP_ERROR] Kamera {cam.Channel} - ObjectDisposed: {ex.Message}");
                        }
                        catch (InvalidOperationException ex)
                        {
                            _logger?.Error($"[EMERGENCY_STOP_ERROR] Kamera {cam.Channel} - InvalidOperation: {ex.Message}");
                        }
                        catch (NullReferenceException ex)
                        {
                            _logger?.Error($"[EMERGENCY_STOP_ERROR] Kamera {cam.Channel} - NullReference: {ex.Message}");
                        }
                        catch (System.Data.SqlClient.SqlException ex)
                        {
                            _logger?.Error($"[EMERGENCY_STOP_ERROR] Kamera {cam.Channel} - SqlException: {ex.Message}");
                        }
                        catch (System.IO.IOException ex)
                        {
                            _logger?.Error($"[EMERGENCY_STOP_ERROR] Kamera {cam.Channel} - IOException: {ex.Message}");
                        }
                        catch (Exception ex)
                        {
                            _logger?.Error($"[EMERGENCY_STOP_ERROR] Kamera {cam.Channel}: {ex.Message}");
                        }
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY_STOP_CLEANUP_ERROR] SqlException: {ex.Message}");
            }
            catch (System.IO.IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY_STOP_CLEANUP_ERROR] IOException: {ex.Message}");
            }
            catch (ObjectDisposedException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY_STOP_CLEANUP_ERROR] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY_STOP_CLEANUP_ERROR] InvalidOperation: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EMERGENCY_STOP_CLEANUP_ERROR] {ex.Message}");
            }
            
            // Kamera panellerini normal state'e dön
            foreach (var cameraId in cameraPlateLabels.Keys)
            {
                var label = cameraPlateLabels[cameraId];
                label.BackColor = Color.FromArgb(241, 196, 15);
                label.ForeColor = Color.FromArgb(33, 37, 41);
                label.Text = "⏳ Bekleniyor...";
                label.Font = new Font("Consolas", 11, FontStyle.Bold);
            }
            
            // Buton görünümünü sıfırla
            btnEmergency.Text = "🚨 BAŞLAT";
            btnEmergency.BackColor = Color.FromArgb(192, 57, 43);
            btnEmergencyToggle.BackColor = Color.FromArgb(52, 73, 94);
            
            _logger?.Debug("[EMERGENCY] Acil durum modu DURDURULDU - Tüm röleleri kapalı");
            statusLabel.BackColor = Color.FromArgb(39, 174, 96);
            statusLabel.Text = "✅ Normal çalışma moduna dönüldü - Röleleri kapalı";
            statusLabel.ForeColor = Color.White;
        }

        private void EmergencyTimer_Tick(object sender, EventArgs e)
        {
            if (isEmergencyModeActive)
            {
                SendEmergencyTriggerToAllCameras();
            }
        }

        private void SendEmergencyTriggerToAllCameras()
        {
            try
            {
                if (_multiCameraManager == null) return;
                
                var activeCameras = _multiCameraManager.GetConnectedCameras();
                foreach (var cam in activeCameras)
                {
                    try
                    {
                        _multiCameraManager.KeepBarrierOpenEmergency(cam.Channel);
                        _logger?.Debug($"[EMERGENCY] Kamera {cam.Channel} - Röle AÇIK TUTULDU (Emergency Mode)");
                    }
                    catch (ObjectDisposedException ex)
                    {
                        _logger?.Error($"[EMERGENCY_ERROR] Kamera {cam.Channel} - ObjectDisposed: {ex.Message}");
                    }
                    catch (InvalidOperationException ex)
                    {
                        _logger?.Error($"[EMERGENCY_ERROR] Kamera {cam.Channel} - InvalidOperation: {ex.Message}");
                    }
                    catch (NullReferenceException ex)
                    {
                        _logger?.Error($"[EMERGENCY_ERROR] Kamera {cam.Channel} - NullReference: {ex.Message}");
                    }
                    catch (System.Data.SqlClient.SqlException ex)
                    {
                        _logger?.Error($"[EMERGENCY_ERROR] Kamera {cam.Channel} - SqlException: {ex.Message}");
                    }
                    catch (System.IO.IOException ex)
                    {
                        _logger?.Error($"[EMERGENCY_ERROR] Kamera {cam.Channel} - IOException: {ex.Message}");
                    }
                    catch (Exception ex)
                    {
                        _logger?.Error($"[EMERGENCY_ERROR] Kamera {cam.Channel}: {ex.Message}");
                    }
                }
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[EMERGENCY_ERROR] ObjectDisposed - Genel hata: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[EMERGENCY_ERROR] InvalidOperation - Genel hata: {ex.Message}");
            }
            catch (NullReferenceException ex)
            {
                _logger?.Error($"[EMERGENCY_ERROR] NullReference - Genel hata: {ex.Message}");
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                _logger?.Error($"[EMERGENCY_ERROR] SqlException - Genel hata: {ex.Message}");
            }
            catch (System.IO.IOException ex)
            {
                _logger?.Error($"[EMERGENCY_ERROR] IOException - Genel hata: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[EMERGENCY_ERROR] Genel hata: {ex.Message}");
            }
        }

        #endregion
    }
}
