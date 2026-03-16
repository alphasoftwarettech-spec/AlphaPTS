using System;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Net.Http;

namespace AlphaPTS.Services
{
    /// <summary>
    /// MainFormV2'de kullanılmak üzere License sistemini initialize et
    /// </summary>
    public class LicenseInitializer
    {
        private LicenseService _licenseService;
        private LicenseSyncTask _syncTask;

        public event EventHandler<string> OnLicenseStatusChanged;
        public event EventHandler<Exception> OnLicenseError;

        /// <summary>
        /// License sistemini başlat
        /// </summary>
        public bool Initialize()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("[LICENSE INIT] Sistem başlatılıyor...");

                // 1. Hardware ID oluştur
                string hardwareId = HardwareIdGenerator.GenerateHardwareId();
                System.Diagnostics.Debug.WriteLine($"[LICENSE INIT] Hardware ID: {hardwareId}");

                // 2. LicenseService oluştur
                _licenseService = new LicenseService("http://license.alphasystemtech.com");
                _licenseService.OnLicenseStatusChanged += (s, msg) => OnLicenseStatusChanged?.Invoke(s, msg);
                _licenseService.OnError += (s, ex) => OnLicenseError?.Invoke(s, ex);

                // 3. License dosyasını yükle (.licex)
                if (_licenseService.LoadLicense())
                {
                    System.Diagnostics.Debug.WriteLine("[LICENSE INIT] License dosyası yüklendi");

                    // 4. License geçerli mi kontrol et (async, non-blocking)
                    Task.Run(async () => await ValidateLicenseAsync());

                    // 5. Background sync task'ı başlat
                    _syncTask = new LicenseSyncTask(_licenseService);
                    _syncTask.Start();

                    System.Diagnostics.Debug.WriteLine("[LICENSE INIT] ✓ License sistemi aktif");
                    return true;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[LICENSE INIT] ✗ License dosyası bulunamadı");
                    OnLicenseError?.Invoke(this, new Exception("License dosyası bulunamadı"));
                    return false;
                }
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE INIT ERROR] Invalid operation: {ex.Message}");
                OnLicenseError?.Invoke(this, ex);
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE INIT ERROR] Unexpected error: {ex.Message}");
                OnLicenseError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// License doğrula (async, UI'ı bloklama)
        /// </summary>
        private async Task ValidateLicenseAsync()
        {
            try
            {
                var result = await _licenseService.ValidateLicenseAsync();

                if (result.IsValid)
                {
                    System.Diagnostics.Debug.WriteLine("[LICENSE] ✓ Lisans geçerli");
                    OnLicenseStatusChanged?.Invoke(this, "Lisans geçerli");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE] ✗ Lisans geçersiz: {result.Reason}");

                    // Lisans geçersiz ise uygulamayı kapat
                    if (result.Reason.Contains("Grace") || result.Reason.Contains("geçmiş"))
                    {
                        ShowLicenseExpiredDialog(result.Reason);
                    }
                }

                if (result.IsWarning)
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE] ⚠️ {result.Reason}");
                    OnLicenseStatusChanged?.Invoke(this, $"⚠️ {result.Reason}");
                }
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE VALIDATION ERROR] Network error: {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE VALIDATION ERROR] Request timeout: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE VALIDATION ERROR] Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// License expired dialog göster ve uygulamayı kapat
        /// </summary>
        private void ShowLicenseExpiredDialog(string reason)
        {
            var result = MessageBox.Show(
                $"Lisansınız süresi dolmuştur.\n\n{reason}\n\nLütfen ödeme yaparak lisansınızı yenileyiniz.",
                "Lisans Süresi Dolmuş",
                MessageBoxButtons.OKCancel,
                MessageBoxIcon.Warning);

            if (result == DialogResult.OK)
            {
                // Browser'da payment sayfasını aç
                try
                {
                    System.Diagnostics.Process.Start("http://license.alphasystemtech.com/payment");
                }
                catch (Exception)
                {
                    // Beklenen durum - browser açılamazsa sessiz devam
                }
            }

            // Uygulamayı kapat
            Application.Exit();
        }

        /// <summary>
        /// Background sync task'ı durdur (uygulama kapatılırken)
        /// </summary>
        public void Shutdown()
        {
            _syncTask?.Stop();
            System.Diagnostics.Debug.WriteLine("[LICENSE] Sistem kapatıldı");
        }

        /// <summary>
        /// Mevcut license bilgisini al
        /// </summary>
        public LicenseData GetCurrentLicense() => _licenseService?.GetCurrentLicense();

        /// <summary>
        /// Manual sync yap (isteğe bağlı)
        /// </summary>
        public async Task ManualSync()
        {
            if (_syncTask != null)
            {
                await _syncTask.SyncNow();
            }
        }
    }
}
