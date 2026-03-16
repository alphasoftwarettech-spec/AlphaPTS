using System;
using Microsoft.Data.SqlClient;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using AlphaPTS.API.Models;

namespace AlphaPTS.API.Controllers
{
    /// <summary>
    /// License dosyası (.licex) indirmek ve heartbeat almak için endpoint
    /// </summary>
    [ApiController]
    [Route("api/licenses")]
    public class LicenseDownloadController : ControllerBase
    {
        private readonly ILogger<LicenseDownloadController> _logger;
        private readonly AppDbContext _db;
        private const string AES_KEY = "AlphaPTSLicense1AlphaPTSLicense1"; // 32 byte
        private const string AES_IV = "AlphaPTSLicense1"; // 16 byte

        public LicenseDownloadController(ILogger<LicenseDownloadController> logger, AppDbContext db)
        {
            _logger = logger;
            _db = db;
        }

        /// <summary>
        /// License dosyasını şifrelenmiş .licex formatında indir
        /// 
        /// Request:
        /// POST /api/licenses/download/{licenseId}?machineId=optional_machine_id
        /// 
        /// Response:
        /// .licex dosyası (şifrelenmiş JSON)
        /// </summary>
        [HttpPost("download/{licenseId}")]
        public Task<IActionResult> DownloadLicense(string licenseId, [FromQuery] string machineId = "")
        {
            try
            {
                // TODO: Database'den license bilgisini al
                // var license = await _db.Licenses.FirstOrDefaultAsync(x => x.LicenseId == licenseId);

                // Mock data (test için) - LicenseData class'ı ile eşleş
                int parsedLicenseId = int.TryParse(licenseId, out int id) ? id : 20;

                var licenseData = new
                {
                    version = "1.0",
                    licenseId = parsedLicenseId,
                    licenseKey = GenerateLicenseKey(),
                    productCode = "ALPH-V3",
                    maxCameras = 2,
                    supportEndDate = DateTime.UtcNow.AddYears(1).ToString("O"),
                    customerId = 1,
                    machineId = machineId,
                    activationCode = GenerateActivationCode(),
                    issuedAt = DateTime.UtcNow.ToString("O"),
                    signature = "mock_signature"
                };

                // JSON'a çevir
                string json = JsonConvert.SerializeObject(licenseData);
                System.Diagnostics.Debug.WriteLine($"[LICENSE API] Generated JSON: {json.Substring(0, Math.Min(500, json.Length))}");

                // LICEX format: HEADER + Base64(JSON)
                const string LICEX_HEADER = "LICEX_v1.0";
                byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
                string base64Json = Convert.ToBase64String(jsonBytes);
                System.Diagnostics.Debug.WriteLine($"[LICENSE API] Base64 length: {base64Json.Length}");

                // Dosya içeriği: header + newline + base64
                string fileContent = $"{LICEX_HEADER}\n{base64Json}";

                // .licex dosyası olarak indir
                byte[] fileBytes = Encoding.UTF8.GetBytes(fileContent);
                return Task.FromResult<IActionResult>(File(fileBytes, "application/octet-stream", $"{licenseId}_license.licex"));
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.DownloadLicense] Veritabanı hatası oluştu");
                return Task.FromResult<IActionResult>(StatusCode(500, new { success = false, message = "Veritabanı bağlantı hatası oluştu. Lütfen daha sonra tekrar deneyin." }));
            }
            catch (FileNotFoundException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.DownloadLicense] Lisans dosyası bulunamadı");
                return Task.FromResult<IActionResult>(StatusCode(404, new { success = false, message = "Lisans dosyası bulunamadı." }));
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.DownloadLicense] Dosya okuma/yazma hatası");
                return Task.FromResult<IActionResult>(StatusCode(500, new { success = false, message = "Dosya işlemi sırasında hata oluştu." }));
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.DownloadLicense] Yetkilendirme hatası");
                return Task.FromResult<IActionResult>(StatusCode(403, new { success = false, message = "Bu işlem için yetkiniz bulunmamaktadır." }));
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.DownloadLicense] Format hatası");
                return Task.FromResult<IActionResult>(StatusCode(400, new { success = false, message = "Geçersiz lisans formatı." }));
            }
            catch (JsonSerializationException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.DownloadLicense] JSON serileştirme hatası");
                return Task.FromResult<IActionResult>(StatusCode(400, new { success = false, message = "Lisans verisi oluşturulurken hata oluştu." }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.DownloadLicense] Beklenmeyen hata");
                return Task.FromResult<IActionResult>(StatusCode(500, new { success = false, message = "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin." }));
            }
        }

        /// <summary>
        /// License heartbeat - EXE'den gelen device bilgisini kaydeder
        /// POST /api/licenses/heartbeat
        /// </summary>
        [HttpPost("heartbeat")]
        public async Task<IActionResult> Heartbeat([FromBody] dynamic request)
        {
            try
            {
                string licenseKey = request.licenseKey;
                string machineIdHash = request.machineIdHash;
                string ipAddress = request.ipAddress;
                string osInfo = request.osInfo;
                string appVersion = request.appVersion;
                string deviceName = request.deviceName;

                _logger.LogInformation($"[HEARTBEAT] Received from {deviceName} - License: {licenseKey}");

                // Check if activation exists
                var activation = await _db.LicenseActivations
                    .FirstOrDefaultAsync(a => a.MachineIdHash == machineIdHash && a.LicenseKey == licenseKey);

                if (activation == null)
                {
                    // INSERT new activation
                    activation = new LicenseActivation
                    {
                        LicenseKey = licenseKey,
                        MachineIdHash = machineIdHash,
                        DeviceName = deviceName,
                        OsInfo = osInfo,
                        AppVersion = appVersion,
                        IPAddress = ipAddress,
                        FirstActivatedAtUtc = DateTime.UtcNow,
                        LastSyncedAtUtc = DateTime.UtcNow,
                        LastOnlineAtUtc = DateTime.UtcNow
                    };

                    _db.LicenseActivations.Add(activation);
                    _logger.LogInformation($"[HEARTBEAT] New activation created for {licenseKey}");
                }
                else
                {
                    // UPDATE existing activation
                    activation.LastSyncedAtUtc = DateTime.UtcNow;
                    activation.LastOnlineAtUtc = DateTime.UtcNow;
                    activation.IPAddress = ipAddress;
                    activation.OsInfo = osInfo;
                    activation.AppVersion = appVersion;
                    activation.DeviceName = deviceName;

                    _db.LicenseActivations.Update(activation);
                    _logger.LogInformation($"[HEARTBEAT] Updated activation for {licenseKey}");
                }

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Heartbeat recorded",
                    timestamp = DateTime.UtcNow
                });
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "[HEARTBEAT] Database error");
                return StatusCode(500, new { success = false, message = "Database error" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[HEARTBEAT] Error");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// License dosyasını doğrula (Server-side validation)
        /// </summary>
        [HttpPost("validate")]
        public Task<IActionResult> ValidateLicense([FromBody] dynamic request)
        {
            try
            {
                string licenseKey = request.licenseKey;
                string hardwareId = request.hardwareId;
                string customerId = request.customerId;

                // TODO: Database'den kontrol et
                // var license = await _db.Licenses.FirstOrDefaultAsync(x => 
                //     x.LicenseKey == licenseKey && 
                //     x.CustomerId == customerId);

                // Mock validation
                return Task.FromResult<IActionResult>(Ok(new
                {
                    status = "active", // active | inactive | expired | suspended
                    customerId = customerId,
                    expiryDate = DateTime.UtcNow.AddYears(1),
                    features = new[] { "barrier", "whitelist", "reporting" },
                    message = "Lisans geçerli"
                }));
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.ValidateLicense] Veritabanı hatası oluştu");
                return Task.FromResult<IActionResult>(StatusCode(500, new { success = false, message = "Veritabanı bağlantı hatası oluştu. Lütfen daha sonra tekrar deneyin." }));
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.ValidateLicense] Yetkilendirme hatası");
                return Task.FromResult<IActionResult>(StatusCode(403, new { success = false, message = "Bu işlem için yetkiniz bulunmamaktadır." }));
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.ValidateLicense] Eksik alan hatası");
                return Task.FromResult<IActionResult>(StatusCode(400, new { success = false, message = "Zorunlu alanlar eksik. Lütfen tüm alanları doldurun." }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[LicenseDownloadController.ValidateLicense] Beklenmeyen hata");
                return Task.FromResult<IActionResult>(StatusCode(500, new { success = false, message = "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin." }));
            }
        }

        /// <summary>
        /// License key oluştur (ALP-XXXXXXXX-XXXX formatı)
        /// </summary>
        private string GenerateLicenseKey()
        {
            const string chars = "0123456789ABCDEF";
            var random = new Random();
            var sb = new StringBuilder("ALP-");

            // 8 hex character
            for (int i = 0; i < 8; i++)
            {
                sb.Append(chars[random.Next(chars.Length)]);
            }

            sb.Append("-");

            // 4 hex character
            for (int i = 0; i < 4; i++)
            {
                sb.Append(chars[random.Next(chars.Length)]);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Activation code oluştur (Lisans aktivasyonu için)
        /// </summary>
        private string GenerateActivationCode()
        {
            const string chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var random = new Random();
            var sb = new StringBuilder();

            for (int i = 0; i < 32; i++)
            {
                sb.Append(chars[random.Next(chars.Length)]);
            }

            return sb.ToString();
        }
    }
}
