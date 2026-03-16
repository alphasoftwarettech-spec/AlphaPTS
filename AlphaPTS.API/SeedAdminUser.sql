-- ✅ Admin User Seed Data
-- Password: Admin@123
-- SHA256 Hash: CxTWyKT6PzwD4+8jPT8/Pz8/Pw==

-- Mevcut verileri temizle
DELETE FROM Quotas;
DELETE FROM Cameras;
DELETE FROM Subscribers;
DELETE FROM Users;

INSERT INTO Users (Username, Password, FullName, Email, Role, IsActive, CreatedAt)
VALUES 
    ('admin', 'CxTWyKT6PzwD4+8jPT8/Pz8/Pw==', 'Administrator', 'admin@alphats.com', 'Admin', 1, GETDATE()),
    ('manager', 'CxTWyKT6PzwD4+8jPT8/Pz8/Pw==', 'Manager', 'manager@alphats.com', 'Manager', 1, GETDATE()),
    ('user', 'CxTWyKT6PzwD4+8jPT8/Pz8/Pw==', 'User', 'user@alphats.com', 'User', 1, GETDATE());

-- ✅ Test Subscriber Data
INSERT INTO Subscribers (PlateNumber, OwnerName, OwnerSurname, PhoneNumber, VehicleBrand, VehicleModel, VehicleColor, Block, Apartment, Gender, Notes, IsActive, CreatedAt, CreatedBy)
VALUES 
    ('34PN3954', 'Ahmet', 'Yılmaz', '5551234567', 'Toyota', 'Corolla', 'Silver', 'A', '101', 'M', 'Test abone 1', 1, GETDATE(), 'admin'),
    ('17FS696', 'Fatma', 'Kaya', '5552345678', 'Honda', 'Civic', 'Black', 'B', '202', 'F', 'Test abone 2', 1, GETDATE(), 'admin'),
    ('35AB123', 'Mehmet', 'Demir', '5553456789', 'Ford', 'Focus', 'White', 'C', '303', 'M', 'Test abone 3', 1, GETDATE(), 'admin');

-- ✅ Test Camera Data
INSERT INTO Cameras (Name, IpAddress, Port, Location, Type, Channel, IsActive, HlsUrl)
VALUES 
    ('Kamera 1 - Giriş', '192.168.1.36', 554, 'Ana Giriş', 'Entry', 1, 1, 'http://192.168.1.36:5000/streams/cam1/stream.m3u8'),
    ('Kamera 2 - Çıkış', '192.168.1.36', 554, 'Ana Çıkış', 'Exit', 2, 1, 'http://192.168.1.36:5000/streams/cam2/stream.m3u8');

-- ✅ Test Quota Data (Aboneler için aylık giriş kotası)
INSERT INTO Quotas (SubscriberId, PlateNumber, MonthlyEntries, CurrentEntries, QuotaResetDate, IsUnlimited)
VALUES 
    (1, '34PN3954', 30, 0, DATEADD(MONTH, 1, GETDATE()), 0),
    (2, '17FS696', 30, 0, DATEADD(MONTH, 1, GETDATE()), 0),
    (3, '35AB123', 0, 0, DATEADD(MONTH, 1, GETDATE()), 1);

-- ✅ Kontrol
SELECT 'Users' AS TableName, COUNT(*) AS RecordCount FROM Users
UNION ALL
SELECT 'Subscribers', COUNT(*) FROM Subscribers
UNION ALL
SELECT 'Cameras', COUNT(*) FROM Cameras
UNION ALL
SELECT 'Quotas', COUNT(*) FROM Quotas;
