using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using System.Diagnostics;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Lisans isteği dosyası oluşturur (.LicenseRequest formatında)
    /// </summary>
    public class LicenseRequestGenerator
    {
        public class LicenseRequest
        {
            [JsonProperty("requestId")]
            public string RequestId { get; set; }

            [JsonProperty("machineId")]
            public string MachineId { get; set; }

            [JsonProperty("machineName")]
            public string MachineName { get; set; }

            [JsonProperty("requestDate")]
            public string RequestDate { get; set; }

            [JsonProperty("applicationVersion")]
            public string ApplicationVersion { get; set; }

            [JsonProperty("customerName")]
            public string CustomerName { get; set; }

            [JsonProperty("contactEmail")]
            public string ContactEmail { get; set; }

            [JsonProperty("contactPhone")]
            public string ContactPhone { get; set; }

            [JsonProperty("notes")]
            public string Notes { get; set; }
        }

        /// <summary>
        /// Lisans isteği dosyası oluştur
        /// </summary>
        /// <param name="customerName">Müşteri adı</param>
        /// <param name="contactEmail">Email (opsiyonel)</param>
        /// <param name="contactPhone">Telefon (opsiyonel)</param>
        /// <param name="notes">Notlar (opsiyonel)</param>
        /// <returns>Oluşturulan dosya path'i</returns>
        public static string GenerateLicenseRequest(
            string customerName,
            string contactEmail = "",
            string contactPhone = "",
            string notes = "")
        {
            try
            {
                // MachineId'nin boş olup olmadığını kontrol et
                if (string.IsNullOrEmpty(HardwareIdentifier.MachineId))
                {
                    throw new Exception("MachineId boş - Önce HardwareIdentifier.Initialize() çağrıl");
                }

                var request = new LicenseRequest
                {
                    RequestId = Guid.NewGuid().ToString(),
                    MachineId = HardwareIdentifier.MachineId,
                    MachineName = Environment.MachineName,
                    RequestDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    ApplicationVersion = HardwareIdentifier.GetApplicationVersion(),
                    CustomerName = customerName,
                    ContactEmail = contactEmail,
                    ContactPhone = contactPhone,
                    Notes = notes
                };

                // JSON'a dönüştür
                string jsonContent = JsonConvert.SerializeObject(request, Formatting.Indented);
                Debug.WriteLine($"[LICENSE_REQUEST] JSON: {jsonContent}");

                // Dosya adı oluştur
                string fileName = $"LicenseRequest_{request.MachineId.Substring(0, 8)}_{DateTime.Now:yyyyMMdd_HHmmss}.LicenseRequest";

                // Download klasörüne kaydet
                string downloadsFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads"
                );

                string filePath = Path.Combine(downloadsFolder, fileName);

                // Dosyayı yaz
                File.WriteAllText(filePath, jsonContent, Encoding.UTF8);

                Debug.WriteLine($"[LICENSE_REQUEST] Dosya oluşturuldu: {filePath}");

                return filePath;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LICENSE_REQUEST_ERROR] {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Lisans isteği dosyasını belirtilen klasöre kaydet
        /// </summary>
        public static string GenerateLicenseRequest(
            string customerName,
            string outputDirectory,
            string contactEmail = "",
            string contactPhone = "",
            string notes = "")
        {
            try
            {
                if (string.IsNullOrEmpty(HardwareIdentifier.MachineId))
                {
                    throw new Exception("MachineId boş - Önce HardwareIdentifier.Initialize() çağrıl");
                }

                if (!Directory.Exists(outputDirectory))
                {
                    Directory.CreateDirectory(outputDirectory);
                }

                var request = new LicenseRequest
                {
                    RequestId = Guid.NewGuid().ToString(),
                    MachineId = HardwareIdentifier.MachineId,
                    MachineName = Environment.MachineName,
                    RequestDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    ApplicationVersion = HardwareIdentifier.GetApplicationVersion(),
                    CustomerName = customerName,
                    ContactEmail = contactEmail,
                    ContactPhone = contactPhone,
                    Notes = notes
                };

                string jsonContent = JsonConvert.SerializeObject(request, Formatting.Indented);

                string fileName = $"LicenseRequest_{request.MachineId.Substring(0, 8)}_{DateTime.Now:yyyyMMdd_HHmmss}.LicenseRequest";
                string filePath = Path.Combine(outputDirectory, fileName);

                File.WriteAllText(filePath, jsonContent, Encoding.UTF8);

                Debug.WriteLine($"[LICENSE_REQUEST] Dosya oluşturuldu: {filePath}");

                return filePath;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LICENSE_REQUEST_ERROR] {ex.Message}");
                throw;
            }
        }
    }
}
