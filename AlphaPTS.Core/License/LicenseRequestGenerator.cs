using System;
using System.IO;
using System.Text;
using System.Diagnostics;

namespace AlphaPTS.License
{
    /// <summary>
    /// Lisans isteği dosyası oluşturur (.LicenseRequest formatında)
    /// </summary>
    public class LicenseRequestGenerator
    {
        public class LicenseRequest
        {
            public string RequestId { get; set; }
            public string MachineId { get; set; }
            public string MachineName { get; set; }
            public string RequestDate { get; set; }
            public string ApplicationVersion { get; set; }
            public string CustomerName { get; set; }
            public string ContactEmail { get; set; }
            public string ContactPhone { get; set; }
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

                // JSON'a dönüştür (manual)
                string jsonContent = $@"{{
  ""requestId"": ""{request.RequestId}"",
  ""machineId"": ""{request.MachineId}"",
  ""machineName"": ""{request.MachineName}"",
  ""requestDate"": ""{request.RequestDate}"",
  ""applicationVersion"": ""{request.ApplicationVersion}"",
  ""customerName"": ""{request.CustomerName}"",
  ""contactEmail"": ""{request.ContactEmail}"",
  ""contactPhone"": ""{request.ContactPhone}"",
  ""notes"": ""{request.Notes}""
}}";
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
            catch (IOException ex)
            {
                Debug.WriteLine($"[LICENSE_REQUEST_ERROR] File I/O error: {ex.Message}");
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.WriteLine($"[LICENSE_REQUEST_ERROR] Access denied: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LICENSE_REQUEST_ERROR] Unexpected error: {ex.Message}");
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

                // JSON'a dönüştür (manual)
                string jsonContent = $@"{{
  ""requestId"": ""{request.RequestId}"",
  ""machineId"": ""{request.MachineId}"",
  ""machineName"": ""{request.MachineName}"",
  ""requestDate"": ""{request.RequestDate}"",
  ""applicationVersion"": ""{request.ApplicationVersion}"",
  ""customerName"": ""{request.CustomerName}"",
  ""contactEmail"": ""{request.ContactEmail}"",
  ""contactPhone"": ""{request.ContactPhone}"",
  ""notes"": ""{request.Notes}""
}}";

                string fileName = $"LicenseRequest_{request.MachineId.Substring(0, 8)}_{DateTime.Now:yyyyMMdd_HHmmss}.LicenseRequest";
                string filePath = Path.Combine(outputDirectory, fileName);

                File.WriteAllText(filePath, jsonContent, Encoding.UTF8);

                Debug.WriteLine($"[LICENSE_REQUEST] Dosya oluşturuldu: {filePath}");

                return filePath;
            }
            catch (IOException ex)
            {
                Debug.WriteLine($"[LICENSE_REQUEST_ERROR] File I/O error: {ex.Message}");
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.WriteLine($"[LICENSE_REQUEST_ERROR] Access denied: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LICENSE_REQUEST_ERROR] Unexpected error: {ex.Message}");
                throw;
            }
        }
    }
}
