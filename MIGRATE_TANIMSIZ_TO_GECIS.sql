-- ✅ TabloTanimsizAraclar'dan TabloGecis'e veri taşı
-- UYARI: Backup yapıldığını varsay!

-- 1. Önce TabloTanimsizAraclar'daki verileri göster
SELECT TOP 10 * FROM TabloTanimsizAraclar ORDER BY LastSeenDate DESC;

-- 2. Verileri migrate et
-- TabloTanimsizAraclar'daki araçlar TabloGecis'e INSERT edilir
-- AboneID = NULL olarak kaydedilir (unknown vehicles)

INSERT INTO TabloGecis 
(Plaka, EventType, Tarihsaat, Kameraid, PlateImagePath, VehicleImagePath, 
 VehicleColor, VehicleType, Aciklama, Yon, islemok, AboneID)
SELECT DISTINCT
    tva.PlateNumber,
    'Entry' AS EventType,  -- TabloTanimsizAraclar'da direction yok, default Entry
    tva.LastSeenDate AS Tarihsaat,
    tva.CameraChannel AS Kameraid,
    tva.PlateImagePath,
    tva.VehicleImagePath,
    tva.VehicleColor,
    tva.VehicleType,
    tva.Notes AS Aciklama,
    'Giriş' AS Yon,  -- Default: Giriş (Turkish normalized)
    1 AS islemok,  -- İşlem tamamlandı
    NULL AS AboneID  -- ✅ Unknown vehicles = NULL
FROM TabloTanimsizAraclar tva
WHERE NOT EXISTS (
    -- Zaten TabloGecis'te bu plaka var mı kontrol et
    SELECT 1 FROM TabloGecis tg 
    WHERE UPPER(tg.Plaka) = UPPER(tva.PlateNumber)
      AND ABS(DATEDIFF(MINUTE, tg.Tarihsaat, tva.LastSeenDate)) < 5
)
ORDER BY tva.LastSeenDate DESC;

-- 3. Kaç satır eklendi kontrol et
SELECT 
    (SELECT COUNT(*) FROM TabloGecis) AS 'TabloGecis Total',
    (SELECT COUNT(*) FROM TabloTanimsizAraclar) AS 'TabloTanimsizAraclar Total';

-- 4. Migration başarılı mı kontrol et
SELECT TOP 20 
    Plaka,
    Tarihsaat,
    AboneID,
    PlateImagePath,
    Yon
FROM TabloGecis 
WHERE AboneID IS NULL  -- Unknown vehicles
ORDER BY Tarihsaat DESC;

PRINT '[MIGRATION] TabloTanimsizAraclar -> TabloGecis taşınma tamamlandı!';
PRINT '[INFO] Tüm araçlar artık TabloGecis''te (AboneID IS NULL = Unknown)';
