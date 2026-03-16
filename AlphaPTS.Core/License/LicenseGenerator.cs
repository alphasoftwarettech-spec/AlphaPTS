using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace AlphaPTS.License
{
    /// <summary>
    /// Lisans dosyasını oluşturmaktan sorumlu sınıf
    /// Firma bilgileri web panelden alınır, bu sınıf sadece dosyayı oluşturur
    /// </summary>
    public class LicenseGenerator
    {
        private const string LICENSE_FILE_EXTENSION = ".Licex";
        private const string LICENSE_FOLDER = "License";

        /// <summary>
        /// Lisans dosyasını oluşturur
        /// </summary>
        /// <param name="licenseKey">Lisans anahtarı (imzalı)</param>
        /// <param name="customerId">Müşteri ID</param>
        /// <param name="customerName">Müşteri adı</param>
        /// <param name="companyName">Firma adı</param>
        /// <param name="email">E-posta</param>
        /// <param name="maxCameras">Maksimum kamera sayısı</param>
        /// <param name="expiryDate">Son kullanma tarihi</param>
        /// <param name="deviceId">Cihaz ID</param>
        /// <returns>Oluşturulan dosyanın tam yolu</returns>
        public static string CreateLicenseFile(
            string licenseKey,
            int customerId,
            string customerName,
            string companyName,
            string email,
            int maxCameras,
            DateTime expiryDate,
            string deviceId)
        {
            try
            {
                // AppData/AlphaPTS/License klasörünü oluştur
                string appDataPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AlphaPTS",
                    LICENSE_FOLDER);

                if (!Directory.Exists(appDataPath))
                    Directory.CreateDirectory(appDataPath);

                // Dosya adı: Firma Adı + Tarih + .Licex
                string fileName = $"{SanitizeFileName(companyName)}_{DateTime.Now:yyyyMMdd_HHmmss}{LICENSE_FILE_EXTENSION}";
                string filePath = Path.Combine(appDataPath, fileName);

                // Lisans dosyasının içeriğini oluştur
                string licenseContent = GenerateLicenseContent(
                    licenseKey,
                    customerId,
                    customerName,
                    companyName,
                    email,
                    maxCameras,
                    expiryDate,
                    deviceId);

                // Dosyayı yaz
                File.WriteAllText(filePath, licenseContent, Encoding.UTF8);

                System.Diagnostics.Debug.WriteLine($"[LICENSE] Lisans dosyası oluşturuldu: {filePath}");

                return filePath;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] File I/O error: {ex.Message}");
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Access denied: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Unexpected error: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Lisans dosyasının içeriğini oluşturur
        /// </summary>
        private static string GenerateLicenseContent(
            string licenseKey,
            int customerId,
            string customerName,
            string companyName,
            string email,
            int maxCameras,
            DateTime expiryDate,
            string deviceId)
        {
            var sb = new StringBuilder();

            sb.AppendLine("-----BEGIN LICENSE-----");
            sb.AppendLine($"LicenseKey: {licenseKey}");
            sb.AppendLine($"CustomerId: {customerId}");
            sb.AppendLine($"CustomerName: {customerName}");
            sb.AppendLine($"CompanyName: {companyName}");
            sb.AppendLine($"Email: {email}");
            sb.AppendLine($"MaxCameras: {maxCameras}");
            sb.AppendLine($"IsActive: 1");
            sb.AppendLine($"ExpiryDate: {expiryDate:yyyy-MM-dd}");
            sb.AppendLine($"CreatedDate: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"LastVerifyDate: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"DeviceId: {deviceId}");
            sb.AppendLine($"Signature: [RSA_2048_SIGNATURE_HERE]");
            sb.AppendLine("-----END LICENSE-----");

            return sb.ToString();
        }

        /// <summary>
        /// Dosya adında kullanılamayan karakterleri temizler
        /// </summary>
        private static string SanitizeFileName(string fileName)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                fileName = fileName.Replace(c, '_');
            }
            return fileName;
        }

        /// <summary>
        /// Lisans dosyasını siler
        /// </summary>
        public static void DeleteLicenseFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    System.Diagnostics.Debug.WriteLine($"[LICENSE] Lisans dosyası silindi: {filePath}");
                }
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] File delete error: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Access denied: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Unexpected error: {ex.Message}");
            }
        }
    }
}
