-- Test: Giriş ve Çıkış Kayıtları (Son 50 kayıt)
SELECT TOP 50
    Plaka AS [Plaka Numarası],
    EventType AS [Olay Türü],
    Yon AS [Yön],
    Tarihsaat AS [Tarih-Saat],
    Kameraid AS [Kamera ID],
    islemok AS [İşlem OK],
    PlateImagePath AS [Plaka Resmi],
    VehicleImagePath AS [Araç Resmi]
FROM TabloGecis
ORDER BY Tarihsaat DESC;

-- Özet: Plakaya göre giriş-çıkış sayısı
SELECT 
    Plaka AS [Plaka],
    COUNT(*) AS [Toplam Geçiş],
    SUM(CASE WHEN EventType = 'Entry' OR EventType = 'Giriş' THEN 1 ELSE 0 END) AS [Giriş Sayısı],
    SUM(CASE WHEN EventType = 'Exit' OR EventType = 'Çıkış' THEN 1 ELSE 0 END) AS [Çıkış Sayısı],
    MIN(Tarihsaat) AS [İlk Geçiş],
    MAX(Tarihsaat) AS [Son Geçiş]
FROM TabloGecis
GROUP BY Plaka
ORDER BY [Toplam Geçiş] DESC;

-- Test: Son 24 saat içindeki giriş-çıkış kayıtları
SELECT 
    Plaka,
    EventType,
    Yon,
    Tarihsaat,
    Kameraid,
    CONVERT(VARCHAR(19), Tarihsaat, 120) AS [Tarih Saat]
FROM TabloGecis
WHERE Tarihsaat >= DATEADD(DAY, -1, CAST(GETDATE() AS DATE))
ORDER BY Tarihsaat DESC;
