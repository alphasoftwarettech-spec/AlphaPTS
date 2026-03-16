-- AlphaPTS - Plaka Tanıma ve Erişim Kontrol Sistemi
-- Veritabanı Şeması

-- Plaka Kayıtları Tablosu
CREATE TABLE Plates (
    Id INT PRIMARY KEY IDENTITY(1,1),
    PlateNumber NVARCHAR(20) NOT NULL UNIQUE,
    OwnerName NVARCHAR(100),
    OwnerSurname NVARCHAR(100),
    ContactPhone NVARCHAR(20),
    VehicleType NVARCHAR(50),
    VehicleColor NVARCHAR(50),
    IsActive BIT DEFAULT 1,
    CreatedDate DATETIME DEFAULT GETDATE(),
    UpdatedDate DATETIME DEFAULT GETDATE(),
    CreatedBy INT,
    Notes NVARCHAR(500),
    IsBlacklisted BIT DEFAULT 0,
    BlacklistLevel INT DEFAULT 0,
    BlacklistScenario NVARCHAR(50),
    BlacklistReason NVARCHAR(200),
    SoundActive BIT DEFAULT 0,
    HasExcessivePassesAlarm BIT DEFAULT 0,
    IsAccessBlocked BIT DEFAULT 0
);

-- Senaryo Türleri (VIP, Misafir, Normal, Yasaklı vb.)
CREATE TABLE ScenarioTypes (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(50) NOT NULL UNIQUE,
    Description NVARCHAR(200),
    Priority INT DEFAULT 0,
    Color NVARCHAR(7) -- HEX renk kodu #FF0000
);

-- Plaka-Senaryo İlişkilendirmesi
CREATE TABLE PlateScenarios (
    Id INT PRIMARY KEY IDENTITY(1,1),
    PlateId INT FOREIGN KEY REFERENCES Plates(Id),
    ScenarioTypeId INT FOREIGN KEY REFERENCES ScenarioTypes(Id),
    StartDate DATETIME,
    EndDate DATETIME,
    IsActive BIT DEFAULT 1,
    CreatedDate DATETIME DEFAULT GETDATE()
);

-- Kota Tanımları
CREATE TABLE Quotas (
    Id INT PRIMARY KEY IDENTITY(1,1),
    PlateId INT FOREIGN KEY REFERENCES Plates(Id),
    QuotaType NVARCHAR(50), -- 'Daily', 'Weekly', 'Monthly'
    MaxEntries INT,
    CurrentEntries INT DEFAULT 0,
    ResetDate DATETIME,
    IsActive BIT DEFAULT 1,
    CreatedDate DATETIME DEFAULT GETDATE()
);

-- Giriş-Çıkış Logları
CREATE TABLE AccessLogs (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    PlateNumber NVARCHAR(20) NOT NULL,
    PlateId INT FOREIGN KEY REFERENCES Plates(Id) NULL,
    EventType NVARCHAR(50), -- 'Entry', 'Exit', 'Rejected'
    EventTime DATETIME DEFAULT GETDATE(),
    CameraChannel INT,
    PlateImagePath NVARCHAR(500),
    VehicleImagePath NVARCHAR(500),
    VehicleColor NVARCHAR(50),
    VehicleType NVARCHAR(50),
    LaneNumber INT,
    Speed DECIMAL(5,2),
    IsAuthorized BIT,
    BarrierOpened BIT DEFAULT 0,
    RejectionReason NVARCHAR(200),
    ProcessingTimeMs INT,
    Notes NVARCHAR(500)
);

-- Kamera Tanımları
CREATE TABLE Cameras (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL,
    IpAddress NVARCHAR(50) NOT NULL,
    Port INT DEFAULT 37777,
    Username NVARCHAR(50),
    Password NVARCHAR(100),
    Channel INT DEFAULT 0,
    Location NVARCHAR(100), -- 'Giriş', 'Çıkış'
    IsActive BIT DEFAULT 1,
    LastConnected DATETIME,
    CreatedDate DATETIME DEFAULT GETDATE(),
    
    -- ✨ HOTKEY ATAMASI
    HotKey NVARCHAR(10) DEFAULT '' -- F1, F2, ... F12, veya boş
);

-- Bariyer/Kapı Kontrol Tanımları
CREATE TABLE BarrierDevices (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL,
    DeviceType NVARCHAR(50), -- 'Barrier', 'Gate', 'Door'
    ControlType NVARCHAR(50), -- 'Relay', 'Network', 'Serial'
    ConnectionString NVARCHAR(200),
    CameraId INT FOREIGN KEY REFERENCES Cameras(Id),
    IsActive BIT DEFAULT 1,
    OpenDurationSeconds INT DEFAULT 7,
    CreatedDate DATETIME DEFAULT GETDATE()
);

-- Sistem Ayarları
CREATE TABLE SystemSettings (
    Id INT PRIMARY KEY IDENTITY(1,1),
    SettingKey NVARCHAR(100) NOT NULL UNIQUE,
    SettingValue NVARCHAR(500),
    Description NVARCHAR(200),
    UpdatedDate DATETIME DEFAULT GETDATE()
);

-- Başlangıç Verileri
INSERT INTO ScenarioTypes (Name, Description, Priority, Color) VALUES
('VIP', 'VIP üyeler - sınırsız erişim', 100, '#FFD700'),
('Personel', 'Şirket personeli', 80, '#4169E1'),
('Misafir', 'Geçici ziyaretçiler', 50, '#32CD32'),
('Normal', 'Standart kullanıcılar', 40, '#808080'),
('Yasaklı', 'Erişim engellendi', 0, '#FF0000');

-- Geçiş Grupları (ScenarioTypes özellikleri içerir)
CREATE TABLE TransitionGroups (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(300),
    Priority INT DEFAULT 40,  -- VIP:100, Personel:80, Misafir:50, Normal:40, Yasaklı:0
    Color NVARCHAR(7) DEFAULT '#808080',  -- HEX renk kodu
    IsActive BIT DEFAULT 1,
    CreatedDate DATETIME DEFAULT GETDATE(),
    UpdatedDate DATETIME DEFAULT GETDATE()
);

-- Geçiş Grubu - Kamera İlişkisi
CREATE TABLE TransitionGroupCameras (
    Id INT PRIMARY KEY IDENTITY(1,1),
    TransitionGroupId INT FOREIGN KEY REFERENCES TransitionGroups(Id) ON DELETE CASCADE,
    CameraId INT FOREIGN KEY REFERENCES Cameras(Id) ON DELETE CASCADE,
    CreatedDate DATETIME DEFAULT GETDATE()
);

-- Geçiş Grubu - Zaman Aralıkları (7 gün)
CREATE TABLE TransitionGroupSchedules (
    Id INT PRIMARY KEY IDENTITY(1,1),
    TransitionGroupId INT FOREIGN KEY REFERENCES TransitionGroups(Id) ON DELETE CASCADE,
    DayOfWeek INT, -- 0=Pazar, 1=Pazartesi, ..., 6=Cumartesi
    StartTime TIME,
    EndTime TIME,
    IsActive BIT DEFAULT 1,
    CreatedDate DATETIME DEFAULT GETDATE()
);

-- Plaka - Geçiş Grubu İlişkisi
CREATE TABLE PlateTransitionGroups (
    Id INT PRIMARY KEY IDENTITY(1,1),
    PlateId INT FOREIGN KEY REFERENCES Plates(Id) ON DELETE CASCADE,
    TransitionGroupId INT FOREIGN KEY REFERENCES TransitionGroups(Id) ON DELETE CASCADE,
    CreatedDate DATETIME DEFAULT GETDATE()
);

-- Araçların Geçerli Durumu (İçerde/Dışarda)
CREATE TABLE PlateCurrentVehicles (
    Id INT PRIMARY KEY IDENTITY(1,1),
    PlateId INT FOREIGN KEY REFERENCES Plates(Id) ON DELETE CASCADE UNIQUE,
    IsInside BIT DEFAULT 0,
    LastEntryTime DATETIME,
    LastExitTime DATETIME,
    UpdatedDate DATETIME DEFAULT GETDATE()
);

-- Tanımsız Araçlar Tablosu
CREATE TABLE UnknownVehicles (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    PlateNumber NVARCHAR(20) NOT NULL,
    FirstSeenDate DATETIME DEFAULT GETDATE(),
    LastSeenDate DATETIME DEFAULT GETDATE(),
    OccurrenceCount INT DEFAULT 1,
    VehicleImagePath NVARCHAR(500),
    PlateImagePath NVARCHAR(500),
    VehicleColor NVARCHAR(50),
    VehicleType NVARCHAR(50),
    CameraChannel INT,
    IsApproved BIT DEFAULT 0,
    ApprovedDate DATETIME,
    ApprovedBy NVARCHAR(100),
    IsRejected BIT DEFAULT 0,
    Notes NVARCHAR(500)
);

CREATE INDEX IX_UnknownVehicles_PlateNumber ON UnknownVehicles(PlateNumber);
CREATE INDEX IX_UnknownVehicles_FirstSeenDate ON UnknownVehicles(FirstSeenDate DESC);

INSERT INTO SystemSettings (SettingKey, SettingValue, Description) VALUES
('AutoOpenBarrier', 'true', 'Otomatik bariyer açma'),
('SaveImages', 'true', 'Plaka görüntülerini kaydet'),
('ImagePath', 'C:\AlphaPTS\Images', 'Görüntü kayıt yolu'),
('LogRetentionDays', '90', 'Log saklama süresi (gün)'),
('UnknownVehicleAutoOpen', 'false', 'Tanımsız araçlara otomatik bariyer aç'),
('KeyboardShortcutsEnabled', 'true', 'Klavye kısayollarını aktif et'),
('BarrierOpenDuration', '7', 'Bariyer açma süresi (saniye)');
