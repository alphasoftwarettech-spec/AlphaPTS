-- Existing Plates Tablosuna Yeni Kolonlar Ekle
-- Bu script var olan database'de çalıştırılmalıdır

-- IsBlacklisted kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'IsBlacklisted')
BEGIN
    ALTER TABLE Plates ADD IsBlacklisted BIT DEFAULT 0;
    PRINT 'IsBlacklisted kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'IsBlacklisted kolonu zaten var';
END

-- HasExcessivePassesAlarm kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'HasExcessivePassesAlarm')
BEGIN
    ALTER TABLE Plates ADD HasExcessivePassesAlarm BIT DEFAULT 0;
    PRINT 'HasExcessivePassesAlarm kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'HasExcessivePassesAlarm kolonu zaten var';
END

-- IsAccessBlocked kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'IsAccessBlocked')
BEGIN
    ALTER TABLE Plates ADD IsAccessBlocked BIT DEFAULT 0;
    PRINT 'IsAccessBlocked kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'IsAccessBlocked kolonu zaten var';
END

-- OwnerSurname kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'OwnerSurname')
BEGIN
    ALTER TABLE Plates ADD OwnerSurname NVARCHAR(100);
    PRINT 'OwnerSurname kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'OwnerSurname kolonu zaten var';
END

-- CreatedBy kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'CreatedBy')
BEGIN
    ALTER TABLE Plates ADD CreatedBy INT;
    PRINT 'CreatedBy kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'CreatedBy kolonu zaten var';
END

-- BlacklistLevel kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'BlacklistLevel')
BEGIN
    ALTER TABLE Plates ADD BlacklistLevel INT DEFAULT 0;
    PRINT 'BlacklistLevel kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'BlacklistLevel kolonu zaten var';
END

-- BlacklistScenario kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'BlacklistScenario')
BEGIN
    ALTER TABLE Plates ADD BlacklistScenario NVARCHAR(50);
    PRINT 'BlacklistScenario kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'BlacklistScenario kolonu zaten var';
END

-- BlacklistReason kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'BlacklistReason')
BEGIN
    ALTER TABLE Plates ADD BlacklistReason NVARCHAR(200);
    PRINT 'BlacklistReason kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'BlacklistReason kolonu zaten var';
END

-- SoundActive kolonu ekle
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Plates' AND COLUMN_NAME = 'SoundActive')
BEGIN
    ALTER TABLE Plates ADD SoundActive BIT DEFAULT 0;
    PRINT 'SoundActive kolonu eklendi';
END
ELSE
BEGIN
    PRINT 'SoundActive kolonu zaten var';
END

-- dbo.Blacklist tablosuna OwnerName kolonu ekle
IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Blacklist')
BEGIN
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Blacklist' AND COLUMN_NAME = 'OwnerName')
    BEGIN
        ALTER TABLE dbo.Blacklist ADD OwnerName NVARCHAR(100);
        PRINT 'dbo.Blacklist.OwnerName kolonu eklendi';
    END
    ELSE
    BEGIN
        PRINT 'dbo.Blacklist.OwnerName kolonu zaten var';
    END
    
    -- dbo.Blacklist tablosuna OwnerSurname kolonu ekle
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Blacklist' AND COLUMN_NAME = 'OwnerSurname')
    BEGIN
        ALTER TABLE dbo.Blacklist ADD OwnerSurname NVARCHAR(100);
        PRINT 'dbo.Blacklist.OwnerSurname kolonu eklendi';
    END
    ELSE
    BEGIN
        PRINT 'dbo.Blacklist.OwnerSurname kolonu zaten var';
    END
    
    -- dbo.Blacklist tablosuna Level kolonu ekle
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Blacklist' AND COLUMN_NAME = 'Level')
    BEGIN
        ALTER TABLE dbo.Blacklist ADD Level INT DEFAULT 0;
        PRINT 'dbo.Blacklist.Level kolonu eklendi';
    END
    ELSE
    BEGIN
        PRINT 'dbo.Blacklist.Level kolonu zaten var';
    END
    
    -- dbo.Blacklist tablosuna Scenario kolonu ekle
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Blacklist' AND COLUMN_NAME = 'Scenario')
    BEGIN
        ALTER TABLE dbo.Blacklist ADD Scenario NVARCHAR(50);
        PRINT 'dbo.Blacklist.Scenario kolonu eklendi';
    END
    ELSE
    BEGIN
        PRINT 'dbo.Blacklist.Scenario kolonu zaten var';
    END
    
    -- dbo.Blacklist tablosuna Reason kolonu ekle
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Blacklist' AND COLUMN_NAME = 'Reason')
    BEGIN
        ALTER TABLE dbo.Blacklist ADD Reason NVARCHAR(200);
        PRINT 'dbo.Blacklist.Reason kolonu eklendi';
    END
    ELSE
    BEGIN
        PRINT 'dbo.Blacklist.Reason kolonu zaten var';
    END
    
    -- dbo.Blacklist tablosuna SoundActive kolonu ekle
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Blacklist' AND COLUMN_NAME = 'SoundActive')
    BEGIN
        ALTER TABLE dbo.Blacklist ADD SoundActive BIT DEFAULT 0;
        PRINT 'dbo.Blacklist.SoundActive kolonu eklendi';
    END
    ELSE
    BEGIN
        PRINT 'dbo.Blacklist.SoundActive kolonu zaten var';
    END
    
    -- dbo.Blacklist tablosuna CreatedDate kolonu ekle
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Blacklist' AND COLUMN_NAME = 'CreatedDate')
    BEGIN
        ALTER TABLE dbo.Blacklist ADD CreatedDate DATETIME DEFAULT GETDATE();
        PRINT 'dbo.Blacklist.CreatedDate kolonu eklendi';
    END
    ELSE
    BEGIN
        PRINT 'dbo.Blacklist.CreatedDate kolonu zaten var';
    END
END
ELSE
BEGIN
    PRINT 'dbo.Blacklist tablosu bulunamadi';
END
