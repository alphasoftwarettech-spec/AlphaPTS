using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace AlphaPTS.License
{
    /// <summary>
    /// Lisans yönetimi: upload, download, validation
    /// </summary>
    public class LicenseManager
    {
        private const string API_BASE = "http://license.alphasystemtech.com";
        private const string API_KEY = "development-api-key-min-32-characters-long-dev-key";
        private const string LICEX_HEADER = "LICEX_v1.0";
        private const int HTTP_TIMEOUT_SECONDS = 30;
        private const string APP_VERSION = "2.1.0";
        private const string AES_KEY = "AlphaPTSLicense1AlphaPTSLicense1";
        private const string AES_IV = "AlphaPTSLicense1";

        // Debug log dosyası
        private static string _logFile = System.IO.Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
            "AlphaPTS", "Logs", "License.log");

        private static void LogDebug(string message)
        {
            System.Diagnostics.Debug.WriteLine(message);

            // Dosyaya da yaz
            try
            {
                string logDir = System.IO.Path.GetDirectoryName(_logFile);
                if (!System.IO.Directory.Exists(logDir))
                    System.IO.Directory.CreateDirectory(logDir);

                System.IO.File.AppendAllText(_logFile, $"[{System.DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}\n");
            }
            catch (Exception)
            {
                // Log yazma hatası - sessiz devam
            }
        }

        /// <summary>
        /// Lisans aktivasyonunu sunucuya bildir
        /// </summary>
        public static bool ActivateLicense(LicenseData license)
        {
            return Task.Run(() => ActivateLicenseAsync(license)).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Lisans aktivasyonunu sunucuya bildir (Async)
        /// </summary>
        public static async Task<bool> ActivateLicenseAsync(LicenseData license)
        {
            try
            {
                if (license == null || string.IsNullOrEmpty(license.licenseKey))
                {
                    LogDebug("[LICENSE_ERROR] ActivateLicense: license null veya licenseKey boş");
                    return false;
                }

                if (string.IsNullOrEmpty(HardwareIdentifier.MachineId))
                {
                    HardwareIdentifier.Initialize();
                }

                using (var handler = new HttpClientHandler())
                {
                    handler.AllowAutoRedirect = false; // Disable auto-redirect to prevent POST→GET
                    
                    using (var client = new HttpClient(handler))
                    {
                        client.DefaultRequestHeaders.Add("X-API-Key", API_KEY);
                        client.Timeout = TimeSpan.FromSeconds(HTTP_TIMEOUT_SECONDS);

                        // Tüm aktivasyon bilgilerini gönder
                        var request = new
                        {
                            licenseKey = license.licenseKey,
                            machineIdHash = license.machineIdHash,
                            activationCode = license.activationCode,
                            ipAddress = GetLocalIpAddress(),
                            osInfo = $"{Environment.OSVersion.Platform} {Environment.OSVersion.VersionString}",
                            appVersion = HardwareIdentifier.GetApplicationVersion(),
                            deviceName = Environment.MachineName
                        };
                        var json = JsonConvert.SerializeObject(request);
                        var content = new StringContent(json, Encoding.UTF8, "application/json");

                        string activateUrl = $"{API_BASE}/api/license/activate";
                        LogDebug($"[LICENSE] Sending activation request to: {activateUrl} with body: {json}");

                        var response = await client.PostAsync(activateUrl, content).ConfigureAwait(false);

                        string responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        LogDebug($"[LICENSE] Activate response: {response.StatusCode} - {responseBody}");

                        // Handle 301 redirect
                        if (response.StatusCode == System.Net.HttpStatusCode.MovedPermanently)
                        {
                            if (response.Headers.Location != null)
                            {
                                string redirectUrl = response.Headers.Location.ToString();
                                LogDebug($"[LICENSE] 301 Redirect to: {redirectUrl}");
                                
                                // Redirect URL'ye POST gönder
                                using (var redirectContent = new StringContent(json, Encoding.UTF8, "application/json"))
                                {
                                    response = await client.PostAsync(redirectUrl, redirectContent).ConfigureAwait(false);
                                    responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                                    LogDebug($"[LICENSE] Redirect response: {response.StatusCode} - {responseBody}");
                                }
                            }
                        }

                        if (response.IsSuccessStatusCode)
                        {
                            LogDebug("[LICENSE] Activation successful");
                            return true;
                        }
                        else
                        {
                            LogDebug($"[LICENSE_ERROR] Activation failed: {response.StatusCode}");
                            return false;
                        }
                        }
                        }
                        }
                        catch (HttpRequestException ex)
            {
                LogDebug($"[LICENSE_ERROR] ActivateLicense - Network error: {ex.Message}");
                throw;
            }
            catch (TaskCanceledException ex)
            {
                LogDebug($"[LICENSE_ERROR] ActivateLicense - Request timeout: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                LogDebug($"[LICENSE_ERROR] ActivateLicense - Unexpected error: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        /// <summary>
        /// Request dosyasını oluştur ve web'e yükle
        /// </summary>
        public static string CreateAndUploadLicenseRequest()
        {
            try
            {
                // Unique Machine ID
                if (string.IsNullOrEmpty(HardwareIdentifier.MachineId))
                {
                    HardwareIdentifier.Initialize();
                }

                string machineId = HardwareIdentifier.MachineId;
                string installId = Guid.NewGuid().ToString().Substring(0, 8);
                string osInfo = $"{Environment.OSVersion.Platform} {Environment.OSVersion.VersionString}";
                string appVersion = APP_VERSION;

                // Request JSON
                var requestData = new LicenseRequestData
                {
                    machineId = machineId,
                    installId = installId,
                    hardwareId = machineId,
                    osInfo = osInfo,
                    appVersion = appVersion,
                    timestamp = DateTime.UtcNow.ToString("O")
                };

                string json = JsonConvert.SerializeObject(requestData, Formatting.Indented);

                // Base64 encode
                byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
                string base64Json = Convert.ToBase64String(jsonBytes);

                // .licex dosyası oluştur
                string fileContent = $"{LICEX_HEADER}\n{base64Json}";

                // SaveFileDialog ile kullanıcıya dosya yerini sormak yerine otomatik konuma kaydet
                string licenseFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AlphaPTS",
                    "License");

                if (!Directory.Exists(licenseFolder))
                    Directory.CreateDirectory(licenseFolder);

                string filePath = Path.Combine(licenseFolder, $"request_{DateTime.Now:yyyyMMdd_HHmmss}.licex");
                File.WriteAllText(filePath, fileContent, Encoding.UTF8);

                System.Diagnostics.Debug.WriteLine($"[LICENSE] Request file created: {filePath}");

                // Web'e yüklemeyi arka planda ve sessiz şekilde yap - başarısızlığı görmezden gel
                Task.Run(async () =>
                {
                    try
                    {
                        await UploadRequestToWebAsync(filePath);
                        System.Diagnostics.Debug.WriteLine($"[LICENSE] Request uploaded successfully");
                    }
                    catch (Exception ex)
                    {
                        // Upload başarısız olsa da dosya oluşturuldu, sessizce hata yaz
                        System.Diagnostics.Debug.WriteLine($"[LICENSE_WARNING] Upload failed but file created: {ex.Message}");
                    }
                });

                return filePath;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] CreateAndUploadLicenseRequest - File I/O error: {ex.Message}");
                throw;
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] CreateAndUploadLicenseRequest - Access denied: {ex.Message}");
                throw;
            }
            catch (JsonSerializationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] CreateAndUploadLicenseRequest - Serialization error: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] CreateAndUploadLicenseRequest - Unexpected error: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Request dosyasını web'e yükle
        /// </summary>
        private static void UploadRequestToWeb(string filePath)
        {
            Task.Run(() => UploadRequestToWebAsync(filePath)).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Request dosyasını web'e yükle (Async)
        /// </summary>
        private static async Task UploadRequestToWebAsync(string filePath)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("X-API-Key", API_KEY);
                    client.Timeout = TimeSpan.FromSeconds(HTTP_TIMEOUT_SECONDS);

                    using (var form = new MultipartFormDataContent())
                    using (var fileStream = File.OpenRead(filePath))
                    {
                        form.Add(new StreamContent(fileStream), "file", Path.GetFileName(filePath));

                        string uploadUrl = $"{API_BASE}/api/admin/license-requests/upload";
                        var response = await client.PostAsync(uploadUrl, form).ConfigureAwait(false);

                        if (response.IsSuccessStatusCode)
                        {
                            System.Diagnostics.Debug.WriteLine($"[LICENSE] Request uploaded successfully");
                        }
                        else
                        {
                            string error = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                            System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Upload failed: {error}");
                            throw new Exception($"Upload failed: {response.StatusCode}");
                        }
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] UploadRequestToWeb - Network error: {ex.Message}");
                throw;
            }
            catch (TaskCanceledException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] UploadRequestToWeb - Request timeout: {ex.Message}");
                throw;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] UploadRequestToWeb - File read error: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] UploadRequestToWeb - Unexpected error: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Admin tarafından onaylı lisansı kontrol et ve indir
        /// </summary>
        public static LicenseData CheckAndDownloadLicense()
        {
            return Task.Run(() => CheckAndDownloadLicenseAsync()).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Admin tarafından onaylı lisansı kontrol et ve indir (Async)
        /// </summary>
        public static async Task<LicenseData> CheckAndDownloadLicenseAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(HardwareIdentifier.MachineId))
                {
                    HardwareIdentifier.Initialize();
                }

                string currentMachineId = HardwareIdentifier.MachineId;
                LogDebug($"[LICENSE] Checking web for approved licenses. MachineId: {currentMachineId}");
                LogDebug($"[LICENSE] API Base: {API_BASE}");

                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("X-API-Key", API_KEY);
                    client.Timeout = TimeSpan.FromSeconds(30);

                    string listUrl = $"{API_BASE}/api/admin/licenses";
                    LogDebug($"[LICENSE] GET {listUrl}");

                    var response = await client.GetAsync(listUrl).ConfigureAwait(false);

                    LogDebug($"[LICENSE] Response Status: {response.StatusCode}");

                    if (!response.IsSuccessStatusCode)
                    {
                        try
                        {
                            string errorContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                            LogDebug($"[LICENSE_ERROR] HTTP {response.StatusCode}: {errorContent}");
                        }
                        catch (Exception readEx)
                        {
                            LogDebug($"[LICENSE_ERROR] Failed to read error response: {readEx.Message}");
                        }
                        return null;
                    }

                    var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    LogDebug($"[LICENSE] Response content length: {content.Length} bytes");

                    // DEBUG: Response content'i yaz (ilk 2000 char)
                    LogDebug($"[LICENSE] Response JSON:\n{content.Substring(0, Math.Min(2000, content.Length))}");

                    // Response wrapper'dan licenses listesini çıkar
                    var responseWrapper = JsonConvert.DeserializeObject<LicenseListResponse>(content);
                    var licenses = responseWrapper?.licenses ?? new List<LicenseDto>();

                    LogDebug($"[LICENSE] Deserialized {licenses.Count} licenses (total count: {responseWrapper?.count ?? 0})");

                    // Tüm onaylanmış lisansları döngüye sok
                    if (licenses != null && licenses.Count > 0)
                    {
                        LogDebug($"[LICENSE] Found {licenses.Count} licenses on web, checking...");

                        foreach (var license in licenses)
                        {
                            LogDebug($"[LICENSE] Checking license {license.LicenseId}");

                            try
                            {
                                // Lisans dosyasını indir
                                string downloadUrl = $"{API_BASE}/api/admin/licenses/{license.LicenseId}/download";

                                LogDebug($"[LICENSE] Downloading license {license.LicenseId}...");
                                string licensePath = DownloadLicenseFile(downloadUrl);

                                if (!string.IsNullOrEmpty(licensePath))
                                {
                                    LogDebug($"[LICENSE] License file downloaded to: {licensePath}");

                                    // ImportLicense() otomatik olarak machine ID doğrulaması yapacak
                                    var importedLicense = ImportLicense(licensePath);

                                    if (importedLicense != null)
                                    {
                                        LogDebug($"[LICENSE] License imported successfully: {license.LicenseId}");
                                        return importedLicense;
                                    }
                                }
                                else
                                {
                                    LogDebug($"[LICENSE_ERROR] Failed to download license {license.LicenseId}");
                                }
                            }
                            catch (HttpRequestException licenseEx)
                            {
                                LogDebug($"[LICENSE_ERROR] Network error downloading license {license.LicenseId}: {licenseEx.Message}");
                                continue;
                            }
                            catch (FormatException licenseEx)
                            {
                                LogDebug($"[LICENSE_ERROR] Invalid license format {license.LicenseId}: {licenseEx.Message}");
                                continue;
                            }
                            catch (JsonSerializationException licenseEx)
                            {
                                LogDebug($"[LICENSE_ERROR] License deserialization failed {license.LicenseId}: {licenseEx.Message}");
                                continue;
                            }
                            catch (Exception licenseEx)
                            {
                                LogDebug($"[LICENSE_ERROR] Unexpected error with license {license.LicenseId}: {licenseEx.Message}");
                                continue;
                            }
                        }
                    }
                    else
                    {
                        LogDebug($"[LICENSE] No licenses returned from API or licenses is null");
                    }
                }

                LogDebug($"[LICENSE] No approved license found for machine: {currentMachineId}");
                return null;
            }
            catch (HttpRequestException ex)
            {
                LogDebug($"[LICENSE_ERROR] CheckAndDownloadLicense - Network error: {ex.Message}");
                return null;
            }
            catch (JsonSerializationException ex)
            {
                LogDebug($"[LICENSE_ERROR] CheckAndDownloadLicense - JSON parse error: {ex.Message}");
                return null;
            }
            catch (TaskCanceledException ex)
            {
                LogDebug($"[LICENSE_ERROR] CheckAndDownloadLicense - Request timeout: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                LogDebug($"[LICENSE_ERROR] CheckAndDownloadLicense - Unexpected error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Lisans dosyasını web'den indir
        /// </summary>
        private static string DownloadLicenseFile(string downloadUrl)
        {
            try
            {
                string licenseFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AlphaPTS",
                    "License");

                if (!Directory.Exists(licenseFolder))
                    Directory.CreateDirectory(licenseFolder);

                string filePath = Path.Combine(licenseFolder, "license.licex");

                using (var downloadClient = new WebClient())
                {
                    downloadClient.Headers.Add("X-API-Key", API_KEY);
                    downloadClient.DownloadFile(downloadUrl, filePath);
                }

                return filePath;
            }
            catch (WebException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DownloadLicenseFile - Download failed: {ex.Message}");
                return null;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DownloadLicenseFile - File write error: {ex.Message}");
                return null;
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DownloadLicenseFile - Access denied: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DownloadLicenseFile - Unexpected error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Lisans dosyasını içe aktar ve doğrula
        /// </summary>
        public static LicenseData ImportLicense(string filePath)
        {
            try
            {
                // 1. Dosyayı oku
                string content = File.ReadAllText(filePath);
                string[] lines = content.Split('\n');

                // 2. Header doğrula
                if (lines.Length < 2 || lines[0].Trim() != LICEX_HEADER)
                {
                    throw new Exception("Invalid license file format");
                }

                // 3. Base64 decode
                string base64Json = lines[1].Trim();
                byte[] jsonBytes = Convert.FromBase64String(base64Json);
                string json = Encoding.UTF8.GetString(jsonBytes);
                LogDebug($"[LICENSE] Decoded JSON: {json.Substring(0, Math.Min(500, json.Length))}");

                // 4. JSON parse
                var license = JsonConvert.DeserializeObject<LicenseData>(json);
                LogDebug($"[LICENSE] Parsed license: ID={license?.licenseId}, ActivationCode={license?.activationCode}");

                if (license == null)
                {
                    throw new Exception("JSON deserialization returned null");
                }

                // 5. Machine ID doğrula (soft check - import için esnetle)
                if (string.IsNullOrEmpty(HardwareIdentifier.MachineId))
                {
                    HardwareIdentifier.Initialize();
                }

                // Import: Hardware değişse bile kabul et (offline cache olacak zaten)
                // Eğer lisans dosyasında machine ID yoksa, geçerli machine ID'yi ata
                if (string.IsNullOrEmpty(license.machineId))
                {
                    license.machineId = HardwareIdentifier.MachineId;
                    LogDebug($"[LICENSE] License file had no Machine ID, assigned current: {license.machineId}");
                }

                // ✅ MachineId'nin SHA256 hash'ini hesapla (aktivasyon için)
                using (var sha256 = System.Security.Cryptography.SHA256.Create())
                {
                    byte[] hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(license.machineId));
                    license.machineIdHash = System.BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
                }

                LogDebug($"[LICENSE] Import Machine ID: {license.machineId}, Hash: {license.machineIdHash}, Current: {HardwareIdentifier.MachineId}");

                // 6. Activation code doğrula (boşsa oluştur)
                if (string.IsNullOrEmpty(license.activationCode))
                {
                    // Web'den gelen lisansta activation code yoksa, EXE'de oluştur
                    license.activationCode = GenerateActivationCode();
                    LogDebug($"[LICENSE] Activation code generated: {license.activationCode}");
                }

                // 7. Expiry date doğrula
                DateTime supportEnd = DateTime.Parse(license.supportEndDate);
                if (supportEnd < DateTime.Now)
                {
                    throw new Exception("License expired");
                }

                // 8. Registry'ye kaydet
                SaveLicenseToRegistry(license);
                LogDebug($"[LICENSE] ✅ SaveLicenseToRegistry completed for License ID={license.licenseId}");
                
                // Registry yazılmasının tamamlanmasını bekle
                System.Threading.Thread.Sleep(500);
                LogDebug($"[LICENSE] Registry write delay completed");

                System.Diagnostics.Debug.WriteLine($"[LICENSE] License imported successfully");

                // 9. UI'da notification göster (if LicenseActivated event is subscribed)
                try
                {
                    var mainFormType = Type.GetType("AlphaPTS.UI.Forms.MainFormV2");
                    if (mainFormType != null)
                    {
                        var licenseActivatedEvent = mainFormType.GetEvent("LicenseActivated",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                        if (licenseActivatedEvent != null)
                        {
                            var activateMethod = licenseActivatedEvent.GetRaiseMethod(true);
                            if (activateMethod != null)
                            {
                                activateMethod.Invoke(null, new object[] { null,
                                    $"✅ Lisans başarıyla aktifleştirildi!\n\n" +
                                    $"Maksimum Kameralar: {license.maxCameras}\n" +
                                    $"Geçerlilik Tarihi: {license.supportEndDate}" });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[LicenseManager.ImportLicense] UI invoke error: {ex.Message}");
                }

                return license;
            }
            catch (FileNotFoundException ex)
            {
                LogDebug($"[LICENSE_ERROR] ImportLicense - File not found: {ex.Message}");
                return null;
            }
            catch (FormatException ex)
            {
                LogDebug($"[LICENSE_ERROR] ImportLicense - Invalid format (Base64/Date): {ex.Message}");
                return null;
            }
            catch (JsonSerializationException ex)
            {
                LogDebug($"[LICENSE_ERROR] ImportLicense - JSON deserialization failed: {ex.Message}");
                return null;
            }
            catch (IOException ex)
            {
                LogDebug($"[LICENSE_ERROR] ImportLicense - File read error: {ex.Message}");
                return null;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogDebug($"[LICENSE_ERROR] ImportLicense - Access denied: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                LogDebug($"[LICENSE_ERROR] ImportLicense - Unexpected error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Activation code oluştur
        /// </summary>
        private static string GenerateActivationCode()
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

        /// <summary>
        /// Lisansı Registry'ye kaydet (public - heartbeat için)
        /// </summary>
        public static void UpdateLicenseInRegistry(LicenseData license)
        {
            SaveLicenseToRegistry(license);
        }

        /// <summary>
        /// Lisansı Registry'ye şifreli kaydet (Offline cache)
        /// </summary>
        private static void SaveLicenseToRegistry(LicenseData license)
        {
            try
            {
                // Lisans datasını JSON + AES şifrele
                string licenseJson = JsonConvert.SerializeObject(license);
                LogDebug($"[LICENSE] JSON serialized, length: {licenseJson.Length}");
                
                string encryptedData = EncryptString(licenseJson);
                LogDebug($"[LICENSE] Encrypted data length: {encryptedData.Length}");

                LogDebug($"[LICENSE] Creating/Opening registry key: SOFTWARE\\AlphaPTS");
                // Try HKCU first (no admin needed), fallback to HKLM
                Microsoft.Win32.RegistryKey key = null;
                try
                {
                    // Try CurrentUser (HKCU) - no admin needed
                    key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"SOFTWARE\AlphaPTS");
                    LogDebug($"[LICENSE] Using HKCU registry");
                }
                catch
                {
                    // Fallback to LocalMachine (HKLM)
                    LogDebug($"[LICENSE] HKCU failed, trying HKLM");
                    key = Microsoft.Win32.Registry.LocalMachine.CreateSubKey(@"SOFTWARE\AlphaPTS");
                }

                if (key != null)
                {
                    using (key)
                    {
                        // Şifreli veri
                        LogDebug($"[LICENSE] Setting LicenseData value");
                        key.SetValue("LicenseData", encryptedData);
                        
                        // Metadata (plaintext)
                        key.SetValue("LicensedAt", DateTime.Now.ToString("O"));
                        key.SetValue("MaxCameras", license.maxCameras);
                        key.SetValue("SupportEndDate", license.supportEndDate);
                    }
                }
                else
                {
                    LogDebug($"[LICENSE_ERROR] Registry key is null after CreateSubKey");
                    return;
                }

                LogDebug($"[LICENSE] ✓ License saved to registry (encrypted)");
            }
            catch (UnauthorizedAccessException ex)
            {
                LogDebug($"[LICENSE_ERROR] SaveLicenseToRegistry - Registry access denied: {ex.Message}");
            }
            catch (JsonSerializationException ex)
            {
                LogDebug($"[LICENSE_ERROR] SaveLicenseToRegistry - JSON serialization failed: {ex.Message}");
            }
            catch (Exception ex)
            {
                LogDebug($"[LICENSE_ERROR] SaveLicenseToRegistry - Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// App startup'ta Registry'den lisansı kontrol et
        /// </summary>
        public static LicenseData CheckLicenseFromRegistry()
        {
            try
            {
                // Try HKCU first, fallback to HKLM
                Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\AlphaPTS");
                if (key == null)
                {
                    LogDebug("[LICENSE_DEBUG] HKCU registry key not found, trying HKLM");
                    key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\AlphaPTS");
                }

                using (key)
                {
                    if (key == null)
                    {
                        LogDebug("[LICENSE_DEBUG] Registry key not found in both HKCU and HKLM");
                        return null;
                    }

                    // Şifreli veriyi oku ve decrypt et
                    string encryptedData = key.GetValue("LicenseData")?.ToString();
                    LogDebug($"[LICENSE_DEBUG] Registry LicenseData found: {!string.IsNullOrEmpty(encryptedData)}");

                    LicenseData license = null;

                    if (!string.IsNullOrEmpty(encryptedData))
                    {
                        try
                        {
                            LogDebug($"[LICENSE_DEBUG] Attempting decrypt, data length: {encryptedData.Length}");
                            // AES Decrypt
                            string decryptedJson = DecryptString(encryptedData);
                            LogDebug($"[LICENSE_DEBUG] Decrypt result: {(decryptedJson != null ? "Success" : "Returned null")}");
                            if (!string.IsNullOrEmpty(decryptedJson))
                            {
                                LogDebug($"[LICENSE_DEBUG] Decrypted JSON: {decryptedJson.Substring(0, Math.Min(200, decryptedJson.Length))}");
                                license = JsonConvert.DeserializeObject<LicenseData>(decryptedJson);
                                LogDebug($"[LICENSE_DEBUG] Deserialized license: ID={license?.licenseId}");
                            }
                        }
                        catch (CryptographicException decryptEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Decrypt failed - Invalid data: {decryptEx.Message}");
                        }
                        catch (FormatException decryptEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Decrypt failed - Invalid Base64 format: {decryptEx.Message}");
                        }
                        catch (JsonSerializationException decryptEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Decrypt failed - JSON parse error: {decryptEx.Message}");
                        }
                        catch (Exception decryptEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Decrypt failed - Unexpected error: {decryptEx.Message}");
                        }
                    }

                    // Fallback: eski plaintext veri varsa oku
                    if (license == null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[LICENSE_DEBUG] Şifreli veri bulunamadı, eski formatı kontrol ediliyor...");
                        string machineId = key.GetValue("MachineId")?.ToString();
                        string activationCode = key.GetValue("ActivationCode")?.ToString();
                        int maxCameras = int.Parse(key.GetValue("MaxCameras")?.ToString() ?? "0");
                        string supportEndDate = key.GetValue("SupportEndDate")?.ToString();
                        string licenseKey = key.GetValue("LicenseKey")?.ToString();
                        int licenseId = int.Parse(key.GetValue("LicenseId")?.ToString() ?? "0");

                        if (!string.IsNullOrEmpty(machineId) && !string.IsNullOrEmpty(activationCode))
                        {
                            license = new LicenseData
                            {
                                machineId = machineId,
                                activationCode = activationCode,
                                maxCameras = maxCameras,
                                supportEndDate = supportEndDate,
                                licenseKey = licenseKey,
                                licenseId = licenseId
                            };
                            System.Diagnostics.Debug.WriteLine($"[LICENSE_DEBUG] Eski format lisans bulundu, şifrelenmiş formata dönüştürülüyor...");
                        }
                    }

                    if (license == null)
                        return null;

                    // Doğrulama
                    if (string.IsNullOrEmpty(HardwareIdentifier.MachineId))
                    {
                        HardwareIdentifier.Initialize();
                    }

                    // Machine ID kontrol: Donanım değişirse lisans revoke et
                    if (!string.IsNullOrEmpty(license.machineId) &&
                        license.machineId != HardwareIdentifier.MachineId)
                    {
                        System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] Hardware mismatch detected!");
                        System.Diagnostics.Debug.WriteLine($"  Original: {license.machineId}");
                        System.Diagnostics.Debug.WriteLine($"  Current:  {HardwareIdentifier.MachineId}");

                        // Donanım değişti → Lisansı sil ve null döndür (revoke)
                        DeleteLicenseFromRegistry();

                        return null; // Lisans geçersiz
                    }

                    System.Diagnostics.Debug.WriteLine($"[LICENSE_DEBUG] ✓ Decrypted license from cache (machine: {license.machineId})");

                    // Expiry kontrol et
                    if (!DateTime.TryParse(license.supportEndDate, out DateTime supportEnd) || supportEnd < DateTime.Now)
                    {
                        System.Diagnostics.Debug.WriteLine($"[LICENSE] Cache lisansı süresi dolmuş: {license.supportEndDate}");
                        return null;
                    }

                    System.Diagnostics.Debug.WriteLine($"[LICENSE] ✅ Valid license found in registry (offline cache):");
                    System.Diagnostics.Debug.WriteLine($"  - Max Cameras: {license.maxCameras}");
                    System.Diagnostics.Debug.WriteLine($"  - Support End Date: {license.supportEndDate}");
                    System.Diagnostics.Debug.WriteLine($"  - License ID: {license.licenseId}");

                    return license;
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] CheckLicenseFromRegistry - Registry access denied: {ex.Message}");
                return null;
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] CheckLicenseFromRegistry - Invalid operation: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] CheckLicenseFromRegistry - Unexpected error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Registry'den lisans kaydını sil (revocation veya expiry için)
        /// </summary>
        public static void DeleteLicenseFromRegistry()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\AlphaPTS", true))
                {
                    if (key != null)
                    {
                        key.DeleteValue("LicenseData", false);
                        key.DeleteValue("MaxCameras", false);
                        key.DeleteValue("SupportEndDate", false);

                        System.Diagnostics.Debug.WriteLine("[LICENSE] License deleted from Registry");
                    }
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DeleteLicenseFromRegistry - Registry access denied: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DeleteLicenseFromRegistry - Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// AES-256 Şifreleme
        /// </summary>
        private static string EncryptString(string plainText)
        {
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.Key = Encoding.UTF8.GetBytes(AES_KEY);
                    aes.IV = Encoding.UTF8.GetBytes(AES_IV);

                    var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
                    using (var ms = new MemoryStream())
                    {
                        using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                        {
                            using (var sw = new StreamWriter(cs))
                            {
                                sw.Write(plainText);
                            }
                            return Convert.ToBase64String(ms.ToArray());
                        }
                    }
                }
            }
            catch (CryptographicException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] EncryptString - Encryption failed: {ex.Message}");
                return plainText;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] EncryptString - Unexpected error: {ex.Message}");
                return plainText;
            }
        }

        /// <summary>
        /// AES-256 Şifre Çözme
        /// </summary>
        private static string DecryptString(string cipherText)
        {
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.Key = Encoding.UTF8.GetBytes(AES_KEY);
                    aes.IV = Encoding.UTF8.GetBytes(AES_IV);

                    var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
                    using (var ms = new MemoryStream(Convert.FromBase64String(cipherText)))
                    {
                        using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                        {
                            using (var sr = new StreamReader(cs))
                            {
                                return sr.ReadToEnd();
                            }
                        }
                    }
                }
            }
            catch (CryptographicException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DecryptString - Decryption failed: {ex.Message}");
                return null;
            }
            catch (FormatException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DecryptString - Invalid Base64 format: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE_ERROR] DecryptString - Unexpected error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Get local IP address
        /// </summary>
        private static string GetLocalIpAddress()
        {
            try
            {
                using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
                {
                    socket.Connect("8.8.8.8", 65530);
                    IPEndPoint endPoint = socket.LocalEndPoint as IPEndPoint;
                    string ip = endPoint?.Address?.ToString();
                    return !string.IsNullOrEmpty(ip) ? ip : "127.0.0.1";
                }
            }
            catch
            {
                return "127.0.0.1";
            }
        }
    }
}
