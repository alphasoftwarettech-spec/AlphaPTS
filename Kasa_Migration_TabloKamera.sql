-- AlphaPTS Kasa Veritabanı Migration
-- Migration: Add Lokasyonid and LocationCode to TabloKamera
-- Tarih: 2026-03-14

-- ============================================================
-- ADIM 1: Lokasyonid kolonu ekle
-- ============================================================
IF NOT EXISTS (
    SELECT COLUMN_NAME 
    FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME='TabloKamera' 
    AND COLUMN_NAME='Lokasyonid'
)
BEGIN
    ALTER TABLE TabloKamera
    ADD Lokasyonid INT NULL;
    PRINT 'Lokasyonid kolonu eklendi.';
END
ELSE
BEGIN
    PRINT 'Lokasyonid kolonu zaten var.';
END
GO

-- ============================================================
-- ADIM 2: LocationCode kolonu ekle
-- ============================================================
IF NOT EXISTS (
    SELECT COLUMN_NAME 
    FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_NAME='TabloKamera' 
    AND COLUMN_NAME='LocationCode'
)
BEGIN
    ALTER TABLE TabloKamera
    ADD LocationCode NVARCHAR(256) NULL;
    PRINT 'LocationCode kolonu eklendi.';
END
ELSE
BEGIN
    PRINT 'LocationCode kolonu zaten var.';
END
GO

-- ============================================================
-- ADIM 3: Index - Lokasyonid
-- ============================================================
IF NOT EXISTS (
    SELECT name 
    FROM sys.indexes 
    WHERE object_id = OBJECT_ID('TabloKamera')
    AND name = 'IX_TabloKamera_Lokasyonid'
)
BEGIN
    CREATE INDEX IX_TabloKamera_Lokasyonid 
    ON TabloKamera(Lokasyonid);
    PRINT 'Index IX_TabloKamera_Lokasyonid oluşturuldu.';
END
ELSE
BEGIN
    PRINT 'Index IX_TabloKamera_Lokasyonid zaten var.';
END
GO

-- ============================================================
-- ADIM 4: Index - LocationCode (hızlı kamera filtreleme için)
-- ============================================================
IF NOT EXISTS (
    SELECT name 
    FROM sys.indexes 
    WHERE object_id = OBJECT_ID('TabloKamera')
    AND name = 'IX_TabloKamera_LocationCode'
)
BEGIN
    CREATE INDEX IX_TabloKamera_LocationCode 
    ON TabloKamera(LocationCode);
    PRINT 'Index IX_TabloKamera_LocationCode oluşturuldu.';
END
ELSE
BEGIN
    PRINT 'Index IX_TabloKamera_LocationCode zaten var.';
END
GO

-- ============================================================
-- KONTROL: TabloKamera kolonlarını göster
-- ============================================================
SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME='TabloKamera' 
ORDER BY ORDINAL_POSITION;

PRINT '========================================';
PRINT 'Migration tamamlandı!';
PRINT '========================================';
