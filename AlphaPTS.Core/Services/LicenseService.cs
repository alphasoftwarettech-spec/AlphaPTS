using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Net.Http;

namespace AlphaPTS.Services
{
    /// <summary>
    /// License yönetimi: Validation, Local Cache, Server Sync
    /// Offline 1.5 yıl geçerli, internet gelince sessizce sync
    /// </summary>
    public class LicenseService
    {
        private readonly string _licenseFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "AlphaPTS", "license.lic");

        private readonly string _licenseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "AlphaPTS");

        private readonly HttpClient _httpClient;
        private readonly string _serverUrl;
        private LicenseData _cachedLicense;

        public event EventHandler<string> OnLicenseStatusChanged;
        public event EventHandler<Exception> OnError;

        public LicenseService(string serverUrl = "http://license.alphasystemtech.com")
        {
            _serverUrl = serverUrl;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        }

        /// <summary>
        /// License dosyasını (.licex) yükle ve doğrula
        /// </summary>
        public bool LoadLicense(string licenseFilePath = null)
        {
            try
            {
                string filePath = licenseFilePath ?? _licenseFilePath;

                if (!File.Exists(filePath))
                {
                    System.Diagnostics.Debug.WriteLine("[LICENSE] License dosyası bulunamadı");
                    return false;
                }

                // Dosyayı oku
                string encryptedContent = File.ReadAllText(filePath);

                // Decrypt et (AES)
                string decryptedJson = DecryptLicense(encryptedContent);

                // JSON parse et
                _cachedLicense = JsonConvert.DeserializeObject<LicenseData>(decryptedJson);

                // Signature doğrula
                if (!VerifyLicenseSignature(_cachedLicense))
                {
                    System.Diagnostics.Debug.WriteLine("[LICENSE] Signature doğrulama başarısız");
                    return false;
                }

                System.Diagnostics.Debug.WriteLine($"[LICENSE] License yüklendi: {_cachedLicense.Licensee}");
                return true;
            }
            catch (FileNotFoundException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE ERROR] License file not found: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
            catch (FormatException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE ERROR] Invalid format (Base64/Decrypt): {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
            catch (JsonSerializationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE ERROR] JSON deserialization failed: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE ERROR] Unexpected error: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// License'ın geçerli olup olmadığını kontrol et (Offline + Online)
        /// </summary>
        public async Task<LicenseValidationResult> ValidateLicenseAsync()
        {
            if (_cachedLicense == null)
            {
                return new LicenseValidationResult
                {
                    IsValid = false,
                    Reason = "License yüklenmemiş"
                };
            }

            // Önce local'de kontrol et
            var localResult = ValidateLocalLicense();
            if (!localResult.IsValid && localResult.Reason.Contains("Grace"))
            {
                return localResult; // Grace period bitmiş, offline'da geçersiz
            }

            // İnternet varsa server'dan kontrol et (non-blocking)
            try
            {
                var serverResult = await ValidateLicenseFromServerAsync();
                if (serverResult.IsValid)
                {
                    // Başarılı, cache'i güncelle
                    UpdateLocalCache(serverResult);
                    return serverResult;
                }
                else
                {
                    // Server geçersiz dedi, cache sil
                    DeleteLicenseCache();
                    return serverResult;
                }
            }
            catch (HttpRequestException ex)
            {
                // İnternet yok, local cache kullan
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Server network error - using local cache: {ex.Message}");
                return localResult;
            }
            catch (TaskCanceledException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Server validation timeout - using local cache: {ex.Message}");
                return localResult;
            }
        }

        /// <summary>
        /// Local cache'te license doğrula
        /// </summary>
        private LicenseValidationResult ValidateLocalLicense()
        {
            if (_cachedLicense == null)
                return new LicenseValidationResult { IsValid = false, Reason = "License yüklenmemiş" };

            var now = DateTime.UtcNow;

            // Status kontrol et
            if (_cachedLicense.Status != "active")
            {
                return new LicenseValidationResult
                {
                    IsValid = false,
                    Reason = $"License status: {_cachedLicense.Status}"
                };
            }

            // Expiry kontrol et
            if (now > _cachedLicense.LocalExpiryDate)
            {
                return new LicenseValidationResult
                {
                    IsValid = false,
                    Reason = "Grace period süresi doldu (1.5 yıl), lütfen internete bağlanın"
                };
            }

            // Server expiry geçmişse warning göster ama çalışmaya devam et
            if (now > _cachedLicense.ServerExpiryDate)
            {
                return new LicenseValidationResult
                {
                    IsValid = true,
                    Reason = "Grace Period: Server expiry geçmiş ama offline çalışıyor",
                    IsWarning = true
                };
            }

            return new LicenseValidationResult
            {
                IsValid = true,
                Reason = "Lisans geçerli"
            };
        }

        /// <summary>
        /// Server'dan license doğrula (HTTP API)
        /// </summary>
        private async Task<LicenseValidationResult> ValidateLicenseFromServerAsync()
        {
            try
            {
                var payload = new
                {
                    licenseKey = _cachedLicense.LicenseKey,
                    hardwareId = _cachedLicense.HardwareId,
                    customerId = _cachedLicense.CustomerId
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync($"{_serverUrl}/api/licenses/validate", content);

                if (!response.IsSuccessStatusCode)
                {
                    return new LicenseValidationResult
                    {
                        IsValid = false,
                        Reason = $"Server hatası: {response.StatusCode}"
                    };
                }

                var responseContent = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<dynamic>(responseContent);

                if (result["status"] == "active")
                {
                    return new LicenseValidationResult
                    {
                        IsValid = true,
                        Reason = "Server onayladı",
                        ServerExpiryDate = DateTime.Parse(result["expiryDate"].ToString())
                    };
                }
                else
                {
                    return new LicenseValidationResult
                    {
                        IsValid = false,
                        Reason = $"Server: {result["status"]}"
                    };
                }
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Server network error: {ex.Message}");
                throw;
            }
            catch (JsonSerializationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Server response JSON error: {ex.Message}");
                throw;
            }
            catch (TaskCanceledException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Server validation timeout: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Unexpected server validation error: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Local cache güncelle
        /// </summary>
        private void UpdateLocalCache(LicenseValidationResult serverResult)
        {
            try
            {
                if (_cachedLicense == null) return;

                _cachedLicense.LastVerifiedDate = DateTime.UtcNow;
                
                if (serverResult.ServerExpiryDate.HasValue)
                {
                    _cachedLicense.ServerExpiryDate = serverResult.ServerExpiryDate.Value;
                    // Local expiry'yi 1.5 yıl sonra set et
                    _cachedLicense.LocalExpiryDate = serverResult.ServerExpiryDate.Value.AddMonths(18);
                }

                SaveLicenseToFile();
                OnLicenseStatusChanged?.Invoke(this, "Lisans güncellendi");
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Cache update - File write error: {ex.Message}");
            }
            catch (JsonSerializationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Cache update - Serialization error: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE] Cache update - Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// License dosyasını şifrele ve kaydet
        /// </summary>
        public bool SaveLicenseToFile()
        {
            try
            {
                if (_cachedLicense == null) return false;

                if (!Directory.Exists(_licenseDir))
                    Directory.CreateDirectory(_licenseDir);

                string json = JsonConvert.SerializeObject(_cachedLicense);
                string encrypted = EncryptLicense(json);

                File.WriteAllText(_licenseFilePath, encrypted);
                System.Diagnostics.Debug.WriteLine("[LICENSE] Lisans dosyası kaydedildi");
                return true;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE SAVE ERROR] File write error: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE SAVE ERROR] Access denied: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
            catch (JsonSerializationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE SAVE ERROR] Serialization failed: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE SAVE ERROR] Unexpected error: {ex.Message}");
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// Local cache sil
        /// </summary>
        private void DeleteLicenseCache()
        {
            try
            {
                if (File.Exists(_licenseFilePath))
                {
                    File.Delete(_licenseFilePath);
                    _cachedLicense = null;
                    System.Diagnostics.Debug.WriteLine("[LICENSE] Cache silindi");
                }
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE DELETE ERROR] File delete error: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE DELETE ERROR] Access denied: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LICENSE DELETE ERROR] Unexpected error: {ex.Message}");
            }
        }

        /// <summary>
        /// License'ı AES ile şifrele
        /// </summary>
        private string EncryptLicense(string plainText)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes("AlphaPTSLicense1AlphaPTSLicense1"); // 32 byte = 256 bit
                aes.IV = Encoding.UTF8.GetBytes("AlphaPTSLicense1"); // 16 byte = 128 bit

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

        /// <summary>
        /// License'ı AES ile decrypt et
        /// </summary>
        private string DecryptLicense(string cipherText)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes("AlphaPTSLicense1AlphaPTSLicense1");
                aes.IV = Encoding.UTF8.GetBytes("AlphaPTSLicense1");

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

        /// <summary>
        /// License signature doğrula (RSA)
        /// </summary>
        private bool VerifyLicenseSignature(LicenseData license)
        {
            // TODO: Web sitesinden public key al ve doğrula
            // Şu an skip, server tarafında RSA imzalama yapılacak
            return true;
        }

        public LicenseData GetCurrentLicense() => _cachedLicense;
    }

    /// <summary>
    /// License dosyasının içeriği (.licex formatı)
    /// </summary>
    public class LicenseData
    {
        [JsonProperty("customerId")]
        public string CustomerId { get; set; }

        [JsonProperty("licensee")]
        public string Licensee { get; set; }

        [JsonProperty("licenseKey")]
        public string LicenseKey { get; set; }

        [JsonProperty("lastVerifiedDate")]
        public DateTime LastVerifiedDate { get; set; }

        [JsonProperty("localExpiryDate")]
        public DateTime LocalExpiryDate { get; set; } // Offline 1.5 yıl geçerli

        [JsonProperty("serverExpiryDate")]
        public DateTime ServerExpiryDate { get; set; } // Server expiry

        [JsonProperty("hardwareId")]
        public string HardwareId { get; set; }

        [JsonProperty("features")]
        public string[] Features { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; } // active, inactive, expired, suspended

        [JsonProperty("signature")]
        public string Signature { get; set; } // RSA signature

        [JsonProperty("lastSyncTime")]
        public DateTime LastSyncTime { get; set; }
    }

    /// <summary>
    /// License validation sonucu
    /// </summary>
    public class LicenseValidationResult
    {
        public bool IsValid { get; set; }
        public string Reason { get; set; }
        public bool IsWarning { get; set; }
        public DateTime? ServerExpiryDate { get; set; }
    }
}
