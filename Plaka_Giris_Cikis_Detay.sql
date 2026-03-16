-- Plakaların Giriş-Çıkış Detayı (Sıralanmış)
-- Her plaka için giriş ve çıkış zamanı beraber göster

SELECT 
    tg.Plaka,
    tg.Yon AS [İşlem],
    tg.TarihSaat AS [Zaman],
    tk.Adi AS [Kamera],
    ROW_NUMBER() OVER (PARTITION BY tg.Plaka ORDER BY tg.TarihSaat) AS [Sıra]
FROM TabloGecis tg
LEFT JOIN TabloKamera tk ON tg.Kameraid = tk.ID
WHERE tg.TarihSaat IS NOT NULL
  AND CAST(tg.TarihSaat AS DATE) = CAST(GETDATE() AS DATE)
ORDER BY tg.Plaka, tg.TarihSaat;

-- ============================================================
-- Plaka başına Giriş-Çıkış Çifti (İç İçe Göster)
-- ============================================================
SELECT 
    tg.Plaka,
    STRING_AGG(
        CASE 
            WHEN tg.Yon = 'Giriş' THEN '📥 ' + FORMAT(tg.TarihSaat, 'HH:mm:ss')
            WHEN tg.Yon = 'Çıkış' THEN '📤 ' + FORMAT(tg.TarihSaat, 'HH:mm:ss')
            ELSE tg.Yon + ' ' + FORMAT(tg.TarihSaat, 'HH:mm:ss')
        END,
        ' → '
    ) WITHIN GROUP (ORDER BY tg.TarihSaat) AS [Giriş-Çıkış Sırası],
    COUNT(*) AS [İşlem Sayısı]
FROM TabloGecis tg
WHERE tg.TarihSaat IS NOT NULL
  AND CAST(tg.TarihSaat AS DATE) = CAST(GETDATE() AS DATE)
GROUP BY tg.Plaka
ORDER BY [İşlem Sayısı] DESC, tg.Plaka;

-- ============================================================
-- Belirli bir plakayı ara (Örn: ABC123)
-- ============================================================
-- Aşağıdaki query'i çalıştırmadan önce ABC123'ü aradığınız plakayla değiştirin
DECLARE @Plaka NVARCHAR(50) = 'ABC123';

SELECT 
    tg.Plaka,
    tg.Yon AS [Giriş/Çıkış],
    FORMAT(tg.TarihSaat, 'yyyy-MM-dd HH:mm:ss') AS [Tarih Saat],
    tk.Adi AS [Kamera Adı],
    tg.ID AS [Kayıt ID]
FROM TabloGecis tg
LEFT JOIN TabloKamera tk ON tg.Kameraid = tk.ID
WHERE tg.Plaka = @Plaka
ORDER BY tg.TarihSaat DESC;
