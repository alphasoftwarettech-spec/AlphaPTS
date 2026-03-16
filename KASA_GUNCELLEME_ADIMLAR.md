# 🖥️ KASA (UI) GÜNCELLEME ADIMLAR - Tam Kontrol Listesi

## ⚠️ UYARI
Yedekten geri dönüldü. Aşağıdaki adımları **sırasıyla** yapın.

---

## 1️⃣ VERITABANI BAĞLANTISI KAPA
```
- SQL Server Management Studio'yu aç
- Bağlantıyı kapat
- Kasa'daki tüm bağlantıları kapat
- Veritabanı backup'ını kenara al
```

---

## 2️⃣ DATABASE MIGRASYONLARINI ÇALIŞTIR

### Terminal / PowerShell'de:
```bash
cd c:\AlphaPTS\AlphaPTS.API

# Mevcut migrasyonları göster
dotnet ef migrations list

# Database'i güncelle
dotnet ef database update
```

**Beklenen çıktı:**
```
Building...
Build succeeded.
Applying migration '20260314_AddLocationColumnsToTabloKamera'...
Applying migration '20260315_TabloGecisUnifiedDataSource'...
Applying migration '20260315_MigrateUnknownVehiclesToTabloGecis'...
Applying migration '20260315_FixTabloGecisInsert'...
Done.
```

---

## 3️⃣ VERİ KONTROLÜ

Aşağıdaki SQL query'lerini SQL Server Management Studio'da çalıştır:

### 3a. Tablo Kontrolleri
```sql
-- TabloGecis'i kontrol et
SELECT COUNT(*) AS TabloGecis_Toplam FROM TabloGecis;
SELECT COUNT(*) AS TabloGecis_Unknown FROM TabloGecis WHERE AboneID IS NULL;
SELECT COUNT(*) AS TabloGecis_Subscriber FROM TabloGecis WHERE AboneID IS NOT NULL;

-- TabloTanimsizAraclar (eski tablo)
SELECT COUNT(*) AS TabloTanimsizAraclar_Toplam FROM TabloTanimsizAraclar;
```

### 3b. Örnek Kayıt Kontrolü
```sql
-- Son 20 kayıt
SELECT TOP 20 
    Plaka, 
    Tarihsaat, 
    AboneID,
    Yon,
    PlateImagePath,
    VehicleImagePath
FROM TabloGecis
ORDER BY Tarihsaat DESC;

-- Unknown vehicles (AboneID IS NULL)
SELECT TOP 10 
    Plaka, 
    COUNT(*) AS GeçişSayısı,
    MAX(Tarihsaat) AS SonGeçiş
FROM TabloGecis
WHERE AboneID IS NULL
GROUP BY Plaka
ORDER BY MAX(Tarihsaat) DESC;

-- Subscriber vehicles (AboneID IS NOT NULL)
SELECT TOP 10 
    Plaka, 
    COUNT(*) AS GeçişSayısı,
    MAX(Tarihsaat) AS SonGeçiş
FROM TabloGecis
WHERE AboneID IS NOT NULL
GROUP BY Plaka
ORDER BY MAX(Tarihsaat) DESC;
```

---

## 4️⃣ KASA EXECUTABLE'NI GÜNCELLE

### Terminal'de clean build yap:
```bash
cd c:\AlphaPTS

# Build artifacts temizle
dotnet clean --configuration Release

# Rebuild et
dotnet build --configuration Release

# Veya Visual Studio'da:
# Build > Clean Solution
# Build > Build Solution (Release)
```

**Beklenen çıktı:**
```
Build succeeded.
```

---

## 5️⃣ KASA BAŞLAT VE TEST ET

### Kasa.exe'yi başlat:
```
c:\AlphaPTS\AlphaPTS.UI\bin\Release\AlphaPTS.UI.exe
```

### Test Adımları:

#### A. Araç Geçişi Testi
```
✓ Yeni araç geçişi yap (kamera simülasyonu veya real)
✓ 5 saniye bekle
✓ Database'de kaydı kontrol et:
  SELECT TOP 1 * FROM TabloGecis ORDER BY Tarihsaat DESC;
✓ Plaka, Tarihsaat, AboneID (NULL veya ID) görülmeli
```

#### B. Unknown Vehicle Report Testi
```
✓ Forms > Unknown Vehicles Report aç
✓ Rapor yüklense ve araçları göstermeli
✓ Filtreleri test et (Giriş/Çıkış)
✓ Resimleri kontrol et
```

#### C. İstatistik Testi
```
✓ Ana ekrandaki statistics'i kontrol et
✓ "Tanımsız Araçlar" sayısı doğru mı?
✓ "Abone Geçişi" sayısı doğru mı?
```

#### D. Subscriber Araçları Testi
```
✓ Kayıtlı bir plaka (Abone) ekle (TabloAbone'ye manuel ekle):
  INSERT INTO TabloAbone (Plaka, Sahip) VALUES ('34ABC123', 'Test');

✓ O araç geçişi yap
✓ Database'de kontrol et:
  SELECT * FROM TabloGecis WHERE Plaka = '34ABC123' ORDER BY Tarihsaat DESC;
✓ AboneID NULL değil, bir ID değeri olmalı
✓ Statistics'de "Abone Geçişi" artmalı
```

---

## 6️⃣ LOG DOSYALARI KONTROL ET

### Kasa çalışırken oluşan loglar:
```
c:\AlphaPTS\db_insert.log      ← INSERT işlemleri
c:\AlphaPTS\Logs\              ← Sistem logları
```

Bu dosyalarda hata varsa, rapor et.

---

## 7️⃣ EXTRA: PERFORMANS KONTROL

```sql
-- Index'lerin var olduğundan emin ol
SELECT INDEX_NAME, TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES t
INNER JOIN INFORMATION_SCHEMA.STATISTICS s ON t.TABLE_NAME = s.TABLE_NAME
WHERE t.TABLE_NAME = 'TabloGecis'
ORDER BY INDEX_NAME;

-- Beklenen index'ler:
-- IX_TabloGecis_AboneID (yeni)
-- IX_TabloGecis_Plaka_Tarihsaat (yeni)
```

---

## ⚡ PROBLEM ÇÖZME

### Problem: "Column names in each table must be unique"
**Çözüm:**
```sql
-- Migration'ı fix script ile uygula
-- c:\AlphaPTS\FIX_MIGRATION_SKIP.sql dosyasını çalıştır
```

### Problem: Plakaların hala kaydedilmiyorsa
**Debug:**
```
1. db_insert.log dosyasını kontrol et
2. Log'da ADD CALLED yazarsa, error mesajı varsa okumaya başla
3. INSERT SUCCESS yazarsa, SQL Server'da tabloyu kontrol et
4. Yine sorun varsa, AccessLogRepository'deki parametre adlarını kontrol et
```

### Problem: Unknown Vehicle Report boşsa
**Kontrol:**
```sql
-- TabloGecis'te AboneID IS NULL kayıtlar var mı?
SELECT COUNT(*) FROM TabloGecis WHERE AboneID IS NULL;

-- Varsa, query'de WHERE AboneID IS NULL var mı?
-- Yoksa, eski TabloTanimsizAraclar'dan veri migrate etmeliyiz
-- Bkz: c:\AlphaPTS\MIGRATE_TANIMSIZ_TO_GECIS.sql
```

---

## 📝 BİLGİLER

| Dosya | Açıklama |
|-------|----------|
| AccessLogRepository.cs | ✅ Düzeltildi - INSERT query |
| MainFormV2.Statistics.cs | ✅ Düzeltildi - AboneID kontrolleri |
| UnknownVehicleReportForm.cs | ✅ Düzeltildi - TabloGecis + filtreler |
| TabloGecis | ✅ Single source of truth |
| TabloTanimsizAraclar | ⚠️ Deprecated (veri migrate edildi) |

---

## ✅ TAMAMLANDI MI?

- [ ] Migration'lar çalıştı
- [ ] Veri kontrol edildi (TabloGecis kayıt var)
- [ ] Kasa executable rebuild edildi
- [ ] Unknown Vehicle Report test edildi
- [ ] Statistics test edildi
- [ ] Plakaların kaydedildiği doğrulandı
- [ ] Log dosyaları temiz (hata yok)

Tüm kutular işaretlenince, sistem hazır!
