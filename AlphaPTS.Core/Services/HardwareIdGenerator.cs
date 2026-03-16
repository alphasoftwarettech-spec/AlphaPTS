using System;
using System.Management;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Hardware ID oluştur: MAC adresi + Machine GUID hash'i
    /// License binding için kullanılır
    /// </summary>
    public class HardwareIdGenerator
    {
        /// <summary>
        /// Bu bilgisayar için unique hardware ID oluştur
        /// </summary>
        public static string GenerateHardwareId()
        {
            try
            {
                // MAC adresi al (Primary)
                string macAddress = GetMacAddress();

                // Machine GUID al (Backup)
                string machineGuid = GetMachineGuid();

                // İkisini birleştir
                string combined = $"{macAddress}|{machineGuid}";

                // SHA256 hash'le
                using (var sha256 = SHA256.Create())
                {
                    byte[] hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combined));
                    return Convert.ToBase64String(hashedBytes);
                }
            }
            catch (CryptographicException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HARDWARE ID] Cryptography error: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HARDWARE ID] Unexpected error: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Bilgisayarın ilk MAC adresini al
        /// </summary>
        private static string GetMacAddress()
        {
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    // Ethernet/WiFi cihazlarını al
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                    {
                        if (nic.GetPhysicalAddress().ToString().Length > 0)
                        {
                            return nic.GetPhysicalAddress().ToString();
                        }
                    }
                }

                // Fallback: İlk aktif cihaz
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.GetPhysicalAddress().ToString().Length > 0)
                    {
                        return nic.GetPhysicalAddress().ToString();
                    }
                }

                return "UNKNOWN_MAC";
            }
            catch
            {
                return "UNKNOWN_MAC";
            }
        }

        /// <summary>
        /// Windows Machine GUID al (Registry'den)
        /// </summary>
        private static string GetMachineGuid()
        {
            try
            {
                using (var hklm = Microsoft.Win32.RegistryKey.OpenBaseKey(
                    Microsoft.Win32.RegistryHive.LocalMachine,
                    Microsoft.Win32.RegistryView.Registry64))
                {
                    using (var key = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                    {
                        if (key != null)
                        {
                            var value = key.GetValue("MachineGuid");
                            return value?.ToString() ?? "UNKNOWN_GUID";
                        }
                    }
                }
                return "UNKNOWN_GUID";
            }
            catch
            {
                return "UNKNOWN_GUID";
            }
        }

        /// <summary>
        /// Debug: Bilgisayar bilgilerini yazdır
        /// </summary>
        public static void PrintHardwareInfo()
        {
            System.Diagnostics.Debug.WriteLine("=== HARDWARE INFO ===");
            System.Diagnostics.Debug.WriteLine($"MAC Address: {GetMacAddress()}");
            System.Diagnostics.Debug.WriteLine($"Machine GUID: {GetMachineGuid()}");
            System.Diagnostics.Debug.WriteLine($"Hardware ID: {GenerateHardwareId()}");
            System.Diagnostics.Debug.WriteLine("====================");
        }
    }
}
