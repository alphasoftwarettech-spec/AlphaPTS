using System;
using System.Collections.Generic;

namespace AlphaPTS.License
{
    /// <summary>
    /// Lisans dosyası veri modeli
    /// </summary>
    public class LicenseData
    {
        public string version { get; set; }
        public int licenseId { get; set; }
        public string licenseKey { get; set; }
        public string productCode { get; set; }
        public int maxCameras { get; set; }
        public string supportEndDate { get; set; }
        public int customerId { get; set; }
        public string machineId { get; set; }
        public string machineIdHash { get; set; }  // ✅ SHA256 hash (aktivasyon için)
        public string activationCode { get; set; }
        public string issuedAt { get; set; }
        public string signature { get; set; }
    }

    /// <summary>
    /// Web API'den dönen lisans bilgisi
    /// </summary>
    public class LicenseDto
    {
        public int LicenseId { get; set; }
        public string LicenseKey { get; set; }
        public string Notes { get; set; }
        public int MaxCameras { get; set; }
        
        // API response alanları
        [Newtonsoft.Json.JsonProperty("CustomerId")]
        public int CustomerId { get; set; }
        
        [Newtonsoft.Json.JsonProperty("CustomerName")]
        public string CustomerName { get; set; }
        
        [Newtonsoft.Json.JsonProperty("ProductCode")]
        public string ProductCode { get; set; }
        
        [Newtonsoft.Json.JsonProperty("SupportEndDate")]
        public string SupportEndDate { get; set; }
        
        [Newtonsoft.Json.JsonProperty("IsActive")]
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Web API lisans listesi response wrapper
    /// </summary>
    public class LicenseListResponse
    {
        public int count { get; set; }
        [Newtonsoft.Json.JsonProperty("data")]
        public List<LicenseDto> licenses { get; set; }
    }

    /// <summary>
    /// Request yüklemesi için JSON modeli
    /// </summary>
    public class LicenseRequestData
    {
        public string machineId { get; set; }
        public string installId { get; set; }
        public string hardwareId { get; set; }
        public string osInfo { get; set; }
        public string appVersion { get; set; }
        public string timestamp { get; set; }
    }
}
