using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using AlphaPTS.Models;

namespace AlphaPTS.Data
{
    public interface IUnknownVehicleRepository
    {
        void AddOrUpdate(UnknownVehicle vehicle);
        UnknownVehicle GetByPlateNumber(string plateNumber);
        List<UnknownVehicle> GetAll();
        List<UnknownVehicle> GetPending();
        void Approve(long id, string approvedBy);
        void Reject(long id, string notes);
        void Delete(long id);
    }

    public class UnknownVehicleRepository : IUnknownVehicleRepository
    {
        private readonly string _connectionString;

        public UnknownVehicleRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void AddOrUpdate(UnknownVehicle vehicle)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[UNKNOWN_VEHICLE] AddOrUpdate called: Plate={vehicle.PlateNumber}, Color={vehicle.VehicleColor}, Type={vehicle.VehicleType}, PlateImagePath={vehicle.PlateImagePath ?? "NULL"}");
                
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    var existing = GetByPlateNumber(vehicle.PlateNumber);

                    if (existing != null)
                {
                    var updateCmd = new SqlCommand(@"
                        UPDATE TabloTanimsizAraclar 
                        SET SonGorulenZaman = @LastSeenTime,
                            GorulmeSayisi = GorulmeSayisi + 1,
                            AracResimYolu = @VehicleImagePath,
                            PlakaResimYolu = @PlateImagePath,
                            AracRengi = @VehicleColor,
                            AracTipi = @VehicleType,
                            KameraKanali = @CameraChannel
                        WHERE Plaka = @PlateNumber", conn);

                    updateCmd.Parameters.AddWithValue("@PlateNumber", vehicle.PlateNumber);
                    updateCmd.Parameters.AddWithValue("@LastSeenTime", DateTime.Now);
                    updateCmd.Parameters.AddWithValue("@VehicleImagePath", vehicle.VehicleImagePath ?? (object)DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@PlateImagePath", vehicle.PlateImagePath ?? (object)DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@VehicleColor", vehicle.VehicleColor ?? (object)DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@VehicleType", vehicle.VehicleType ?? (object)DBNull.Value);
                    updateCmd.Parameters.AddWithValue("@CameraChannel", vehicle.CameraChannel);

                    int updated = updateCmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine($"[UNKNOWN_VEHICLE UPDATE] Plate={vehicle.PlateNumber}, PlateImagePath set to={vehicle.PlateImagePath ?? "NULL"}, Rows affected={updated}");
                }
                else
                {
                    var insertCmd = new SqlCommand(@"
                        INSERT INTO TabloTanimsizAraclar 
                        (Plaka, IlkGorulenZaman, SonGorulenZaman, GorulmeSayisi, 
                         AracResimYolu, PlakaResimYolu, AracRengi, AracTipi, KameraKanali, Onaylandi)
                        VALUES 
                        (@PlateNumber, @FirstSeenTime, @LastSeenTime, 1, 
                         @VehicleImagePath, @PlateImagePath, @VehicleColor, @VehicleType, @CameraChannel, 0)", conn);

                    insertCmd.Parameters.AddWithValue("@PlateNumber", vehicle.PlateNumber);
                    insertCmd.Parameters.AddWithValue("@FirstSeenTime", DateTime.Now);
                    insertCmd.Parameters.AddWithValue("@LastSeenTime", DateTime.Now);
                    insertCmd.Parameters.AddWithValue("@VehicleImagePath", vehicle.VehicleImagePath ?? (object)DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@PlateImagePath", vehicle.PlateImagePath ?? (object)DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@VehicleColor", vehicle.VehicleColor ?? (object)DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@VehicleType", vehicle.VehicleType ?? (object)DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@CameraChannel", vehicle.CameraChannel);

                    int inserted = insertCmd.ExecuteNonQuery();
                    System.Diagnostics.Debug.WriteLine($"[UNKNOWN_VEHICLE INSERT] Plate={vehicle.PlateNumber}, PlateImagePath set to={vehicle.PlateImagePath ?? "NULL"}, Rows affected={inserted}");
                }
                System.Diagnostics.Debug.WriteLine($"[UNKNOWN_VEHICLE] Success: Plate={vehicle.PlateNumber}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[UNKNOWN_VEHICLE_ERROR] {ex.GetType().Name}: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[UNKNOWN_VEHICLE_ERROR_STACK] {ex.StackTrace}");
                throw;
            }
        }

        public UnknownVehicle GetByPlateNumber(string plateNumber)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(@"
                    SELECT * FROM TabloTanimsizAraclar 
                    WHERE Plaka = @PlateNumber", conn);

                cmd.Parameters.AddWithValue("@PlateNumber", plateNumber);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapToUnknownVehicle(reader);
                    }
                }
            }
            return null;
        }

        public List<UnknownVehicle> GetAll()
        {
            var vehicles = new List<UnknownVehicle>();

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(@"
                    SELECT * FROM TabloTanimsizAraclar 
                    ORDER BY SonGorulenZaman DESC", conn);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        vehicles.Add(MapToUnknownVehicle(reader));
                    }
                }
            }

            return vehicles;
        }

        public List<UnknownVehicle> GetPending()
        {
            var vehicles = new List<UnknownVehicle>();

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(@"
                    SELECT * FROM TabloTanimsizAraclar 
                    WHERE Onaylandi = 0
                    ORDER BY SonGorulenZaman DESC", conn);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        vehicles.Add(MapToUnknownVehicle(reader));
                    }
                }
            }

            return vehicles;
        }

        public void Approve(long id, string approvedBy)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                int approvedById = 0;
                int.TryParse(approvedBy, out approvedById);
                
                var cmd = new SqlCommand(@"
                    UPDATE TabloTanimsizAraclar 
                    SET Onaylandi = 1, 
                        OnayZamani = @ApprovedTime, 
                        Onaylayan = @ApprovedBy
                    WHERE ID = @Id", conn);

                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@ApprovedTime", DateTime.Now);
                cmd.Parameters.AddWithValue("@ApprovedBy", approvedById > 0 ? (object)approvedById : DBNull.Value);

                cmd.ExecuteNonQuery();
            }
        }

        public void Reject(long id, string notes)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(@"DELETE FROM TabloTanimsizAraclar WHERE ID = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public void Delete(long id)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("DELETE FROM TabloTanimsizAraclar WHERE ID = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }
        }

        private int GetColumnOrdinal(IDataReader reader, string columnName)
        {
            try
            {
                return reader.GetOrdinal(columnName);
            }
            catch
            {
                return -1;
            }
        }

        private string GetSafeString(IDataReader reader, string columnName)
        {
            int ordinal = GetColumnOrdinal(reader, columnName);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return null;
            return reader.GetString(ordinal);
        }

        private int GetSafeInt32(IDataReader reader, string columnName, int defaultValue = 0)
        {
            int ordinal = GetColumnOrdinal(reader, columnName);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return defaultValue;
            return reader.GetInt32(ordinal);
        }

        private long GetSafeInt64(IDataReader reader, string columnName, long defaultValue = 0)
        {
            int ordinal = GetColumnOrdinal(reader, columnName);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return defaultValue;
            return reader.GetInt64(ordinal);
        }

        private DateTime GetSafeDateTime(IDataReader reader, string columnName)
        {
            int ordinal = GetColumnOrdinal(reader, columnName);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return DateTime.MinValue;
            return reader.GetDateTime(ordinal);
        }

        private DateTime? GetSafeNullableDateTime(IDataReader reader, string columnName)
        {
            int ordinal = GetColumnOrdinal(reader, columnName);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return null;
            return reader.GetDateTime(ordinal);
        }

        private bool GetSafeBool(IDataReader reader, string columnName, bool defaultValue = false)
        {
            int ordinal = GetColumnOrdinal(reader, columnName);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return defaultValue;
            return reader.GetBoolean(ordinal);
        }

        private UnknownVehicle MapToUnknownVehicle(IDataReader reader)
        {
            var approvedById = GetSafeInt32(reader, "Onaylayan");
            return new UnknownVehicle
            {
                Id = GetSafeInt64(reader, "ID"),
                PlateNumber = GetSafeString(reader, "Plaka") ?? "",
                FirstSeenDate = GetSafeDateTime(reader, "IlkGorulenZaman"),
                LastSeenDate = GetSafeDateTime(reader, "SonGorulenZaman"),
                OccurrenceCount = GetSafeInt32(reader, "GorulmeSayisi"),
                VehicleImagePath = GetSafeString(reader, "AracResimYolu"),
                PlateImagePath = GetSafeString(reader, "PlakaResimYolu"),
                VehicleColor = GetSafeString(reader, "AracRengi"),
                VehicleType = GetSafeString(reader, "AracTipi"),
                CameraChannel = GetSafeInt32(reader, "KameraKanali"),
                IsApproved = GetSafeBool(reader, "Onaylandi"),
                ApprovedDate = GetSafeNullableDateTime(reader, "OnayZamani"),
                ApprovedBy = approvedById > 0 ? approvedById.ToString() : null,
                Notes = GetSafeString(reader, "Notlar")
            };
        }
    }
}
