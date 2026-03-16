using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace AlphaPTS.License
{
    public static class HardwareIdentifier
    {
        public static string MachineId { get; private set; }
        public static bool IsVirtualMachine { get; private set; }

        /// <summary>
        /// MachineId üret (WMI ve sistem bilgilerinden)
        /// </summary>
        public static void Initialize()
        {
            try
            {
                // Sanal makine kontrolü
                IsVirtualMachine = DetectVirtualMachine();
                if (IsVirtualMachine)
                {
                    Debug.WriteLine($"[HW_ID] ⚠️ VIRTUAL MACHINE DETECTED - LICENSE REVOKED");
                    // Sanal makinede çalıştırılırsa lisansı revoke et
                    try
                    {
                        AlphaPTS.License.LicenseManager.DeleteLicenseFromRegistry();
                        Debug.WriteLine($"[HW_ID] VM detected - License deleted from registry");
                    }
                    catch (Exception vmEx)
                    {
                        Debug.WriteLine($"[HW_ID] VM detection - License deletion error: {vmEx.Message}");
                    }
                }

                var components = new List<string>();

                // Yalnızca STABIL donanım bilgileri (clone/upgrade'de değişmez)

                // 1. CPU Serial (WMI) - Değişmez
                try
                {
                    string cpuSerial = GetCpuSerial();
                    if (!string.IsNullOrEmpty(cpuSerial))
                        components.Add(cpuSerial);
                    else
                        components.Add("CPU-UNKNOWN");
                }
                catch { components.Add("CPU-ERROR"); }

                // 2. HDD Serial (WMI) - Değişmez (clone'da aynı)
                try
                {
                    string hddSerial = GetHddSerial();
                    if (!string.IsNullOrEmpty(hddSerial))
                        components.Add(hddSerial);
                    else
                        components.Add("HDD-UNKNOWN");
                }
                catch { components.Add("HDD-ERROR"); }

                // Bunları birleştir (sadece CPU + HDD)
                string combined = string.Join("|", components);
                Debug.WriteLine($"[HW_ID] Components: {combined}");

                // SHA256 hash ile MachineId üret
                using (var sha256 = SHA256.Create())
                {
                    byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(combined));
                    MachineId = BitConverter.ToString(hash).Replace("-", "").ToLower();
                }

                Debug.WriteLine($"[HW_ID] Generated MachineId: {MachineId}");
            }
            catch (ManagementException ex)
            {
                Debug.WriteLine($"[HW_ID_ERROR] WMI management error: {ex.Message}");
                MachineId = "UNKNOWN-" + Guid.NewGuid().ToString().Replace("-", "").Substring(0, 20);
            }
            catch (CryptographicException ex)
            {
                Debug.WriteLine($"[HW_ID_ERROR] Cryptography error: {ex.Message}");
                MachineId = "UNKNOWN-" + Guid.NewGuid().ToString().Replace("-", "").Substring(0, 20);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[HW_ID_ERROR] Unexpected error: {ex.Message}");
                MachineId = "UNKNOWN-" + Guid.NewGuid().ToString().Replace("-", "").Substring(0, 20);
            }
        }

        /// <summary>
        /// CPU Serial Number (WMI)
        /// </summary>
        private static string GetCpuSerial()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string processorId = obj["ProcessorId"]?.ToString();
                        if (!string.IsNullOrEmpty(processorId))
                            return processorId;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HardwareIdentifier.GetCpuId] WMI error: {ex.Message}");
            }
            return null;
        }

        /// <summary>
        /// HDD Serial Number (WMI)
        /// </summary>
        private static string GetHddSerial()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_LogicalDisk WHERE Name='C:'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string serial = obj["VolumeSerialNumber"]?.ToString();
                        if (!string.IsNullOrEmpty(serial))
                            return serial;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HardwareIdentifier.GetHddSerial] WMI error: {ex.Message}");
            }
            return null;
        }

        /// <summary>
        /// MAC Address (NetworkInterface)
        /// </summary>
        private static string GetMacAddress()
        {
            try
            {
                var nics = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(nic => nic.OperationalStatus == OperationalStatus.Up)
                    .FirstOrDefault();

                if (nics != null)
                {
                    return nics.GetPhysicalAddress().ToString();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HardwareIdentifier.GetMacAddress] Network error: {ex.Message}");
            }
            return null;
        }

        /// <summary>
        /// Windows MachineGuid (Registry)
        /// </summary>
        private static string GetMachineGuid()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Cryptography"))
                {
                    if (key != null)
                    {
                        var value = key.GetValue("MachineGuid");
                        if (value != null)
                            return value.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HardwareIdentifier.GetMachineGuid] Registry error: {ex.Message}");
            }
            return null;
        }

        /// <summary>
        /// Sanal makine tespiti (Hyper-V, VirtualBox, VMware, KVM)
        /// </summary>
        private static bool DetectVirtualMachine()
        {
            try
            {
                // 1. WMI ile Hyper-V, VirtualBox, VMware, KVM tespiti
                try
                {
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystemProduct"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            string vendor = obj["Vendor"]?.ToString() ?? "";
                            string name = obj["Name"]?.ToString() ?? "";
                            string version = obj["Version"]?.ToString() ?? "";

                            // Sanal makine markaları
                            if (vendor.Contains("QEMU") || name.Contains("QEMU") ||
                                vendor.Contains("VMware") || name.Contains("VMware") ||
                                vendor.Contains("VirtualBox") || name.Contains("VirtualBox") ||
                                vendor.Contains("Hyper-V") || name.Contains("Hyper-V") ||
                                vendor.Contains("KVM") || name.Contains("KVM") ||
                                vendor.Contains("Xen") || name.Contains("Xen"))
                            {
                                Debug.WriteLine($"[HW_ID] VM Detected: Vendor={vendor}, Name={name}");
                                return true;
                            }
                        }
                    }
                }
                catch { }

                // 2. Win32_BaseBoard kontrolü
                try
                {
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_BaseBoard"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            string manufacturer = obj["Manufacturer"]?.ToString() ?? "";
                            if (manufacturer.Contains("QEMU") || manufacturer.Contains("VMware") ||
                                manufacturer.Contains("VirtualBox") || manufacturer.Contains("Hyper-V"))
                            {
                                Debug.WriteLine($"[HW_ID] VM Detected via BaseBoard: {manufacturer}");
                                return true;
                            }
                        }
                    }
                }
                catch { }

                // 3. Registry kontrolü (Hyper-V)
                try
                {
                    using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                        @"SYSTEM\CurrentControlSet\Services\Hyper-V"))
                    {
                        if (key != null)
                        {
                            Debug.WriteLine("[HW_ID] VM Detected via Registry: Hyper-V");
                            return true;
                        }
                    }
                }
                catch { }

                // 4. CPU info kontrolü
                try
                {
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            string name = obj["Name"]?.ToString() ?? "";
                            if (name.Contains("QEMU") || name.Contains("KVM"))
                            {
                                Debug.WriteLine($"[HW_ID] VM Detected via CPU: {name}");
                                return true;
                            }
                        }
                    }
                }
                catch { }

                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[HW_ID] VM detection error: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Sürüm bilgisini döndür
        /// </summary>
        public static string GetApplicationVersion()
        {
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var version = assembly.GetName().Version;
                return $"{version.Major}.{version.Minor}.{version.Build}";
            }
            catch
            {
                return "1.0.0";
            }
        }
    }
}
