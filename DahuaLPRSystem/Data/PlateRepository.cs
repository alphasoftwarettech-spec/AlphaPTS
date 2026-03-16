using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using AlphaPTS.Models;
using AlphaPTS.Services;

namespace AlphaPTS.Data
{
    public class PlateRepository
    {
        private readonly DatabaseHelper _db;

        public PlateRepository(DatabaseHelper db)
        {
            _db = db;
        }

        public Plate GetByPlateNumber(string plateNumber)
        {
            Plate result = null;
            
            try
            {
                var legacyQuery = @"
                    SELECT ID, Plaka, 
                           '' AS PlakaRengi, '' AS PlakaTipi, 
                           Adi AS SahibiAdi, 
                           Gsm AS SahibiTelefon, 
                           '' AS AracTipi, 
                           Renk AS AracRengi, 
                           Aktif, 
                           OlusturmaTarihi, 
                           GuncellemeTarihi, 
                           Bilgi AS Notlar,
                           '' AS BlokID, 
                           Daire AS DaireNo, 
                           Cinsiyet, 
                           Adi AS SakinAdi, 
                           Marka AS AracMarkasi, 
                           Model AS AracModeli, 
                           '' AS Olusturan,
                           0 AS TarihBazliErisim, 
                           NULL AS ErisimBaslangicTarihi, 
                           NULL AS ErisimBitisTarihi
                     FROM TabloAbone
                     WHERE UPPER(Plaka) = UPPER(@PlateNumber) AND Aktif = 1";
                
                var parameters = new[] { new SqlParameter("@PlateNumber", plateNumber) };
                result = _db.ExecuteReader(legacyQuery, reader => MapToPlate(reader), parameters);
            }
            catch
            {
                result = null;
            }

            return result;
        }

        public Plate GetByPlateNumberAll(string plateNumber)
        {
            var query = @"
                SELECT ID, Plaka, 
                       '' AS PlakaRengi, '' AS PlakaTipi, 
                       Adi AS SahibiAdi, 
                       Gsm AS SahibiTelefon, 
                       '' AS AracTipi, 
                       Renk AS AracRengi, 
                       Aktif, 
                       OlusturmaTarihi, 
                       GuncellemeTarihi, 
                       Bilgi AS Notlar,
                       '' AS BlokID, 
                       Daire AS DaireNo, 
                       Cinsiyet, 
                       Adi AS SakinAdi, 
                       Marka AS AracMarkasi, 
                       Model AS AracModeli, 
                       '' AS Olusturan,
                       0 AS TarihBazliErisim, 
                       NULL AS ErisimBaslangicTarihi, 
                       NULL AS ErisimBitisTarihi
                 FROM TabloAbone
                 WHERE UPPER(Plaka) = UPPER(@PlateNumber)";

            var parameters = new[] { new SqlParameter("@PlateNumber", plateNumber) };

            return _db.ExecuteReader(query, reader => MapToPlate(reader), parameters);
        }

        private Plate MapToPlate(System.Data.SqlClient.SqlDataReader reader)
        {
            return new Plate
            {
                Id = reader.GetInt32(0),
                PlateNumber = reader.GetString(1),
                PlateColor = reader.IsDBNull(2) ? null : reader.GetString(2),
                PlateType = reader.IsDBNull(3) ? null : reader.GetString(3),
                OwnerName = reader.IsDBNull(4) ? null : reader.GetString(4),
                OwnerPhone = reader.IsDBNull(5) ? null : reader.GetString(5),
                VehicleType = reader.IsDBNull(6) ? null : reader.GetString(6),
                VehicleColor = reader.IsDBNull(7) ? null : reader.GetString(7),
                IsActive = reader.GetBoolean(8),
                CreatedDate = reader.GetDateTime(9),
                UpdatedDate = reader.GetDateTime(10),
                Notes = reader.IsDBNull(11) ? null : reader.GetString(11),
                BlockId = reader.IsDBNull(12) ? (int?)null : reader.GetInt32(12),
                ApartmentNumber = reader.IsDBNull(13) ? null : reader.GetString(13),
                Gender = reader.IsDBNull(14) ? null : reader.GetString(14),
                OwnerResidentName = reader.IsDBNull(15) ? null : reader.GetString(15),
                VehicleBrand = reader.IsDBNull(16) ? null : reader.GetString(16),
                VehicleModel = reader.IsDBNull(17) ? null : reader.GetString(17),
                CreatedBy = reader.IsDBNull(18) ? (int?)null : reader.GetInt32(18),
                HasDateBasedAccess = !reader.IsDBNull(19) && reader.GetBoolean(19),
                AccessStartDate = reader.IsDBNull(20) ? (DateTime?)null : reader.GetDateTime(20),
                AccessEndDate = reader.IsDBNull(21) ? (DateTime?)null : reader.GetDateTime(21),
                IsBlacklisted = false,
                HasExcessivePassesAlarm = false,
                IsAccessBlocked = false
            };
        }

        public List<Plate> GetAll()
        {
            var query = @"
                SELECT ID, Plaka, 
                       '' AS PlakaRengi, '' AS PlakaTipi, 
                       Adi AS SahibiAdi, 
                       Gsm AS SahibiTelefon, 
                       '' AS AracTipi, 
                       Renk AS AracRengi, 
                       Aktif, 
                       OlusturmaTarihi, 
                       GuncellemeTarihi, 
                       Bilgi AS Notlar,
                       '' AS BlokID, 
                       Daire AS DaireNo, 
                       Cinsiyet, 
                       Adi AS SakinAdi, 
                       Marka AS AracMarkasi, 
                       Model AS AracModeli, 
                       '' AS Olusturan
                FROM TabloAbone
                WHERE Aktif = 1
                ORDER BY OlusturmaTarihi DESC";

            var plates = new List<Plate>();
            var dt = _db.ExecuteQuery(query);

            foreach (DataRow row in dt.Rows)
            {
                plates.Add(new Plate
                {
                    Id = Convert.ToInt32(row["ID"]),
                    PlateNumber = row["Plaka"].ToString(),
                    PlateColor = row["PlakaRengi"] == DBNull.Value ? null : row["PlakaRengi"].ToString(),
                    PlateType = row["PlakaTipi"] == DBNull.Value ? null : row["PlakaTipi"].ToString(),
                    OwnerName = row["SahibiAdi"] == DBNull.Value ? null : row["SahibiAdi"].ToString(),
                    OwnerPhone = row["SahibiTelefon"] == DBNull.Value ? null : row["SahibiTelefon"].ToString(),
                    VehicleType = row["AracTipi"] == DBNull.Value ? null : row["AracTipi"].ToString(),
                    VehicleColor = row["AracRengi"] == DBNull.Value ? null : row["AracRengi"].ToString(),
                    IsActive = Convert.ToBoolean(row["Aktif"]),
                    CreatedDate = Convert.ToDateTime(row["OlusturmaTarihi"]),
                    UpdatedDate = Convert.ToDateTime(row["GuncellemeTarihi"]),
                    Notes = row["Notlar"] == DBNull.Value ? null : row["Notlar"].ToString(),
                    BlockId = row["BlokID"] == DBNull.Value ? (int?)null : Convert.ToInt32(row["BlokID"]),
                    ApartmentNumber = row["DaireNo"] == DBNull.Value ? null : row["DaireNo"].ToString(),
                    Gender = row["Cinsiyet"] == DBNull.Value ? null : row["Cinsiyet"].ToString(),
                    OwnerResidentName = row["SakinAdi"] == DBNull.Value ? null : row["SakinAdi"].ToString(),
                    VehicleBrand = row["AracMarkasi"] == DBNull.Value ? null : row["AracMarkasi"].ToString(),
                    VehicleModel = row["AracModeli"] == DBNull.Value ? null : row["AracModeli"].ToString()
                });
            }

            return plates;
        }

        public int Add(Plate plate)
        {
            var query = @"
                INSERT INTO TabloAbone (
                    Plaka, Adi, Soyadi, Gsm, Marka, Model, Renk, 
                    Blok, Daire, Cinsiyet, Bilgi, Aktif, OlusturmaTarihi, GuncellemeTarihi
                )
                VALUES (
                    @PlateNumber, @OwnerName, '', @OwnerPhone, 
                    @VehicleBrand, @VehicleModel, @VehicleColor,
                    '', @ApartmentNumber, @Gender, @Notes, @IsActive, GETDATE(), GETDATE()
                );
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            var parameters = new[]
            {
                new SqlParameter("@PlateNumber", plate.PlateNumber),
                new SqlParameter("@OwnerName", (object)plate.OwnerName ?? DBNull.Value),
                new SqlParameter("@OwnerPhone", (object)plate.OwnerPhone ?? DBNull.Value),
                new SqlParameter("@VehicleBrand", (object)plate.VehicleBrand ?? DBNull.Value),
                new SqlParameter("@VehicleModel", (object)plate.VehicleModel ?? DBNull.Value),
                new SqlParameter("@VehicleColor", (object)plate.VehicleColor ?? DBNull.Value),
                new SqlParameter("@ApartmentNumber", (object)plate.ApartmentNumber ?? DBNull.Value),
                new SqlParameter("@Gender", (object)plate.Gender ?? DBNull.Value),
                new SqlParameter("@Notes", (object)plate.Notes ?? DBNull.Value),
                new SqlParameter("@IsActive", plate.IsActive)
            };

            return (int)_db.ExecuteScalar(query, parameters);
        }

        public void Update(Plate plate)
        {
            var query = @"
                UPDATE TabloAbone
                SET 
                    Adi = @OwnerName,
                    Gsm = @OwnerPhone,
                    Marka = @VehicleBrand,
                    Model = @VehicleModel,
                    Renk = @VehicleColor,
                    Daire = @ApartmentNumber,
                    Cinsiyet = @Gender,
                    Bilgi = @Notes,
                    Aktif = @IsActive,
                    GuncellemeTarihi = GETDATE()
                WHERE ID = @Id";

            var parameters = new[]
            {
                new SqlParameter("@Id", plate.Id),
                new SqlParameter("@OwnerName", (object)plate.OwnerName ?? DBNull.Value),
                new SqlParameter("@OwnerPhone", (object)plate.OwnerPhone ?? DBNull.Value),
                new SqlParameter("@VehicleBrand", (object)plate.VehicleBrand ?? DBNull.Value),
                new SqlParameter("@VehicleModel", (object)plate.VehicleModel ?? DBNull.Value),
                new SqlParameter("@VehicleColor", (object)plate.VehicleColor ?? DBNull.Value),
                new SqlParameter("@ApartmentNumber", (object)plate.ApartmentNumber ?? DBNull.Value),
                new SqlParameter("@Gender", (object)plate.Gender ?? DBNull.Value),
                new SqlParameter("@Notes", (object)plate.Notes ?? DBNull.Value),
                new SqlParameter("@IsActive", plate.IsActive)
            };

            _db.ExecuteNonQuery(query, parameters);
        }

        public void Delete(int id)
        {
            var query = "UPDATE TabloAbone SET Aktif = 0 WHERE ID = @Id";
            _db.ExecuteNonQuery(query, new SqlParameter("@Id", id));
        }

        public int GetPlateGroupId(int plateId)
        {
            var query = @"
                SELECT TOP 1 GrupID 
                FROM TabloplakaGecisGruplari 
                WHERE PlakaID = @PlateId";

            var parameters = new[] { new SqlParameter("@PlateId", plateId) };
            var result = _db.ExecuteScalar(query, parameters);
            
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public void UpdatePlateGroup(int plateId, int groupId)
        {
            var deleteQuery = "DELETE FROM TabloplakaGecisGruplari WHERE PlakaID = @PlateId";
            _db.ExecuteNonQuery(deleteQuery, new SqlParameter("@PlateId", plateId));

            if (groupId > 0)
            {
                var insertQuery = @"
                    INSERT INTO TabloplakaGecisGruplari (PlakaID, GrupID) 
                    VALUES (@PlateId, @GroupId)";
                
                var parameters = new[]
                {
                    new SqlParameter("@PlateId", plateId),
                    new SqlParameter("@GroupId", groupId)
                };
                
                _db.ExecuteNonQuery(insertQuery, parameters);
            }
        }
    }
}
