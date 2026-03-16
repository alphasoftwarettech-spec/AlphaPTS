# 🖥️ KASA TEST - TabloGecis Migration

## ✅ Build Durum
```
Build BAŞARILI ✓
Executable: c:\AlphaPTS\AlphaPTS.UI\bin\Release\AlphaPTS.UI.exe
```

---

## 1️⃣ DATABASE MIGRATION ÇALIŞTIR

**Terminal/PowerShell:**
```bash
cd c:\AlphaPTS\AlphaPTS.API
dotnet ef database update
```

**Beklenen:** Hiçbir hata yoksa devam et.

---

## 2️⃣ VERITABANI KONTROL

**SQL Server Management Studio'da çalıştır:**

### 2a. Tablo Veri Sayıları
```sql
-- TabloGecis kayıt sayısı
SELECT COUNT(*) AS 'TabloGecis Toplam' FROM TabloGecis;

-- Unknown vehicles (AboneID IS NULL)
SELECT COUNT(*) AS 'Unknown Vehicles' FROM TabloGecis WHERE AboneID IS NULL;

-- Subscriber vehicles (AboneID IS NOT NULL)  
SELECT COUNT(*) AS 'Subscriber Vehicles' FROM TabloGecis WHERE AboneID IS NOT NULL;

-- TabloTanimsizAraclar (eski, deprecated)
SELECT COUNT(*) AS 'TabloTanimsizAraclar' FROM TabloTanimsizAraclar;
```

**Beklenen:**
- TabloGecis: > 0 (geçiş kayıtları var)
- Unknown Vehicles: > 0
- TabloTanimsizAraclar: 0 veya eski veriler

### 2b. Örnek Kayıtlar
```sql
-- Son 5 geçiş kaydı
SELECT TOP 5
    Plaka,
    Tarihsaat,
    AboneID,
    Yon,
    PlateImagePath,
    VehicleImagePath
FROM TabloGecis
ORDER BY Tarihsaat DESC;
```

**Beklenen:**
- Plaka: Plaka numarası (örn: 34ABC123)
- Tarihsaat: Geçerli tarih/saat
- AboneID: NULL (unknown) veya bir ID (subscriber)
- Yon: 'Giriş' veya 'Çıkış'
- PlateImagePath: Dosya yolu veya NULL
- VehicleImagePath: Dosya yolu veya NULL

---

## 3️⃣ KASA ÇALIŞTIR

```
c:\AlphaPTS\AlphaPTS.UI\bin\Release\AlphaPTS.UI.exe
```

**Beklenen:** Kasa başlasın, veritabanı hatası olmasın.

---

## 4️⃣ TEST: Tanımsız Araç Raporu

**Kasa'da:**
1. **Menü** → **Forms** → **Unknown Vehicles Report** aç
2. **Beklenen:**
   - ✅ Rapor yüklense (veri yok ise hata göstermemeli)
   - ✅ Araçlar listelensin (eğer tabloGecis'te AboneID IS NULL varsa)
   - ✅ Filtreler çalışsın (Giriş/Çıkış)
   - ✅ Resimleri yüklensin

### 4a. Filtreleri Test Et
```
- Header'da "EventType" sütununa tıkla
- "Giriş" seçeneği tıkla → Sadece Giriş kayıtları görsün
- Tekrar tıkla, "Çıkış" seçeneği → Sadece Çıkış kayıtları görsün
- "Tümü" seçeneği → Tümünü görsün
```

**Beklenen:** Filtreler çalışsın, hiçbir SQL hatası olmasın.

### 4b. Arama Testi
```
- "Ara" textbox'ına bir plaka yazınız (örn: 34ABC)
- Enter veya çıkıp geri gel
```

**Beklenen:** Arama çalışsın, sadece ilgili araçlar görünsün.

### 4c. Rapor Dışa Aktar
```
- "Dışarıya Aktar" butonu tıkla
- PDF veya Excel formatı seç
- Dosya oluşturuldu mu kontrol et
```

**Beklenen:** Rapor başarıyla dışa aktarılsın.

---

## 5️⃣ TEST: İstatistikler

**Kasa ana ekranında:**
1. İstatistik panelini bul
2. Kontrol et:
   - ✅ "Toplam Araç" sayısı mantıklı mı?
   - ✅ "Tanımsız Araçlar" sayısı > 0 mı?
   - ✅ "Abone Geçişi" sayısı doğru mu?
   - ✅ "Kara Liste" sayısı doğru mu?

**Beklenen:** Sayılar SQL sorgusu ile uyumlu olsun.

---

## 6️⃣ TEST: Yeni Araç Geçişi

Eğer kamerayla entegration varsa:

1. **Canlı araç geçişi yap** (veya test kamerası çalıştır)
2. **5 saniye bekle**
3. **SQL Server'da kontrol et:**
```sql
SELECT TOP 1 * FROM TabloGecis ORDER BY Tarihsaat DESC;
```

**Beklenen:**
- ✅ Yeni kayıt görülsün
- ✅ Plaka doğru olsun
- ✅ AboneID NULL (unknown) veya ID (subscriber) olsun
- ✅ PlateImagePath ve VehicleImagePath dolu olsun

---

## 7️⃣ TEST: Subscriber Aracı

Abone aracıyla test etmek için:

1. **TabloAbone'ye test aracı ekle:**
```sql
INSERT INTO TabloAbone (Plaka, Sahip, Aktif)
VALUES ('TEST001', 'Test Aracı', 1);
```

2. **O araç geçişi yap** (veya manual test)
3. **SQL Server'da kontrol et:**
```sql
SELECT TOP 1 * FROM TabloGecis 
WHERE Plaka = 'TEST001' 
ORDER BY Tarihsaat DESC;
```

**Beklenen:**
- ✅ AboneID NULL değil, bir ID olsun (TabloAbone.ID)
- ✅ Unknown Vehicle Report'ta görsünmesin
- ✅ İstatistikte "Abone Geçişi" artmalı

---

## ⚠️ HATA ÇÖZÜMLEME

### Hata: "Invalid object name 'TabloTanimsizAraclar'"
**Çözüm:** Kodda TabloTanimsizAraclar referans yoksa, sorgu TabloGecis'ten çalışmalı
- Kontrol: c:/AlphaPTS/AlphaPTS.UI/Forms/UnknownVehicleReportForm.cs satır 145+
- Düzeltildi mi? ✅ Evet (TabloGecis'e geçirildi)

### Hata: "AboneID IS NULL" kayıtları yok
**Çözüm:** Eski verileri migrate et
```sql
-- c:/AlphaPTS/MIGRATE_TANIMSIZ_TO_GECIS.sql çalıştır
```

### Hata: Resimleri yüklenmiyor
**Çözüm:**
1. PlateImagePath / VehicleImagePath NULL mu kontrol et
2. Dosya yolu geçerli mi kontrol et
3. `ImagePathHelper.ResolveExistingPath()` debug et

### Hata: İstatistik sayıları yanlış
**Çözüm:** MainFormV2.Statistics.cs kontrol et
```csharp
// Satır 81-82: AboneID mantığı doğru mu?
bool isSubscriber = log.SubscriberId.HasValue && log.SubscriberId.Value > 0;
bool isUnknown = !log.SubscriberId.HasValue || log.SubscriberId.Value <= 0;
```

---

## 📋 TEST KONTROL LİSTESİ

- [ ] Build başarılı
- [ ] Migration çalıştı
- [ ] TabloGecis kayıtlar var
- [ ] Unknown Vehicle Report açıldı
- [ ] Filtreler çalışıyor
- [ ] Arama çalışıyor
- [ ] İstatistikler doğru
- [ ] Yeni araç geçişi kaydediliyor
- [ ] Subscriber araç testi yapıldı
- [ ] Hata yok

---

## ✅ TAMAMLANDI MI?

Tüm testler başarılıysa:
- **Sistem production'a hazır!**
- Database: TabloGecis ✅
- UI: Unknown Vehicle Report ✅
- Code: AccessLogRepository ✅
