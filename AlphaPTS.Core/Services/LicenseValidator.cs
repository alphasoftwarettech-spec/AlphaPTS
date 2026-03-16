using System;
using System.Linq;
using AlphaPTS.Data;
using AlphaPTS.Models;

namespace AlphaPTS.Services
{
    /// <summary>
    /// License'ın kamera, plaka, vb. limitlerini kontrol et
    /// </summary>
    public class LicenseValidator
    {
        private readonly LicenseData _licenseData;
        private readonly CameraRepository _cameraRepository;

        public LicenseValidator(LicenseData licenseData, CameraRepository cameraRepository = null)
        {
            _licenseData = licenseData;
            _cameraRepository = cameraRepository;
        }

        /// <summary>
        /// Lisansta kaç kamera hakkı var?
        /// </summary>
        public int GetCameraLimit()
        {
            if (_licenseData == null)
            {
                System.Diagnostics.Debug.WriteLine("[LICENSE VALIDATOR] License yüklenmemiş");
                return 0;
            }

            // Features'da camera_limit varsa kullan
            if (_licenseData.Features == null || _licenseData.Features.Length == 0)
            {
                return 0;
            }

            // "camera:5" formatında feature var mı kontrol et
            var cameraFeature = _licenseData.Features.FirstOrDefault(f => f.StartsWith("camera:"));
            
            if (!string.IsNullOrEmpty(cameraFeature))
            {
                string[] parts = cameraFeature.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out int limit))
                {
                    System.Diagnostics.Debug.WriteLine($"[LICENSE] Kamera limiti: {limit}");
                    return limit;
                }
            }

            // Features'da sadece "barrier", "whitelist" gibi feature varsa sınırsız
            return int.MaxValue; // Unlimited
        }

        /// <summary>
        /// Belirtilen özelliklerin lisansta var olup olmadığını kontrol et
        /// </summary>
        public bool HasFeature(string featureName)
        {
            if (_licenseData?.Features == null)
                return false;

            return _licenseData.Features.Any(f => 
                f.Equals(featureName, StringComparison.OrdinalIgnoreCase) ||
                f.StartsWith(featureName + ":", StringComparison.OrdinalIgnoreCase)
            );
        }

        /// <summary>
        /// Barrier kontrol özelliği var mı?
        /// </summary>
        public bool HasBarrierFeature() => HasFeature("barrier");

        /// <summary>
        /// Whitelist kontrol özelliği var mı?
        /// </summary>
        public bool HasWhitelistFeature() => HasFeature("whitelist");

        /// <summary>
        /// Reporting özelliği var mı?
        /// </summary>
        public bool HasReportingFeature() => HasFeature("reporting");

        /// <summary>
        /// Yeni kamera eklenebilir mi? (License limit kontrolü)
        /// </summary>
        public bool CanAddCamera(int currentCameraCount)
        {
            int limit = GetCameraLimit();

            if (limit == int.MaxValue)
            {
                System.Diagnostics.Debug.WriteLine("[LICENSE] Kamera ekleme: Sınırsız");
                return true;
            }

            bool canAdd = currentCameraCount < limit;
            System.Diagnostics.Debug.WriteLine(
                $"[LICENSE] Kamera ekleme: {currentCameraCount}/{limit} - {(canAdd ? "OK" : "LIMIT AŞILDI")}");
            
            return canAdd;
        }

        /// <summary>
        /// Kamera ekleme limitini aştı mı?
        /// </summary>
        public string GetCameraLimitExceededMessage(int currentCameraCount)
        {
            int limit = GetCameraLimit();
            return $"Lisans limitini aştınız. Mevcut: {currentCameraCount}, Limit: {limit}";
        }

        /// <summary>
        /// Lisans durumu özet
        /// </summary>
        public LicenseLimitInfo GetLicenseInfo()
        {
            return new LicenseLimitInfo
            {
                CustomerId = _licenseData?.CustomerId,
                Licensee = _licenseData?.Licensee,
                Status = _licenseData?.Status,
                CameraLimit = GetCameraLimit(),
                HasBarrier = HasBarrierFeature(),
                HasWhitelist = HasWhitelistFeature(),
                HasReporting = HasReportingFeature(),
                ExpiryDate = _licenseData?.ServerExpiryDate,
                LocalExpiryDate = _licenseData?.LocalExpiryDate
            };
        }
    }

    /// <summary>
    /// License limit bilgisi
    /// </summary>
    public class LicenseLimitInfo
    {
        public string CustomerId { get; set; }
        public string Licensee { get; set; }
        public string Status { get; set; }
        public int CameraLimit { get; set; }
        public bool HasBarrier { get; set; }
        public bool HasWhitelist { get; set; }
        public bool HasReporting { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public DateTime? LocalExpiryDate { get; set; }

        public override string ToString()
        {
            return $@"
Lisans Bilgisi:
- Müşteri: {Licensee} ({CustomerId})
- Durum: {Status}
- Kamera Limiti: {(CameraLimit == int.MaxValue ? "Sınırsız" : CameraLimit.ToString())}
- Barrier: {(HasBarrier ? "✓" : "✗")}
- Whitelist: {(HasWhitelist ? "✓" : "✗")}
- Reporting: {(HasReporting ? "✓" : "✗")}
- Süresi: {ExpiryDate?.ToString("dd.MM.yyyy")}";
        }
    }
}
