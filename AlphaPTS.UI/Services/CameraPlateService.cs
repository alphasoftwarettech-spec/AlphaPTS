using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using NetSDKCS;

namespace AlphaPTS.UI.Services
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

                // Log WhiteList operation via ILogger if available
                // Success/failure tracking handled at application level

                return result;
            }
            catch (ArgumentException ex)
            {
                // ArgumentException from Marshal.SizeOf or encoding
                return false;
            }
            catch (OutOfMemoryException ex)
            {
                // OutOfMemoryException from Marshal.AllocHGlobal
                return false;
            }
            catch (Exception ex)
            {
                // Log exception via ILogger
                return false;
            }
        }

        /// <summary>
        /// Kameradan beyaz liste plakasını sil (RecordNo gerekli)
        /// </summary>
        public static bool RemoveFromWhiteList(IntPtr loginId, int recordNo)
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
                stRemoveInfo.nRecordNo = recordNo;

                Marshal.StructureToPtr(stRemoveInfo, stIn.pstOpreateInfo, false);

                NET_OUT_OPERATE_TRAFFIC_LIST_RECORD stOut = new NET_OUT_OPERATE_TRAFFIC_LIST_RECORD();
                stOut.dwSize = (uint)Marshal.SizeOf(typeof(NET_OUT_OPERATE_TRAFFIC_LIST_RECORD));

                bool result = NETClient.OperateTrafficList(loginId, stIn, ref stOut, 5000);

                Marshal.FreeHGlobal(stIn.pstOpreateInfo);

                return result;
            }
            catch (ArgumentException ex)
            {
                // ArgumentException from Marshal operations
                return false;
            }
            catch (OutOfMemoryException ex)
            {
                // OutOfMemoryException from Marshal.AllocHGlobal
                return false;
            }
            catch (Exception ex)
            {
                // Log exception via ILogger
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

                return result;
            }
            catch (ArgumentException ex)
            {
                // ArgumentException from Marshal.SizeOf or encoding
                return false;
            }
            catch (OutOfMemoryException ex)
            {
                // OutOfMemoryException from Marshal.AllocHGlobal
                return false;
            }
            catch (Exception ex)
            {
                // Log exception via ILogger
                return false;
            }
        }

        /// <summary>
        /// Toplu plaka gönderme (Beyaz Liste)
        /// </summary>
        public static int SendBulkToWhiteList(IntPtr loginId, List<PlateInfoModel> plates)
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

        /// <summary>
        /// Kameradaki beyaz listeyi sorgula (FindRecord)
        /// </summary>
        public static List<PlateInfoModel> FindWhiteList(IntPtr loginId, string plateFilter = null)
        {
            var results = new List<PlateInfoModel>();
            
            if (loginId == IntPtr.Zero)
            {
                return results;
            }

            try
            {
                // Arama koşulları - TRAFFICREDLIST_CONDITION kullanılıyor (SDK'da bu isimle)
                NET_FIND_RECORD_TRAFFICREDLIST_CONDITION condition = new NET_FIND_RECORD_TRAFFICREDLIST_CONDITION();
                condition.dwSize = (uint)Marshal.SizeOf(typeof(NET_FIND_RECORD_TRAFFICREDLIST_CONDITION));
                condition.szPlateNumber = new byte[32];
                condition.szPlateNumberVague = new byte[32];
                
                // Plaka filtresi varsa ayarla
                if (!string.IsNullOrEmpty(plateFilter))
                {
                    byte[] plateBytes = Encoding.UTF8.GetBytes(plateFilter.Trim().ToUpper());
                    Array.Copy(plateBytes, condition.szPlateNumberVague, Math.Min(plateBytes.Length, 31));
                }

                IntPtr findHandle = IntPtr.Zero;
                bool findResult = NETClient.FindRecord(
                    loginId, 
                    EM_NET_RECORD_TYPE.TRAFFICWHITELIST, 
                    condition, 
                    typeof(NET_FIND_RECORD_TRAFFICREDLIST_CONDITION), 
                    ref findHandle, 
                    5000);

                if (!findResult || findHandle == IntPtr.Zero)
                {
                    return results;
                }

                // Kayıtları çek (her seferinde 100 kayıt)
                int batchSize = 100;
                int retNum = 0;
                var recordList = new List<object>();
                
                // Record listesini initialize et
                for (int i = 0; i < batchSize; i++)
                {
                    var rec = new NET_TRAFFIC_LIST_RECORD();
                    rec.dwSize = (uint)Marshal.SizeOf(typeof(NET_TRAFFIC_LIST_RECORD));
                    rec.szPlateNumber = new byte[32];
                    rec.szMasterofCar = new byte[16];
                    rec.stAuthrityTypes = new NET_AUTHORITY_TYPE[16];
                    recordList.Add(rec);
                }

                int findNextResult = NETClient.FindNextRecord(
                    findHandle, 
                    batchSize, 
                    ref retNum, 
                    ref recordList, 
                    typeof(NET_TRAFFIC_LIST_RECORD), 
                    5000);

                if (findNextResult >= 0 && retNum > 0)
                {
                    for (int i = 0; i < retNum; i++)
                    {
                        if (recordList[i] is NET_TRAFFIC_LIST_RECORD record)
                        {
                            string plate = Encoding.UTF8.GetString(record.szPlateNumber).TrimEnd('\0');
                            string owner = Encoding.UTF8.GetString(record.szMasterofCar).TrimEnd('\0');

                            results.Add(new PlateInfoModel
                            {
                                PlateNumber = plate,
                                OwnerName = owner,
                                StartTime = record.stBeginTime.ToDateTime(),
                                EndTime = record.stCancelTime.ToDateTime()
                            });
                        }
                    }
                }

                NETClient.FindRecordClose(findHandle);
            }
            catch (ArgumentException ex)
            {
                // ArgumentException from Marshal operations or type conversion
            }
            catch (NullReferenceException ex)
            {
                // NullReferenceException from SDK operations
            }
            catch (InvalidCastException ex)
            {
                // InvalidCastException from type casting
            }
            catch (Exception ex)
            {
                // Log exception via ILogger
            }

            return results;
        }

        /// <summary>
        /// Kameradaki beyaz listeyi yenile (Tüm plakaları tekrar gönder)
        /// </summary>
        public static int RefreshWhiteList(IntPtr loginId, List<PlateInfoModel> plates)
        {
            // Tüm plakaları tekrar gönder (mevcut olanlar güncellenir)
            return SendBulkToWhiteList(loginId, plates);
        }
    }

    /// <summary>
    /// Plaka bilgisi modeli
    /// </summary>
    public class PlateInfoModel
    {
        public string PlateNumber { get; set; }
        public string OwnerName { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
    }
}
