using System;
using System.Collections.Generic;
using System.Windows.Forms;
using AlphaPTS.Data;
using AlphaPTS.Data.Repositories;
using AlphaPTS.Interfaces;
using AlphaPTS.Logging;
using AlphaPTS.Services;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        #region Form Lifecycle

        private void MainFormV2_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Uyarı göster (programmatik kapatmalar hariç)
            if (e.CloseReason == CloseReason.UserClosing)
            {
                var result = MessageBox.Show(
                    "AlphaPTS uygulamasını kapatmak istediğinize emin misiniz?\n\nAktif kameralar ve işlemler durdurulacaktır.",
                    "⚠️ Uygulamayı Kapat",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2
                );
                
                if (result != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                
                // 📝 LOG: Sistem kapatılıyor
                try
                {
                    var db = new DatabaseHelper();
                    var logRepository = new SystemLogRepository(db);
                    var logService = new SystemLogService(logRepository);
                    var logHelper = new SystemLogHelper(logService);
                    
                    logHelper.LogSystemShutdown();
                }
                catch (Exception ex)
                {
                    _logger?.Error($"[SHUTDOWN_LOG_ERROR] {ex.Message}");
                }
            }
            
            // Hızlı kapanış: background thread'de cleanup
            System.Threading.Tasks.Task.Run(() => BackgroundCleanup());
        }

        private void BackgroundCleanup()
        {
            _logger?.Info("[SHUTDOWN] Background cleanup başladı...");
            
            try
            {
                // Timers
                try { if (_dateTimer != null) { _dateTimer.Stop(); _dateTimer.Dispose(); } }
                catch (ObjectDisposedException) { /* Dispose sırasında zaten dispose edilmiş - devam et */ }
                try { if (emergencyTimer != null) { emergencyTimer.Stop(); emergencyTimer.Dispose(); } }
                catch (ObjectDisposedException) { /* Dispose sırasında zaten dispose edilmiş - devam et */ }
                try { if (capacityUpdateTimer != null) { capacityUpdateTimer.Stop(); capacityUpdateTimer.Dispose(); } }
                catch (ObjectDisposedException) { /* Dispose sırasında zaten dispose edilmiş - devam et */ }
                
                // Heartbeat
                try { AlphaPTS.License.LicenseHeartbeat.Current?.Stop(); }
                catch (ObjectDisposedException) { /* Dispose sırasında zaten dispose edilmiş - devam et */ }
                
                // MultiCameraManager (timeout 3 saniye)
                try
                {
                    var cameraTask = System.Threading.Tasks.Task.Run(() => 
                    {
                        try { _multiCameraManager?.Dispose(); }
                        catch (ObjectDisposedException) { /* Dispose sırasında zaten dispose edilmiş - devam et */ }
                    });
                    cameraTask.Wait(TimeSpan.FromSeconds(3));
                }
                catch (ObjectDisposedException) { /* Dispose sırasında zaten dispose edilmiş - devam et */ }
                catch (AggregateException) { /* Task içinde exception - devam et */ }
                
                // RTSP viewers (timeout 2 saniye) - ✅ Fixed memory leak
                try
                {
                    var rtspTask = System.Threading.Tasks.Task.Run(() =>
                    {
                        try
                        {
                            // Create a copy to avoid collection modified exception
                            var viewersCopy = new List<RTSPStreamViewer>();
                            lock (_rtspViewers)
                            {
                                viewersCopy.AddRange(_rtspViewers.Values);
                            }
                            
                            foreach (var viewer in viewersCopy)
                            {
                                try 
                                { 
                                    _logger?.Debug($"[RTSP_DISPOSE] Closing RTSP viewer...");
                                    viewer?.Dispose();
                                }
                                catch (Exception disposeEx)
                                {
                                    _logger?.Error($"[RTSP_DISPOSE_ERROR] {disposeEx.Message}");
                                }
                            }
                            
                            lock (_rtspViewers)
                            {
                                _rtspViewers.Clear();
                            }
                            _logger?.Debug("[RTSP_DISPOSE] All RTSP viewers closed");
                        }
                        catch (Exception ex)
                        {
                            _logger?.Error($"[RTSP_CLEANUP_ERROR] {ex.Message}");
                        }
                    });
                    
                    if (!rtspTask.Wait(TimeSpan.FromSeconds(2)))
                    {
                        _logger?.Warning("[RTSP_TIMEOUT] RTSP cleanup timeout after 2 seconds");
                    }
                }
                catch (Exception ex)
                {
                    _logger?.Error($"[RTSP_TASK_ERROR] {ex.Message}");
                }
                
                // ✅ Phase 2: Dispose refactored services
                try { _cameraStreamingService?.Dispose(); } catch (ObjectDisposedException) { /* Dispose sırasında zaten dispose edilmiş - devam et */ }
                try { (_logger as IDisposable)?.Dispose(); } catch (ObjectDisposedException) { /* Dispose sırasında zaten dispose edilmiş - devam et */ }
                
                _logger?.Info("[SHUTDOWN] ✓ Background cleanup tamamlandı");
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[SHUTDOWN_ERROR] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[SHUTDOWN_ERROR] InvalidOperation: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[SHUTDOWN_ERROR] {ex.Message}");
            }
        }

        #endregion
    }
}
