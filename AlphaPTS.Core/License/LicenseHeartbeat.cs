using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace AlphaPTS.License
{
    /// <summary>
    /// License verification in background
    /// Checks with API once every 24 hours
    /// </summary>
    public class LicenseHeartbeat
    {
        private static readonly Lazy<LicenseHeartbeat> Instance = 
            new Lazy<LicenseHeartbeat>(() => new LicenseHeartbeat());

        public static LicenseHeartbeat Current => Instance.Value;

        private Thread _heartbeatThread;
        private volatile bool _isRunning = false;
        // TEST: 60 seconds (normal: 24 * 60 * 60 * 1000 = 24 hours)
        private readonly int _checkIntervalMs = 60 * 1000; // 60 seconds
        private DateTime _lastCheckTime = DateTime.MinValue;

        private readonly RetryPolicy _retryPolicy = new RetryPolicy
        {
            MaxRetries = 3,
            InitialDelayMs = 2000,
            TimeoutMs = 30000
        };

        public event EventHandler<LicenseHeartbeatEventArgs> HeartbeatComplete;
        public event EventHandler<LicenseHeartbeatErrorEventArgs> HeartbeatError;

        public bool IsRunning => _isRunning;

        /// <summary>
        /// Start heartbeat thread
        /// </summary>
        public void Start()
        {
            if (_isRunning)
            {
                LicenseLogger.LogWarning("[HEARTBEAT] Already running");
                return;
            }

            _isRunning = true;
            _heartbeatThread = new Thread(HeartbeatWorker)
            {
                IsBackground = true,
                Name = "LicenseHeartbeat",
                Priority = ThreadPriority.BelowNormal
            };

            _heartbeatThread.Start();
            LicenseLogger.LogInfo("[HEARTBEAT] Started");
        }

        /// <summary>
        /// Stop heartbeat thread
        /// </summary>
        public void Stop()
        {
            if (!_isRunning)
                return;

            _isRunning = false;

            if (_heartbeatThread != null && _heartbeatThread.IsAlive)
            {
                _heartbeatThread.Join(TimeSpan.FromSeconds(5));
            }

            LicenseLogger.LogInfo("[HEARTBEAT] Stopped");
        }

        private void HeartbeatWorker()
        {
            try
            {
                while (_isRunning)
                {
                    try
                    {
                        // First check should happen immediately
                        if (_lastCheckTime == DateTime.MinValue)
                        {
                            PerformCheck();
                        }
                        else if (DateTime.Now - _lastCheckTime >= TimeSpan.FromMilliseconds(_checkIntervalMs))
                        {
                            PerformCheck();
                        }

                        // Check every 30 seconds (for testing)
                        Thread.Sleep(30 * 1000);
                    }
                    catch (ThreadInterruptedException)
                    {
                        break;
                    }
                    catch (InvalidOperationException ex)
                    {
                        LicenseLogger.LogError("[HEARTBEAT] Worker thread invalid operation", ex);
                        HeartbeatError?.Invoke(this, new LicenseHeartbeatErrorEventArgs { Exception = ex });
                        Thread.Sleep(5000);
                    }
                    catch (Exception ex)
                    {
                        LicenseLogger.LogError("[HEARTBEAT] Worker thread unexpected error", ex);
                        HeartbeatError?.Invoke(this, new LicenseHeartbeatErrorEventArgs { Exception = ex });
                        Thread.Sleep(5000); // Wait 5 seconds and continue
                    }
                }
            }
            finally
            {
                LicenseLogger.LogDebug("[HEARTBEAT] Worker thread ended");
            }
        }

        private void PerformCheck()
        {
            try
            {
                LicenseLogger.LogInfo("[HEARTBEAT_CHECK] Starting verification");
                _lastCheckTime = DateTime.Now;

                // Check license from Registry
                var license = LicenseManager.CheckLicenseFromRegistry();
                if (license == null)
                {
                    LicenseLogger.LogWarning("[HEARTBEAT_CHECK] No valid license in Registry");
                    HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                    { 
                        Success = false, 
                        Message = "No license in Registry" 
                    });
                    return;
                }

                // Check if license expired
                if (DateTime.Parse(license.supportEndDate) < DateTime.Now)
                {
                    LicenseLogger.LogWarning($"[HEARTBEAT_CHECK] License expired on {license.supportEndDate}");
                    HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                    { 
                        Success = false, 
                        Message = "License expired",
                        IsExpired = true
                    });
                    return;
                }

                // Send heartbeat to API (with retry)
                VerifyLicenseOnline(license);
            }
            catch (FormatException ex)
            {
                LicenseLogger.LogError("[HEARTBEAT_CHECK] Date format error", ex);
                HeartbeatError?.Invoke(this, new LicenseHeartbeatErrorEventArgs { Exception = ex });
            }
            catch (NullReferenceException ex)
            {
                LicenseLogger.LogError("[HEARTBEAT_CHECK] Null reference error", ex);
                HeartbeatError?.Invoke(this, new LicenseHeartbeatErrorEventArgs { Exception = ex });
            }
            catch (Exception ex)
            {
                LicenseLogger.LogError("[HEARTBEAT_CHECK] Unexpected error", ex);
                HeartbeatError?.Invoke(this, new LicenseHeartbeatErrorEventArgs { Exception = ex });
            }
        }

        private void VerifyLicenseOnline(LicenseData license)
        {
            try
            {
                // Validate license data before sending
                if (license == null || string.IsNullOrEmpty(license.licenseKey))
                {
                    LicenseLogger.LogWarning("[HEARTBEAT_CHECK] License data invalid: licenseKey is empty");
                    HandleOfflineMode();
                    return;
                }

                _retryPolicy.ExecuteAsync(async () =>
                {
                    using (HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) })
                    {
                        // License server heartbeat endpoint
                        string apiUrl = "http://license.alphasystemtech.com/api/license/heartbeat";
                        string machineId = HardwareIdentifier.MachineId;

                        // MachineId SHA256 hash'i
                        string machineIdHash;
                        using (var sha256 = System.Security.Cryptography.SHA256.Create())
                        {
                            byte[] hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(machineId));
                            machineIdHash = System.BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
                        }

                        // Request body: all required heartbeat fields
                        var heartbeatRequest = new
                        {
                            licenseKey = license.licenseKey,
                            machineId = machineId,
                            machineIdHash = machineIdHash,
                            ipAddress = GetLocalIpAddress(),
                            osInfo = $"{Environment.OSVersion.Platform} {Environment.OSVersion.VersionString}",
                            appVersion = HardwareIdentifier.GetApplicationVersion(),
                            deviceName = Environment.MachineName
                        };

                        string requestBody = JsonConvert.SerializeObject(heartbeatRequest);
                        LicenseLogger.LogDebug($"[HEARTBEAT_CHECK] Request to {apiUrl}: {requestBody}");

                        var request = new HttpRequestMessage(HttpMethod.Post, apiUrl);
                        request.Content = new StringContent(
                            requestBody,
                            System.Text.Encoding.UTF8,
                            "application/json"
                        );

                        HttpResponseMessage response = await client.SendAsync(request);
                        string responseBody = await response.Content.ReadAsStringAsync();
                        LicenseLogger.LogDebug($"[HEARTBEAT_CHECK] Response: {response.StatusCode} - {responseBody}");

                        if (response.IsSuccessStatusCode)
                         {
                              LicenseLogger.LogInfo("[HEARTBEAT_CHECK] Online verification successful");
                             
                             // Web'den yeni lisans dosyasını download et ve registry'ye kaydet
                             try
                             {
                                 var responseJson = await response.Content.ReadAsStringAsync();
                                 var responseData = JsonConvert.DeserializeObject<dynamic>(responseJson);
                                 
                                 // Yeni lisans detaylarını al
                                 if (responseData != null && responseData["licenseData"] != null)
                                 {
                                     var newLicenseJson = JsonConvert.SerializeObject(responseData["licenseData"]);
                                     var newLicense = JsonConvert.DeserializeObject<LicenseData>(newLicenseJson);
                                     
                                     if (newLicense != null)
                                     {
                                         // Registry'ye kaydet
                                         LicenseManager.UpdateLicenseInRegistry(newLicense);
                                         LicenseLogger.LogInfo("[HEARTBEAT_CHECK] License updated in Registry from server response");
                                     }
                                 }
                             }
                             catch (JsonSerializationException updateEx)
                             {
                                 LicenseLogger.LogWarning($"[HEARTBEAT_CHECK] License JSON parsing failed: {updateEx.Message}");
                             }
                             catch (NullReferenceException updateEx)
                             {
                                 LicenseLogger.LogWarning($"[HEARTBEAT_CHECK] License data missing from response: {updateEx.Message}");
                             }
                             catch (Exception updateEx)
                             {
                                 LicenseLogger.LogWarning($"[HEARTBEAT_CHECK] Could not update license from response: {updateEx.Message}");
                             }
                             
                             HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                             { 
                                 Success = true, 
                                 Message = "License verified online" 
                             });
                         }
                        else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                        {
                            LicenseLogger.LogWarning("[HEARTBEAT_CHECK] License revoked by admin");
                            HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                            { 
                                Success = false, 
                                Message = "License revoked",
                                IsRevoked = true
                            });
                        }
                        else
                        {
                            throw new Exception($"API returned {response.StatusCode}");
                        }
                    }
                }, "OnlineLicenseVerification").Wait();
            }
            catch (HttpRequestException ex)
            {
                // Network error - try offline mode
                LicenseLogger.LogWarning($"[HEARTBEAT_CHECK] Network error during online verification: {ex.Message}");
                HandleOfflineMode();
            }
            catch (TaskCanceledException ex)
            {
                // Timeout - try offline mode
                LicenseLogger.LogWarning($"[HEARTBEAT_CHECK] Request timeout during online verification: {ex.Message}");
                HandleOfflineMode();
            }
            catch (Exception ex)
            {
                // Internet not available or API error -> offline mode continues
                LicenseLogger.LogWarning($"[HEARTBEAT_CHECK] Online verification failed: {ex.Message}");
                HandleOfflineMode();
            }
        }

        private void HandleOfflineMode()
            {
                try
                {
                    var cachedLicense = LicenseManager.CheckLicenseFromRegistry();
                    if (cachedLicense != null)
                    {
                        // Cache geçerli mi?
                        if (DateTime.Parse(cachedLicense.supportEndDate) >= DateTime.Now)
                        {
                            LicenseLogger.LogInfo("[HEARTBEAT_CHECK] Offline mode: Using cached license");
                            HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                            { 
                                Success = true, 
                                Message = "License verified from cache (offline mode)" 
                            });
                        }
                        else
                        {
                            LicenseLogger.LogWarning("[HEARTBEAT_CHECK] Offline mode: Cached license expired");
                            HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                            { 
                                Success = false, 
                                Message = "Cached license expired",
                                IsExpired = true
                            });
                        }
                    }
                    else
                    {
                        LicenseLogger.LogWarning("[HEARTBEAT_CHECK] Offline mode: No cached license found");
                        HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                        { 
                            Success = false,
                            Message = "No cached license in offline mode" 
                        });
                    }
                }
                catch (FormatException cacheEx)
                {
                    LicenseLogger.LogError("[HEARTBEAT_CHECK] Offline mode date format error", cacheEx);
                    HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                    { 
                        Success = false, 
                        Message = "Offline mode error" 
                    });
                }
                catch (Exception cacheEx)
                {
                    LicenseLogger.LogError("[HEARTBEAT_CHECK] Offline mode cache check error", cacheEx);
                    HeartbeatComplete?.Invoke(this, new LicenseHeartbeatEventArgs 
                    { 
                        Success = false, 
                        Message = "Offline mode error" 
                    });
                }
            }

        /// <summary>
        /// Trigger immediate check (for testing)
        /// </summary>
        public void TriggerImmediateCheck()
        {
            _lastCheckTime = DateTime.MinValue;
            LicenseLogger.LogDebug("[HEARTBEAT] Immediate check triggered");
        }

        /// <summary>
        /// Get last check time
        /// </summary>
        public DateTime GetLastCheckTime() => _lastCheckTime;

        /// <summary>
        /// Get next check time
        /// </summary>
        public DateTime GetNextCheckTime() => _lastCheckTime.AddMilliseconds(_checkIntervalMs);

        /// <summary>
        /// Get local IP address
        /// </summary>
        private string GetLocalIpAddress()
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
                // Fallback to localhost
                return "127.0.0.1";
            }
        }
    }

    // Event args
    public class LicenseHeartbeatEventArgs : EventArgs
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public bool IsExpired { get; set; }
        public bool IsRevoked { get; set; }
    }

    public class LicenseHeartbeatErrorEventArgs : EventArgs
    {
        public Exception Exception { get; set; }
    }
}
