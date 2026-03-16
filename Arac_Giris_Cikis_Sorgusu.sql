-- Araçların Giriş-Çıkış Kayıtları
-- Son 50 işlemi göster

SELECT TOP 50
    ID,
    Plaka,
    Yon AS [Giriş/Çıkış],
    TarihSaat AS [Tarih/Saat],
    Adi AS [Kamera Adı]
FROM TabloGecis
WHERE TarihSaat IS NOT NULL
ORDER BY TarihSaat DESC;

-- ============================================================
-- ÖZET: Bugün kaç araç giriş yaptı?
-- ============================================================
SELECT 
    COUNT(*) AS [Toplam Giriş],
    'Giriş' AS [İşlem Türü]
FROM TabloGecis
WHERE Yon = 'Giriş'
AND CAST(TarihSaat AS DATE) = CAST(GETDATE() AS DATE)
UNION ALL
SELECT 
    COUNT(*) AS [Toplam Çıkış],
    'Çıkış' AS [İşlem Türü]
FROM TabloGecis
WHERE Yon = 'Çıkış'
AND CAST(TarihSaat AS DATE) = CAST(GETDATE() AS DATE);

-- ============================================================
-- Kamera başına giriş-çıkış sayısı
-- ============================================================
SELECT 
    Adi AS [Kamera Adı],
    SUM(CASE WHEN Yon = 'Giriş' THEN 1 ELSE 0 END) AS [Giriş Sayısı],
    SUM(CASE WHEN Yon = 'Çıkış' THEN 1 ELSE 0 END) AS [Çıkış Sayısı],
    COUNT(*) AS [Toplam]
FROM TabloGecis
WHERE CAST(TarihSaat AS DATE) = CAST(GETDATE() AS DATE)
GROUP BY Adi
ORDER BY [Toplam] DESC;
