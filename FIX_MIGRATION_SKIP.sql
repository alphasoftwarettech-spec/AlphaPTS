-- Migration 20260314'ü skip et (zaten kolonlar var mı diye kontrol et)
-- Bu sorunu çözmek için manual adım

-- 1. Lokasyonid kolonu varsa, migration record'unu ekle
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
              WHERE TABLE_NAME = 'TabloKamera' AND COLUMN_NAME = 'Lokasyonid')
BEGIN
    PRINT 'Lokasyonid kolonu yok, ekleniyor...';
    ALTER TABLE TabloKamera ADD Lokasyonid INT NULL;
END;

-- 2. LocationCode kolonu varsa, migration record'unu ekle
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
              WHERE TABLE_NAME = 'TabloKamera' AND COLUMN_NAME = 'LocationCode')
BEGIN
    PRINT 'LocationCode kolonu yok, ekleniyor...';
    ALTER TABLE TabloKamera ADD LocationCode NVARCHAR(256) NULL;
END;

-- 3. Index'leri kontrol et
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TabloKamera_Lokasyonid')
BEGIN
    PRINT 'Index IX_TabloKamera_Lokasyonid oluşturuluyor...';
    CREATE INDEX IX_TabloKamera_Lokasyonid ON TabloKamera(Lokasyonid);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TabloKamera_LocationCode')
BEGIN
    PRINT 'Index IX_TabloKamera_LocationCode oluşturuluyor...';
    CREATE INDEX IX_TabloKamera_LocationCode ON TabloKamera(LocationCode);
END;

-- 4. Migration history'ye kayıt ekle (EF Core uygulandı olarak işaretlensin)
IF NOT EXISTS (SELECT 1 FROM __EFMigrationsHistory WHERE MigrationId = '20260314_AddLocationColumnsToTabloKamera')
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) 
    VALUES ('20260314_AddLocationColumnsToTabloKamera', '8.0.2');
    PRINT 'Migration history güncellendi';
END;

PRINT '[FIX] Migration skip işlemi tamamlandı';
