# 🔍 DEBUG - Lisans ve Plaka İşleme

## Sorun Tanımı
- db_insert.log dosyası yok
- AccessLogRepository.Add() hiç çağrılmıyor
- Plakaları kaydedilmiyor

## Sebep Şenaryoları

### Senaryo 1: Lisans Yok
```csharp
// AccessControlService.ProcessPlateRecognition() satır 59-81
if (license == null)
{
    System.Diagnostics.Debug.WriteLine("❌ Lisans yok - Plaka işlenmiyor");
    return decision; // LogAccess çalışsa bile, abone bilgisi olmayacak
}
```

### Senaryo 2: PlateRecognition Event Gelmiyor
MultiCameraManager'a plaka gelmiyorsa:
- RssCameraEventListener port 8888'de açık değil mi?
- Kamera HTTP POST göndermiyoр mi?
- DahuaCameraService SDK olayı yakalamıyor mu?

### Senaryo 3: LogAccess() Çağrılmıyor
AccessControlService.ProcessPlateRecognition() sonunda LogAccess() çağrılmalı:
```csharp
LogAccess(plateEvent, decision, plate);
```

Bu çağrı yapılmazsa → AccessLogRepository.Add() çalışmaz

## İZLENMESİ GEREKEN ADIMLAR

### 1. Kasa'da Debug Output Kontrol
Visual Studio Output penceresinde:
- `[RSSCAMERA HTTP PUSH]` mesajı var mı?
- `[PROCESS_PLATE_START]` mesajı var mı?
- `[LICENSE_CHECK_ERROR]` mesajı var mı?

### 2. Lisans Kontrol
Registry:
```
HKCU:\Software\AlphaPTS
```

Değer varsa: Lisans OK
Değer yoksa: **Lisans yok = plakaları işlenmiyor**

### 3. Kameranın Çalışıp Çalışmadığı
- Kamera bağlı mı?
- HTTP Push port 8888'e gönderiyoр mu?
- RssCameraEventListener.Start() true return ediyor mu?

### 4. Debug Log Kontrol
```bash
# Terminal'de
Get-Content 'c:\AlphaPTS\Logs\*' | Select-Object -Last 100
```

## ÖNERİLEN FİX

### Option 1: Demo Lisans Ekle
```csharp
// AccessControlService'e test lisansı ekle
var license = new License 
{
    maxCameras = 10,
    expiryDate = DateTime.Now.AddYears(1)
};
```

### Option 2: Lisansı Kaldır (Test İçin)
```csharp
// AccessControlService.ProcessPlateRecognition()
// Satır 59'u temp olarak kaldır:
// if (license == null) ... return; // <-- REMOVE FOR TEST

// Böyle tüm plakaları işle
isLicenseValid = true; // Always true
```

### Option 3: Kamera Entegrasyonunu Test Et
RssCameraEventListener manuel test:
```csharp
var listener = new RssCameraEventListener(8888);
listener.Start();
System.Diagnostics.Debug.WriteLine("Listener started, waiting for plates...");

// Kameradan test POST gönder
```

## SONUÇ

**db_insert.log yoksa:**
1. **Kasa çalışıyor mu?**
2. **Plaka algılanıyor mu?** (debug output'ta gör)
3. **Lisans var mı?**
4. **AccessControlService.LogAccess() çağrılıyor mu?**

Bu dört adımdan biri eksikse, plakaları kaydedilmez.
