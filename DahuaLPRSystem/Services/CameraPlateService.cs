using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using NetSDKCS;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Kameralara plaka listesi gönderme servisi (Beyaz Liste / Kara Liste)
    /// </summary>
    public class CameraPlateService
    {
        /// <summary>
        /// Kameraya beyaz liste plakası ekle
        /// </summary>
        public static bool AddToWhiteList(IntPtr loginId, string plateNumber, string ownerName, DateTime? startTime = null, DateTime? endTime = null)
        {
            if (loginId == IntPtr.Zero)
            {
                System.Diagnostics.Debug.WriteLine("[CAMERA_PLATE] Login ID is zero");
                return false;
            }

            try
            {
                NET_IN_OPERATE_TRAFFIC_LIST_RECORD stIn = new NET_IN_OPERATE_TRAFFIC_LIST_RECORD();
                stIn.dwSize = (uint)Marshal.SizeOf(typeof(NET_IN_OPERATE_TRAFFIC_LIST_RECORD));
                stIn.emOperateType = EM_RECORD_OPERATE_TYPE.INSERT;
                stIn.emRecordType = EM_NET_RECORD_TYPE.TRAFFICWHITELIST;
                stIn.pstOpreateInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NET_INSERT_RECORD_INFO)));

                NET_INSERT_RECORD_INFO stOpreateInfo = new NET_INSERT_RECORD_INFO();
                stOpreateInfo.dwSize = (uint)Marshal.SizeOf(typeof(NET_INSERT_RECORD_INFO));
                stOpreateInfo.pRecordInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NET_TRAFFIC_LIST_RECORD)));

                NET_TRAFFIC_LIST_RECORD stListRecord = new NET_TRAFFIC_LIST_RECORD();
                stListRecord.dwSize = (uint)Marshal.SizeOf(typeof(NET_TRAFFIC_LIST_RECORD));
                
                // Plaka numarası
                stListRecord.szPlateNumber = new byte[32];
                byte[] plateBytes = Encoding.UTF8.GetBytes(plateNumber.Trim().ToUpper());
                Array.Copy(plateBytes, stListRecord.szPlateNumber, Math.Min(plateBytes.Length, 31));
                
                // Araç sahibi
                stListRecord.szMasterofCar = new byte[16];
                if (!string.IsNullOrEmpty(ownerName))
                {
                    byte[] ownerBytes = Encoding.UTF8.GetBytes(ownerName.Trim());
                    Array.Copy(ownerBytes, stListRecord.szMasterofCar, Math.Min(ownerBytes.Length, 15));
                }
                
                // Başlangıç ve bitiş zamanları
                stListRecord.stBeginTime = NET_TIME.FromDateTime(startTime ?? DateTime.Now);
                stListRecord.stCancelTime = NET_TIME.FromDateTime(endTime ?? DateTime.Now.AddYears(10)); // Varsayılan 10 yıl
                
                // Yetki: Kapı açma
                stListRecord.stAuthrityTypes = new NET_AUTHORITY_TYPE[16];
                stListRecord.nAuthrityNum = 1;
                stListRecord.stAuthrityTypes[0].dwSize = (uint)Marshal.SizeOf(typeof(NET_AUTHORITY_TYPE));
                stListRecord.stAuthrityTypes[0].bAuthorityEnable = true;
                stListRecord.stAuthrityTypes[0].emAuthorityType = EM_NET_AUTHORITY_TYPE.OPEN_GATE;

                Marshal.StructureToPtr(stListRecord, stOpreateInfo.pRecordInfo, false);
                Marshal.StructureToPtr(stOpreateInfo, stIn.pstOpreateInfo, false);

                NET_OUT_OPERATE_TRAFFIC_LIST_RECORD stOut = new NET_OUT_OPERATE_TRAFFIC_LIST_RECORD();
                stOut.dwSize = (uint)Marshal.SizeOf(typeof(NET_OUT_OPERATE_TRAFFIC_LIST_RECORD));

                bool result = NETClient.OperateTrafficList(loginId, stIn, ref stOut, 5000);
                
                // Bellek temizle
                Marshal.FreeHGlobal(stOpreateInfo.pRecordInfo);
                Marshal.FreeHGlobal(stIn.pstOpreateInfo);

                if (result)
                {
                    System.Diagnostics.Debug.WriteLine($"[CAMERA_PLATE] WhiteList Added: {plateNumber}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[CAMERA_PLATE] WhiteList Add Failed: {plateNumber} - {NETClient.ControlType.QueryRecordCount}");
                }

                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CAMERA_PLATE_ERROR] AddToWhiteList: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Kameradan beyaz liste plakasını sil
        /// </summary>
        public static bool RemoveFromWhiteList(IntPtr loginId, string plateNumber)
        {
            if (loginId == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                NET_IN_OPERATE_TRAFFIC_LIST_RECORD stIn = new NET_IN_OPERATE_TRAFFIC_LIST_RECORD();
                stIn.dwSize = (uint)Marshal.SizeOf(typeof(NET_IN_OPERATE_TRAFFIC_LIST_RECORD));
                stIn.emOperateType = EM_RECORD_OPERATE_TYPE.REMOVE;
                stIn.emRecordType = EM_NET_RECORD_TYPE.TRAFFICWHITELIST;
                stIn.pstOpreateInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NET_REMOVE_RECORD_INFO)));

                NET_REMOVE_RECORD_INFO stRemoveInfo = new NET_REMOVE_RECORD_INFO();
                stRemoveInfo.dwSize = (uint)Marshal.SizeOf(typeof(NET_REMOVE_RECORD_INFO));
                stRemoveInfo.pRecordInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NET_TRAFFIC_LIST_RECORD)));

                NET_TRAFFIC_LIST_RECORD stListRecord = new NET_TRAFFIC_LIST_RECORD();
                stListRecord.dwSize = (uint)Marshal.SizeOf(typeof(NET_TRAFFIC_LIST_RECORD));
                stListRecord.szPlateNumber = new byte[32];
                byte[] plateBytes = Encoding.UTF8.GetBytes(plateNumber.Trim().ToUpper());
                Array.Copy(plateBytes, stListRecord.szPlateNumber, Math.Min(plateBytes.Length, 31));

                Marshal.StructureToPtr(stListRecord, stRemoveInfo.pRecordInfo, false);
                Marshal.StructureToPtr(stRemoveInfo, stIn.pstOpreateInfo, false);

                NET_OUT_OPERATE_TRAFFIC_LIST_RECORD stOut = new NET_OUT_OPERATE_TRAFFIC_LIST_RECORD();
                stOut.dwSize = (uint)Marshal.SizeOf(typeof(NET_OUT_OPERATE_TRAFFIC_LIST_RECORD));

                bool result = NETClient.OperateTrafficList(loginId, stIn, ref stOut, 5000);

                Marshal.FreeHGlobal(stRemoveInfo.pRecordInfo);
                Marshal.FreeHGlobal(stIn.pstOpreateInfo);

                if (result)
                {
                    System.Diagnostics.Debug.WriteLine($"[CAMERA_PLATE] WhiteList Removed: {plateNumber}");
                }

                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CAMERA_PLATE_ERROR] RemoveFromWhiteList: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Kameraya kara liste plakası ekle
        /// </summary>
        public static bool AddToBlackList(IntPtr loginId, string plateNumber, string ownerName, DateTime? startTime = null, DateTime? endTime = null)
        {
            if (loginId == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                NET_IN_OPERATE_TRAFFIC_LIST_RECORD stIn = new NET_IN_OPERATE_TRAFFIC_LIST_RECORD();
                stIn.dwSize = (uint)Marshal.SizeOf(typeof(NET_IN_OPERATE_TRAFFIC_LIST_RECORD));
                stIn.emOperateType = EM_RECORD_OPERATE_TYPE.INSERT;
                stIn.emRecordType = EM_NET_RECORD_TYPE.TRAFFICBLACKLIST;
                stIn.pstOpreateInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NET_INSERT_RECORD_INFO)));

                NET_INSERT_RECORD_INFO stOpreateInfo = new NET_INSERT_RECORD_INFO();
                stOpreateInfo.dwSize = (uint)Marshal.SizeOf(typeof(NET_INSERT_RECORD_INFO));
                stOpreateInfo.pRecordInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NET_TRAFFIC_LIST_RECORD)));

                NET_TRAFFIC_LIST_RECORD stListRecord = new NET_TRAFFIC_LIST_RECORD();
                stListRecord.dwSize = (uint)Marshal.SizeOf(typeof(NET_TRAFFIC_LIST_RECORD));
                
                stListRecord.szPlateNumber = new byte[32];
                byte[] plateBytes = Encoding.UTF8.GetBytes(plateNumber.Trim().ToUpper());
                Array.Copy(plateBytes, stListRecord.szPlateNumber, Math.Min(plateBytes.Length, 31));
                
                stListRecord.szMasterofCar = new byte[16];
                if (!string.IsNullOrEmpty(ownerName))
                {
                    byte[] ownerBytes = Encoding.UTF8.GetBytes(ownerName.Trim());
                    Array.Copy(ownerBytes, stListRecord.szMasterofCar, Math.Min(ownerBytes.Length, 15));
                }
                
                stListRecord.stBeginTime = NET_TIME.FromDateTime(startTime ?? DateTime.Now);
                stListRecord.stCancelTime = NET_TIME.FromDateTime(endTime ?? DateTime.Now.AddYears(10));

                Marshal.StructureToPtr(stListRecord, stOpreateInfo.pRecordInfo, false);
                Marshal.StructureToPtr(stOpreateInfo, stIn.pstOpreateInfo, false);

                NET_OUT_OPERATE_TRAFFIC_LIST_RECORD stOut = new NET_OUT_OPERATE_TRAFFIC_LIST_RECORD();
                stOut.dwSize = (uint)Marshal.SizeOf(typeof(NET_OUT_OPERATE_TRAFFIC_LIST_RECORD));

                bool result = NETClient.OperateTrafficList(loginId, stIn, ref stOut, 5000);

                Marshal.FreeHGlobal(stOpreateInfo.pRecordInfo);
                Marshal.FreeHGlobal(stIn.pstOpreateInfo);

                if (result)
                {
                    System.Diagnostics.Debug.WriteLine($"[CAMERA_PLATE] BlackList Added: {plateNumber}");
                }

                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CAMERA_PLATE_ERROR] AddToBlackList: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Toplu plaka gönderme (Beyaz Liste)
        /// </summary>
        public static int SendBulkToWhiteList(IntPtr loginId, List<PlateInfo> plates)
        {
            int successCount = 0;
            
            foreach (var plate in plates)
            {
                if (AddToWhiteList(loginId, plate.PlateNumber, plate.OwnerName, plate.StartTime, plate.EndTime))
                {
                    successCount++;
                }
                
                // Kameraya yük bindirmemek için küçük gecikme
                System.Threading.Thread.Sleep(50);
            }
            
            return successCount;
        }
    }

    /// <summary>
    /// Plaka bilgisi modeli
    /// </summary>
    public class PlateInfo
    {
        public string PlateNumber { get; set; }
        public string OwnerName { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
    }
}
