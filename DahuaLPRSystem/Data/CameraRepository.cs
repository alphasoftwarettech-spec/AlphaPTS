using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using AlphaPTS.Models;
using AlphaPTS.Services;

namespace AlphaPTS.Data
{
    public interface ICameraRepository
    {
        List<Camera> GetAll();
        List<Camera> GetActive();
        List<Camera> GetActiveByLocation(string locationCode);
        Camera GetById(int id);
        void Add(Camera camera);
        void Update(Camera camera);
        void Delete(int id);
        void UpdateConnectionStatus(int id, bool isConnected);
    }

    public class CameraRepository : ICameraRepository
    {
        private readonly DatabaseHelper _db;
        private readonly object _licenseValidator;

        public CameraRepository(DatabaseHelper db, object licenseValidator = null)
        {
            _db = db;
            _licenseValidator = licenseValidator;
        }

        public List<Camera> GetAll()
        {
            var query = @"
                SELECT ID, Adi as Name, IpAdresi, Port, KullaniciAdi, Sifre, Channel, Lokasyon, 
                       Type, Yon, HotKey, Aktif, Brand
                FROM TabloKamera
                ORDER BY ID";

            return ExecuteCameraQuery(query);
        }

        public List<Camera> GetActive()
        {
            var query = @"
                SELECT ID, Adi as Name, IpAdresi, Port, KullaniciAdi, Sifre, Channel, Lokasyon, 
                       Type, Yon, HotKey, Aktif, Brand, 
                       ISNULL(Lokasyonid, 0) as Lokasyonid, 
                       ISNULL(LocationCode, '') as LocationCode
                FROM TabloKamera
                WHERE Aktif = 1
                ORDER BY ID";

            return ExecuteCameraQuery(query);
        }

        public List<Camera> GetActiveByLocation(string locationCode)
        {
            try
            {
                var query = @"
                    SELECT ID, Adi as Name, IpAdresi, Port, KullaniciAdi, Sifre, Channel, Lokasyon, 
                           Type, Yon, HotKey, Aktif, Brand, Lokasyonid, LocationCode
                    FROM TabloKamera
                    WHERE Aktif = 1 AND (LocationCode = @LocationCode OR LocationCode IS NULL)
                    ORDER BY ID";

                var parameters = new[] { new SqlParameter("@LocationCode", locationCode ?? "") };
                return ExecuteCameraQuery(query, parameters);
            }
            catch
            {
                // Fallback: Column doesn't exist yet - return all active cameras
                return GetActive();
            }
        }

        public Camera GetById(int id)
        {
            var query = @"
                SELECT ID, Adi as Name, IpAdresi, Port, KullaniciAdi, Sifre, Channel, Lokasyon, 
                       Type, Yon, HotKey, Aktif, Brand
                FROM TabloKamera
                WHERE ID = @Id";

            var parameters = new[] { new SqlParameter("@Id", id) };

            return _db.ExecuteReader(query, reader => new Camera
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                IpAddress = reader.IsDBNull(2) ? "" : reader.GetString(2),
                Port = reader.GetInt32(3),
                Username = reader.IsDBNull(4) ? null : reader.GetString(4),
                Password = reader.IsDBNull(5) ? null : reader.GetString(5),
                Channel = reader.GetInt32(6),
                Location = reader.IsDBNull(7) ? null : reader.GetString(7),
                CameraType = reader.IsDBNull(8) ? "Entry" : reader.GetString(8),
                Direction = reader.IsDBNull(9) ? null : reader.GetString(9),
                HotKey = reader.IsDBNull(10) ? "" : reader.GetString(10),
                IsActive = reader.GetBoolean(11),
                Brand = reader.IsDBNull(12) ? "Dahua" : reader.GetString(12)
            }, parameters);
        }

        public void Add(Camera camera)
        {
            var query = @"
                INSERT INTO TabloKamera 
                    (Adi, IpAdresi, Port, KullaniciAdi, Sifre, Channel, Lokasyon, Type, Yon, Brand, HotKey, Aktif)
                VALUES 
                    (@Name, @IpAddress, @Port, @Username, @Password, @Channel, @Location, @CameraType, @Direction, @Brand, @HotKey, @IsActive)";

            var parameters = new[]
            {
                new SqlParameter("@Name", camera.Name),
                new SqlParameter("@IpAddress", camera.IpAddress),
                new SqlParameter("@Port", camera.Port),
                new SqlParameter("@Username", (object)camera.Username ?? DBNull.Value),
                new SqlParameter("@Password", (object)camera.Password ?? DBNull.Value),
                new SqlParameter("@Channel", camera.Channel),
                new SqlParameter("@Location", (object)camera.Location ?? DBNull.Value),
                new SqlParameter("@CameraType", camera.CameraType ?? "Entry"),
                new SqlParameter("@Direction", (object)(camera.Direction ?? camera.CameraType ?? "Entry")),
                new SqlParameter("@Brand", camera.Brand ?? "Dahua"),
                new SqlParameter("@HotKey", (object)camera.HotKey ?? ""),
                new SqlParameter("@IsActive", camera.IsActive)
            };

            _db.ExecuteNonQuery(query, parameters);
            System.Diagnostics.Debug.WriteLine($"[CAMERA] Kamera eklendi: {camera.Name}");
        }

        public void Update(Camera camera)
        {
            var query = @"
                UPDATE TabloKamera
                SET Adi = @Name,
                    IpAdresi = @IpAddress,
                    Port = @Port,
                    KullaniciAdi = @Username,
                    Sifre = @Password,
                    Channel = @Channel,
                    Lokasyon = @Location,
                    Type = @CameraType,
                    Yon = @Direction,
                    Brand = @Brand,
                    HotKey = @HotKey,
                    Aktif = @IsActive
                WHERE ID = @Id";

            var parameters = new[]
            {
                new SqlParameter("@Id", camera.Id),
                new SqlParameter("@Name", camera.Name),
                new SqlParameter("@IpAddress", camera.IpAddress),
                new SqlParameter("@Port", camera.Port),
                new SqlParameter("@Username", (object)camera.Username ?? DBNull.Value),
                new SqlParameter("@Password", (object)camera.Password ?? DBNull.Value),
                new SqlParameter("@Channel", camera.Channel),
                new SqlParameter("@Location", (object)camera.Location ?? DBNull.Value),
                new SqlParameter("@CameraType", camera.CameraType ?? "Entry"),
                new SqlParameter("@Direction", (object)(camera.Direction ?? camera.CameraType ?? "Entry")),
                new SqlParameter("@Brand", camera.Brand ?? "Dahua"),
                new SqlParameter("@HotKey", (object)camera.HotKey ?? ""),
                new SqlParameter("@IsActive", camera.IsActive)
            };

            _db.ExecuteNonQuery(query, parameters);
        }

        public void Delete(int id)
        {
            try
            {
                System.IO.File.AppendAllText("C:\\AlphaPTS\\camera_delete.log", $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Delete çağrıldı - ID: {id}\n");

                var checkQuery = "SELECT COUNT(*) FROM TabloKamera WHERE ID = @Id";
                var checkResult = _db.ExecuteScalar(checkQuery, new SqlParameter("@Id", id));
                int count = (int)checkResult;
                
                System.IO.File.AppendAllText("C:\\AlphaPTS\\camera_delete.log", $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Kontrol: ID {id} bulundu? {count} adet\n");
                
                if (count == 0)
                {
                    throw new Exception($"Kamera ID {id} bulunamadı.");
                }

                var query = "DELETE FROM TabloKamera WHERE ID = @Id";
                int affectedRows = _db.ExecuteNonQuery(query, new SqlParameter("@Id", id));
                
                System.IO.File.AppendAllText("C:\\AlphaPTS\\camera_delete.log", $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] DELETE sonucu: {affectedRows} satır silindi\n");
                
                if (affectedRows == 0)
                {
                    throw new Exception($"Kamera ID {id} silinemedi. Foreign Key constraint olabilir.");
                }
            }
            catch (SqlException sqlEx)
            {
                System.IO.File.AppendAllText("C:\\AlphaPTS\\camera_delete.log", $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SQL HATA: {sqlEx.Message}\n");
                throw new Exception($"Veritabanı hatası: {sqlEx.Message}", sqlEx);
            }
            catch (Exception ex)
            {
                System.IO.File.AppendAllText("C:\\AlphaPTS\\camera_delete.log", $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] GENEL HATA: {ex.Message}\n");
                throw;
            }
        }

        public void UpdateConnectionStatus(int id, bool isConnected)
        {
            var query = @"
                UPDATE TabloKamera
                SET Yon = Yon
                WHERE ID = @Id";

            var parameters = new[]
            {
                new SqlParameter("@Id", id)
            };

            _db.ExecuteNonQuery(query, parameters);
        }

        private List<Camera> ExecuteCameraQuery(string query, params SqlParameter[] parameters)
        {
            var cameras = new List<Camera>();
            try
            {
                var dt = _db.ExecuteQuery(query, parameters);

                foreach (DataRow row in dt.Rows)
                {
                    cameras.Add(new Camera
                    {
                        Id = Convert.ToInt32(row["ID"]),
                        Name = row["Name"].ToString(),
                        IpAddress = row["IpAdresi"].ToString(),
                        Port = Convert.ToInt32(row["Port"]),
                        Username = row["KullaniciAdi"] == DBNull.Value ? null : row["KullaniciAdi"].ToString(),
                        Password = row["Sifre"] == DBNull.Value ? null : row["Sifre"].ToString(),
                        Channel = Convert.ToInt32(row["Channel"]),
                        Location = row["Lokasyon"] == DBNull.Value ? null : row["Lokasyon"].ToString(),
                        CameraType = row["Type"].ToString(),
                        Direction = dt.Columns.Contains("Yon") && row["Yon"] != DBNull.Value 
                            ? row["Yon"].ToString() 
                            : null,
                        HotKey = dt.Columns.Contains("HotKey") && row["HotKey"] != DBNull.Value
                            ? row["HotKey"].ToString()
                            : "",
                        Brand = dt.Columns.Contains("Brand") && row["Brand"] != DBNull.Value
                            ? row["Brand"].ToString()
                            : "Dahua",
                        IsActive = Convert.ToBoolean(row["Aktif"]),
                        Lokasyonid = dt.Columns.Contains("Lokasyonid") && row["Lokasyonid"] != DBNull.Value 
                            ? Convert.ToInt32(row["Lokasyonid"]) 
                            : (int?)null,
                        LocationCode = dt.Columns.Contains("LocationCode") && row["LocationCode"] != DBNull.Value
                            ? row["LocationCode"].ToString()
                            : null
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CAMERA_QUERY_ERROR] {ex.Message}");
            }

            return cameras;
        }
    }
}
