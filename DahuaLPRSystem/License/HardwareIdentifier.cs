using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace AlphaPTS.Services
{
    public static class HardwareIdentifier
    {
        public static string MachineId { get; private set; }

        /// <summary>
        /// MachineId üret (WMI ve sistem bilgilerinden)
        /// </summary>
        public static void Initialize()
        {
            try
            {
                var components = new List<string>();

                // 1. CPU Serial (WMI)
                try
                {
                    string cpuSerial = GetCpuSerial();
                    if (!string.IsNullOrEmpty(cpuSerial))
                        components.Add(cpuSerial);
                    else
                        components.Add("CPU-UNKNOWN");
                }
                catch { components.Add("CPU-ERROR"); }

                // 2. HDD Serial (WMI)
                try
                {
                    string hddSerial = GetHddSerial();
                    if (!string.IsNullOrEmpty(hddSerial))
                        components.Add(hddSerial);
                    else
                        components.Add("HDD-UNKNOWN");
                }
                catch { components.Add("HDD-ERROR"); }

                // 3. MAC Address (NetworkInterface)
                try
                {
                    string macAddress = GetMacAddress();
                    if (!string.IsNullOrEmpty(macAddress))
                        components.Add(macAddress);
                    else
                        components.Add("MAC-UNKNOWN");
                }
                catch { components.Add("MAC-ERROR"); }

                // 4. Windows MachineGuid (Registry)
                try
                {
                    string machineGuid = GetMachineGuid();
                    if (!string.IsNullOrEmpty(machineGuid))
                        components.Add(machineGuid);
                    else
                        components.Add("GUID-UNKNOWN");
                }
                catch { components.Add("GUID-ERROR"); }

                // 5. Machine Name
                components.Add(Environment.MachineName);

                // Bunları birleştir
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
            catch (Exception ex)
            {
                Debug.WriteLine($"[HW_ID_ERROR] {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"CPU ID retrieval failed: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"HDD serial retrieval failed: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"MAC address retrieval failed: {ex.Message}");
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
                System.Diagnostics.Debug.WriteLine($"MachineGuid retrieval failed: {ex.Message}");
            }
            return null;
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
