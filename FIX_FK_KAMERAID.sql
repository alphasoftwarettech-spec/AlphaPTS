-- ============================================
-- TabloGecis.Kameraid FK sorununu düzelt
-- CameraChannel=0 olan kayıtlar FK hatası veriyor
-- ============================================

-- 1. Mevcut FK constraint'i bul ve kaldır
DECLARE @fkName NVARCHAR(200);
SELECT @fkName = fk.name
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
INNER JOIN sys.columns c ON fkc.parent_column_id = c.column_id AND fkc.parent_object_id = c.object_id
WHERE OBJECT_NAME(fk.parent_object_id) = 'TabloGecis'
  AND c.name = 'Kameraid';

IF @fkName IS NOT NULL
BEGIN
    EXEC('ALTER TABLE TabloGecis DROP CONSTRAINT [' + @fkName + ']');
    PRINT 'FK constraint silindi: ' + @fkName;
END
ELSE
    PRINT 'FK constraint bulunamadı (zaten yok veya farklı isimde)';

-- 2. Kameraid sütununu nullable yap
ALTER TABLE TabloGecis ALTER COLUMN Kameraid INT NULL;
PRINT 'Kameraid nullable yapıldı';

-- 3. Mevcut Kameraid=0 olan kayıtları düzelt (ilk aktif kameraya ata veya NULL yap)
DECLARE @firstCamId INT;
SELECT TOP 1 @firstCamId = ID FROM TabloKamera WHERE Aktif = 1 ORDER BY ID;

IF @firstCamId IS NOT NULL
BEGIN
    UPDATE TabloGecis SET Kameraid = @firstCamId WHERE Kameraid = 0;
    PRINT 'Kameraid=0 kayıtlar ' + CAST(@firstCamId AS VARCHAR) + ' olarak güncellendi';
END
ELSE
BEGIN
    UPDATE TabloGecis SET Kameraid = NULL WHERE Kameraid = 0;
    PRINT 'Kameraid=0 kayıtlar NULL yapıldı';
END

-- 4. Yeni FK constraint'i SET NULL ile ekle
ALTER TABLE TabloGecis
ADD CONSTRAINT FK_TabloGecis_TabloKamera
FOREIGN KEY (Kameraid) REFERENCES TabloKamera(ID)
ON DELETE SET NULL;
PRINT 'Yeni FK constraint eklendi (ON DELETE SET NULL)';

-- 5. Kontrol
SELECT 'Kameraid=0 kalan kayıt sayısı' AS Kontrol, COUNT(*) AS Sayi 
FROM TabloGecis WHERE Kameraid = 0;

SELECT 'NULL Kameraid kayıt sayısı' AS Kontrol, COUNT(*) AS Sayi 
FROM TabloGecis WHERE Kameraid IS NULL;
