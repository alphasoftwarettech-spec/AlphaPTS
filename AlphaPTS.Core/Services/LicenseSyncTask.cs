using System;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;

namespace AlphaPTS.Services
{
    /// <summary>
    /// License sync task: 6 saatte bir server'dan kontrol et
    /// User'ı rahatsız etmez, arka planda çalışır
    /// </summary>
    public class LicenseSyncTask
    {
        private readonly LicenseService _licenseService;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _syncTask;
        private const int SYNC_INTERVAL_HOURS = 6; // 6 saatte bir

        public event EventHandler<string> OnSyncCompleted;
        public event EventHandler<Exception> OnSyncError;

        public LicenseSyncTask(LicenseService licenseService)
        {
            _licenseService = licenseService;
        }

        /// <summary>
        /// Background sync task'ı başlat
        /// </summary>
        public void Start()
        {
            if (_syncTask != null && !_syncTask.IsCompleted)
            {
                System.Diagnostics.Debug.WriteLine("[LICENSE SYNC] Zaten çalışıyor");
                return;
            }

            _cancellationTokenSource = new CancellationTokenSource();
            _syncTask = Task.Run(() => SyncLoop(_cancellationTokenSource.Token));

            System.Diagnostics.Debug.WriteLine("[LICENSE SYNC] Task başlatıldı (6 saatte bir check)");
        }

        /// <summary>
        /// Background sync task'ı durdur
        /// </summary>
        public void Stop()
        {
            _cancellationTokenSource?.Cancel();
            System.Diagnostics.Debug.WriteLine("[LICENSE SYNC] Task durduruldu");
        }

        /// <summary>
        /// Ana sync loop (6 saatte bir çalışır)
        /// </summary>
        private async Task SyncLoop(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // İlk kontrol hemen yap
                    await PerformSync();

                    // Sonra 6 saatte bir tekrarla
                    await Task.Delay(TimeSpan.FromHours(SYNC_INTERVAL_HOURS), cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    System.Diagnostics.Debug.WriteLine("[LICENSE SYNC] Task iptal edildi");
                    break;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE SYNC ERROR] Unexpected error: {ex.Message}");
                    OnSyncError?.Invoke(this, ex);

                    // Hata durumunda 1 saat sonra tekrar dene
                    try
                    {
                        await Task.Delay(TimeSpan.FromHours(1), cancellationToken);
                    }
                    catch (OperationCanceledException) { break; }
                }
            }
        }

        /// <summary>
        /// Gerçek sync işlemi (server'dan kontrol et)
        /// </summary>
        private async Task PerformSync()
        {
            System.Diagnostics.Debug.WriteLine($"[LICENSE SYNC] Kontrol yapılıyor... ({DateTime.Now:yyyy-MM-dd HH:mm:ss})");

            try
            {
                var result = await _licenseService.ValidateLicenseAsync();

                if (result.IsValid)
                {
                    System.Diagnostics.Debug.WriteLine("[LICENSE SYNC] ✓ Lisans geçerli");
                    OnSyncCompleted?.Invoke(this, "License sync başarılı");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE SYNC] ✗ Lisans geçersiz: {result.Reason}");
                    OnSyncCompleted?.Invoke(this, $"License sync başarısız: {result.Reason}");
                }

                // Warning varsa (grace period sonuna yaklaş) log et
                if (result.IsWarning)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE SYNC] ⚠️ WARNING: {result.Reason}");
                }
            }
            catch (HttpRequestException ex)
            {
                // İnternet yoksa sessizce devam et (local cache kullanılır)
                System.Diagnostics.Debug.WriteLine($"[LICENSE SYNC] Network error - local cache used: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                // Timeout
                System.Diagnostics.Debug.WriteLine($"[LICENSE SYNC] Request timeout - local cache used: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE SYNC] Unexpected error: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Manual sync trigger (isteğe bağlı)
        /// </summary>
        public async Task SyncNow()
        {
            System.Diagnostics.Debug.WriteLine("[LICENSE SYNC] Manual sync başlatıldı");
            await PerformSync();
        }

        /// <summary>
        /// Sync status kontrolü
        /// </summary>
        public bool IsRunning => _syncTask != null && !_syncTask.IsCompleted;
    }
}
