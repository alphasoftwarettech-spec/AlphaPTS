using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using AlphaPTS.License;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2 : Form
    {
        /// <summary>
        /// Startup'ta lisans durumunu kontrol et ve web'den otomatik indir
        /// </summary>
        private void CheckLicenseStatus()
        {
            try
            {
                // Hardware ID oluştur
                if (string.IsNullOrEmpty(AlphaPTS.License.HardwareIdentifier.MachineId))
                {
                    AlphaPTS.License.HardwareIdentifier.Initialize();
                }

                // Registry'den lisans kontrol et
                var license = AlphaPTS.License.LicenseManager.CheckLicenseFromRegistry();

                if (license != null)
                {
                    // ✅ Geçerli lisans var (Registry cache'den)
                    _logger?.Info(
                        $"[STARTUP] License found in registry: MaxCameras={license.maxCameras}, " +
                        $"Expires={license.supportEndDate}");
                    
                    // İnternet varsa web'e doğrulama kontrol yap (iptal/süresi dolmuş mu diye)
                    // Internet yoksa çevrimdışı modda Registry lisansını kullan
                    VerifyLicenseOnlineAtStartup(license);
                    return;
                }

                // ❌ Registry'de lisans yok - İnternet varsa API'den otomatik al
                _logger?.Warning("[STARTUP] No valid license found in registry, attempting to download...");

                string machineId = AlphaPTS.License.HardwareIdentifier.MachineId;

                try
                {
                    // Senkron lisans indirme (startup'ta bir kere, 15 sn timeout)
                    using (var client = new System.Net.Http.HttpClient())
                    {
                        client.Timeout = TimeSpan.FromSeconds(15);
                        string apiUrl = $"http://193.111.77.225:5008/api/license/by-machine/{machineId}";
                        
                        var response = client.GetAsync(apiUrl).Result;
                        
                        if (response.IsSuccessStatusCode)
                        {
                            string json = response.Content.ReadAsStringAsync().Result;
                            var newLicense = Newtonsoft.Json.JsonConvert.DeserializeObject<AlphaPTS.License.LicenseData>(json);
                            
                            if (newLicense != null)
                            {
                                // Registry'ye kaydet
                                AlphaPTS.License.LicenseManager.UpdateLicenseInRegistry(newLicense);
                                _logger?.Info($"[STARTUP] License downloaded from API and saved: MaxCameras={newLicense.maxCameras}");
                                return;
                            }
                        }
                        else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                        {
                            _logger?.Warning("[STARTUP] No license found for this machine in API");
                        }
                        else
                        {
                            _logger?.Warning($"[STARTUP] License API returned: {response.StatusCode}");
                        }
                    }
                }
                catch (System.Net.Http.HttpRequestException ex)
                {
                    _logger?.Warning($"[STARTUP] License API unavailable (offline mode): {ex.Message}");
                }
                catch (TaskCanceledException ex)
                {
                    _logger?.Warning($"[STARTUP] License API timeout (offline mode): {ex.Message}");
                }

                // Lisans bulunamadı ve internet yok - demo mode
                _logger?.Warning("[STARTUP] Running in demo mode (no valid license)");
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                _logger?.Error($"[STARTUP] License API HTTP error: {ex.Message}");
                // Hata durumunda da devam et
            }
            catch (TaskCanceledException ex)
            {
                _logger?.Error($"[STARTUP] License API timeout: {ex.Message}");
                // Hata durumunda da devam et
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                _logger?.Error($"[STARTUP] License SQL error: {ex.Message}");
                // Hata durumunda da devam et
            }
            catch (System.IO.IOException ex)
            {
                _logger?.Error($"[STARTUP] License IO error: {ex.Message}");
                // Hata durumunda da devam et
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[STARTUP] License invalid operation: {ex.Message}");
                // Hata durumunda da devam et
            }
            catch (Exception ex)
            {
                _logger?.Error($"[STARTUP] License check failed: {ex.Message}");
                // Hata durumunda da devam et
            }
        }

        /// <summary>
        /// Startup'ta Registry'deki lisansı web'e karşı kontrol et (iptal/süresi dolmuş mu diye)
        /// </summary>
        private async void VerifyLicenseOnlineAtStartup(AlphaPTS.License.LicenseData license)
        {
            using (var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(10) })
            {
                try
                {
                    string apiUrl = "http://193.111.77.225:5008/api/license/heartbeat";
                    string machineId = AlphaPTS.License.HardwareIdentifier.MachineId;

                    // Request body (minimal: licenseKey + machineId)
                    string jsonBody = $"{{\"licenseKey\":\"{license.licenseKey}\",\"machineId\":\"{machineId}\"}}";

                    var request = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, apiUrl);
                    request.Content = new System.Net.Http.StringContent(
                        jsonBody,
                        System.Text.Encoding.UTF8,
                        "application/json"
                    );

                    var response = await client.SendAsync(request);

                    if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        // Lisans iptal edildi
                        AlphaPTS.License.LicenseManager.DeleteLicenseFromRegistry();
                        
                        MessageBox.Show(
                            "Lisanınız yönetici tarafından iptal edilmiştir.\n\nSistem kapatılacaktır.",
                            "⚠️ Lisans İptali",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        );
                        
                        this.Close();
                    }
                    else if (!response.IsSuccessStatusCode)
                    {
                        // API error - offline mode devam et
                    }
                }
                catch (System.Net.Http.HttpRequestException ex)
                {
                    // Network error - offline mode devam et
                    _logger?.Debug($"[HEARTBEAT] Network error: {ex.Message}");
                }
                catch (TaskCanceledException ex)
                {
                    // Timeout - offline mode devam et
                    _logger?.Debug($"[HEARTBEAT] Timeout: {ex.Message}");
                }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    // SQL error - offline mode devam et
                    _logger?.Debug($"[HEARTBEAT] SQL error: {ex.Message}");
                }
                catch (System.IO.IOException ex)
                {
                    // IO error - offline mode devam et
                    _logger?.Debug($"[HEARTBEAT] IO error: {ex.Message}");
                }
                catch (InvalidOperationException ex)
                {
                    // Invalid operation - offline mode devam et
                    _logger?.Debug($"[HEARTBEAT] Invalid operation: {ex.Message}");
                }
                catch (Exception ex)
                {
                    // Other error - offline mode devam et
                    _logger?.Debug($"[HEARTBEAT] Error: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Lisans dosyasını direkt oluşturur (form açılmaz)
        /// </summary>
        private void CreateLicenseFile()
        {
            try
            {
                // Otomatik parametreler
                string deviceId = GetDeviceUniqueId();
                string licenseKey = "LICENSE_" + Guid.NewGuid().ToString("N").Substring(0, 12);
                
                // Dosyayı oluştur
                string filePath = LicenseGenerator.CreateLicenseFile(
                    licenseKey,
                    1001,
                    Environment.UserName,
                    "AlphaPTS",
                    "admin@alphaptps.com",
                    4,
                    DateTime.Now.AddYears(1),
                    deviceId
                );

                MessageBox.Show(
                    $"✅ Lisans dosyası oluşturuldu!\n\n{filePath}",
                    "Başarılı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                UpdateStatus($"✅ Lisans: {filePath}");
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show($"❌ Dosya hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show($"❌ Yetki hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show($"❌ SQL hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ObjectDisposedException ex)
            {
                MessageBox.Show($"❌ Object disposed: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"❌ Geçersiz işlem: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Cihazın unique ID'sini alır (MachineGuid + MAC Address)
        /// </summary>
        private string GetDeviceUniqueId()
        {
           try
           {
               // Windows MachineGuid'i al
               string machineGuid = Microsoft.Win32.Registry.LocalMachine
                   .OpenSubKey(@"SOFTWARE\Microsoft\Cryptography")
                   ?.GetValue("MachineGuid")
                   ?.ToString() ?? "UNKNOWN";

               // MAC Address'i al
               string macAddress = GetMacAddress();

               // Kombinleş ve hash et
               string combined = machineGuid + macAddress;
               using (var sha = System.Security.Cryptography.SHA256.Create())
               {
                   byte[] hashedBytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(combined));
                   return System.BitConverter.ToString(hashedBytes).Replace("-", "").Substring(0, 32);
               }
           }
           catch
           {
               return "DEVICE_" + Guid.NewGuid().ToString("N").Substring(0, 16);
           }
        }

        /// <summary>
        /// İlk aktif ağ adaptörünün MAC Address'ini alır
        /// </summary>
        private string GetMacAddress()
        {
            try
            {
                var nics = NetworkInterface.GetAllNetworkInterfaces();
                var mac = System.Linq.Enumerable.FirstOrDefault(nics, n => n.OperationalStatus == OperationalStatus.Up);
                if (mac != null)
                    return mac.GetPhysicalAddress().ToString();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MAC_ADDRESS_ERROR] {ex.Message}");
            }
            return "NOMAC";
        }
    }
}
