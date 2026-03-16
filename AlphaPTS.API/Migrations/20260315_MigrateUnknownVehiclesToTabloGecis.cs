using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaPTS.API.Migrations
{
    /// <inheritdoc />
    public partial class MigrateUnknownVehiclesToTabloGecis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
-- ✅ MIGRATION: TabloTanimsizAraclar -> TabloGecis
-- Tüm eski tanımsız araç verilerini TabloGecis'e taşı
-- AboneID = NULL olarak kaydedilir (unknown vehicles olarak tanımlanır)

DECLARE @MigratedCount INT = 0;

-- 1. TabloTanimsizAraclar'daki verileri TabloGecis'e INSERT et
-- Duplicate'leri önlemek için: zaten TabloGecis'te varsa ekle

INSERT INTO TabloGecis 
(Plaka, EventType, Tarihsaat, Kameraid, PlateImagePath, VehicleImagePath, 
 VehicleColor, VehicleType, Aciklama, Yon, islemok, AboneID)
SELECT 
    tva.PlateNumber,
    'Entry' AS EventType,
    tva.LastSeenDate AS Tarihsaat,
    tva.CameraChannel AS Kameraid,
    tva.PlateImagePath,
    tva.VehicleImagePath,
    tva.VehicleColor,
    tva.VehicleType,
    tva.Notes AS Aciklama,
    'Giriş' AS Yon,
    1 AS islemok,
    NULL AS AboneID  -- ✅ Unknown vehicles
FROM TabloTanimsizAraclar tva
WHERE NOT EXISTS (
    -- Zaten var mı kontrol et (plaka + tarih 5 dakika tolerans)
    SELECT 1 FROM TabloGecis tg 
    WHERE UPPER(tg.Plaka) = UPPER(tva.PlateNumber)
      AND ABS(DATEDIFF(MINUTE, tg.Tarihsaat, tva.LastSeenDate)) < 5
);

SET @MigratedCount = @@ROWCOUNT;

PRINT '[MIGRATION] ' + CAST(@MigratedCount AS NVARCHAR(10)) + ' unknown vehicle records migrated to TabloGecis';
PRINT '[INFO] TabloTanimsizAraclar is now deprecated - all data in TabloGecis with AboneID IS NULL';
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ⚠️ Down migration: Silme yapmıyoruz, güvenli olmaz
            migrationBuilder.Sql(@"
PRINT '[MIGRATION DOWN] TabloGecis''te Unknown vehicles (AboneID IS NULL) kaldı';
PRINT '[WARNING] Manual cleanup gerekirse: DELETE FROM TabloGecis WHERE AboneID IS NULL AND Tarihsaat > @MigrationDate';
            ");
        }
    }
}
