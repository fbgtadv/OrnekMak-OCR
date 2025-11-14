# OrnekMak OCR - Kullanım Kılavuzu

## İki Çalışma Modu

### 1. Normal Mod (Tek Dosya İşleme)

Tek bir PDF dosyasını işlemek için:

```bash
dotnet run -- "dosya_yolu.pdf"
```

veya

```bash
dotnet run
# Sonra dosya yolunu girin
```

### 2. Watch Mod (Klasör İzleme) ⭐

Bir klasörü izleyip, yeni PDF dosyaları eklendiğinde otomatik işlemek için:

```bash
dotnet run -- --watch "C:\path\to\watch\folder"
```

veya kısa parametre:

```bash
dotnet run -- -w "C:\path\to\watch\folder"
```

Eğer klasör belirtilmezse, varsayılan olarak `watch` klasörü kullanılır (uygulama dizininde).

**Environment Variable ile:**
```bash
$env:WATCH_FOLDER="C:\path\to\watch\folder"
dotnet run -- --watch
```

## Watch Mod Özellikleri

### ✅ Otomatik İşleme
- Klasöre yeni PDF dosyası eklendiğinde otomatik olarak:
  1. OCR/Text extraction yapılır
  2. Sipariş bilgileri parse edilir
  3. JSON dosyası oluşturulur
  4. Manage API'ye kayıt gönderilir
  5. Başarılı olursa dosya `processed` klasörüne taşınır

### 📁 Klasör Yapısı

```
watch/
├── PO MS2563.pdf          (yeni eklenen dosya)
├── PO MS2564.pdf          (işleniyor)
└── processed/
    ├── PO MS2563.pdf      (işlenmiş dosya)
    └── PO MS2563.json     (JSON çıktısı)
```

### 🔄 İşlem Akışı

1. **Dosya Algılama**: FileSystemWatcher yeni PDF dosyalarını algılar
2. **İşleme**: PDF işlenir (OCR, parsing, JSON oluşturma)
3. **API Gönderimi**: Manage API'ye kayıt gönderilir
4. **Dosya Taşıma**: Başarılı olursa `processed` klasörüne taşınır

## Environment Variables

Watch mod için aşağıdaki environment variable'ları ayarlayabilirsiniz:

```bash
# Watch klasörü (opsiyonel)
$env:WATCH_FOLDER="C:\path\to\watch"

# Manage API ayarları
$env:MANAGE_API_URL="http://localhost:8888"
$env:MANAGE_USERNAME="admin"
$env:MANAGE_PASSWORD="arm"
$env:MANAGE_LICENSE_ID="190"
```

## Örnek Kullanım Senaryoları

### Senaryo 1: Tek Dosya İşleme

```bash
cd OrnekMakOCR
dotnet run -- "..\PO MS2563 Coupling shaft list.PDF"
```

### Senaryo 2: Klasör İzleme (Varsayılan Klasör)

```bash
cd OrnekMakOCR
dotnet run -- --watch
# watch/ klasörü otomatik oluşturulur ve izlenir
```

### Senaryo 3: Klasör İzleme (Özel Klasör)

```bash
cd OrnekMakOCR
dotnet run -- --watch "C:\Users\nte\Documents\PDFs"
```

### Senaryo 4: Environment Variables ile

```powershell
$env:WATCH_FOLDER="C:\PDFs"
$env:MANAGE_USERNAME="admin"
$env:MANAGE_PASSWORD="arm"
$env:MANAGE_LICENSE_ID="190"
cd OrnekMakOCR
dotnet run -- --watch
```

## Çıkış

Watch mod'da çıkmak için `Ctrl+C` tuşlarına basın.

## Notlar

- Watch mod'da authentication başlangıçta bir kez yapılır
- İşlenen dosyalar `processed` klasörüne taşınır (başarılı olursa)
- JSON dosyaları aynı klasörde oluşturulur
- Aynı dosya birden fazla kez işlenmez (çakışma önleme mekanizması var)
- Mevcut PDF dosyaları watch mod başlatıldığında otomatik işlenir

## Sorun Giderme

### Authentication Hatası
- Environment variable'ları kontrol edin
- Manage API'nin çalıştığından emin olun
- `MANAGE_API_URL` doğru mu kontrol edin

### Dosya İşlenmiyor
- PDF dosyasının tamamen kopyalandığından emin olun (1 saniye bekleme var)
- Dosya adında özel karakterler var mı kontrol edin
- `processed` klasörüne taşınmış mı kontrol edin

### OCR Hatası
- Tesseract kurulu mu kontrol edin
- `tessdata` klasörü doğru yerde mi kontrol edin

