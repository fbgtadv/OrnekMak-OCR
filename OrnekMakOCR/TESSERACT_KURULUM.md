# Tesseract OCR Kurulum Rehberi

## Windows Kurulumu

### Adım 1: Tesseract OCR İndirme ve Kurulum

1. **Tesseract OCR'yi indirin:**
   - Resmi Windows installer: https://github.com/UB-Mannheim/tesseract/wiki
   - Veya direkt indirme linki: https://digi.bib.uni-mannheim.de/tesseract/
   - En son sürümü seçin (ör: `tesseract-ocr-w64-setup-5.x.x.exe`)

2. **Kurulum yapın:**
   - İndirdiğiniz `.exe` dosyasını çalıştırın
   - Kurulum sırasında **"Additional language data"** bölümünden **Türkçe (Turkish)** seçeneğini işaretleyin
   - Varsayılan kurulum yolu: `C:\Program Files\Tesseract-OCR`
   - Kurulumu tamamlayın

### Adım 2: Dil Dosyalarını Kontrol Edin

Kurulumdan sonra şu klasörde dil dosyaları olmalı:
```
C:\Program Files\Tesseract-OCR\tessdata
```

Bu klasörde şu dosyalar olmalı:
- `eng.traineddata` (İngilizce)
- `tur.traineddata` (Türkçe) - eğer kurulumda seçtiyseniz

### Adım 3: Projeye Tessdata Klasörünü Kopyalama

**Seçenek A: Proje klasörüne kopyalama (Önerilen)**

1. Proje klasörünüzde `tessdata` klasörü oluşturun:
   ```
   OrnekMakOCR\tessdata\
   ```

2. Tesseract'ın tessdata klasöründen gerekli dosyaları kopyalayın:
   ```
   C:\Program Files\Tesseract-OCR\tessdata\eng.traineddata
   C:\Program Files\Tesseract-OCR\tessdata\tur.traineddata
   ```
   
   Bu dosyaları şuraya kopyalayın:
   ```
   OrnekMakOCR\tessdata\eng.traineddata
   OrnekMakOCR\tessdata\tur.traineddata
   ```

**Seçenek B: Tesseract'ın tessdata klasörünü kullanma**

Eğer dosyaları kopyalamak istemiyorsanız, programı Tesseract'ın tessdata klasörünü kullanacak şekilde yapılandırabilirsiniz.

### Adım 4: Program Yapılandırması

Program şu anda varsayılan olarak `./tessdata` klasörünü arar. Eğer farklı bir konum kullanmak istiyorsanız, `Program.cs` dosyasını güncelleyin.

## Alternatif: Chocolatey ile Kurulum

Eğer Chocolatey kullanıyorsanız:

```powershell
choco install tesseract
```

Türkçe dil paketi için:
```powershell
choco install tesseract-languages
```

## Türkçe Dil Dosyasını Manuel İndirme

Eğer kurulumda Türkçe dil paketini seçmediyseniz:

1. Türkçe dil dosyasını indirin:
   - https://github.com/tesseract-ocr/tessdata/blob/main/tur.traineddata
   - Veya: https://github.com/tesseract-ocr/tessdata/raw/main/tur.traineddata

2. İndirdiğiniz `tur.traineddata` dosyasını şuraya kopyalayın:
   ```
   C:\Program Files\Tesseract-OCR\tessdata\tur.traineddata
   ```
   veya proje klasörünüze:
   ```
   OrnekMakOCR\tessdata\tur.traineddata
   ```

## Test Etme

Kurulumun başarılı olup olmadığını test etmek için:

1. Komut satırını açın
2. Şu komutu çalıştırın:
   ```cmd
   "C:\Program Files\Tesseract-OCR\tesseract.exe" --version
   ```
3. Tesseract sürüm bilgisini görmelisiniz

Dil dosyalarının yüklü olup olmadığını kontrol etmek için:
```cmd
"C:\Program Files\Tesseract-OCR\tesseract.exe" --list-langs
```

Bu komut yüklü dilleri listeleyecektir. `eng` ve `tur` listede olmalı.

## Sorun Giderme

### Hata: "Failed to initialize Tesseract engine"

**Çözüm:**
- `tessdata` klasörünün doğru konumda olduğundan emin olun
- Dil dosyalarının (`eng.traineddata`, `tur.traineddata`) mevcut olduğunu kontrol edin
- Program çalıştırma dizininden `tessdata` klasörüne erişilebildiğinden emin olun

### Hata: "Language 'tur' not found"

**Çözüm:**
- Türkçe dil dosyasının (`tur.traineddata`) `tessdata` klasöründe olduğundan emin olun
- Dosya adının tam olarak `tur.traineddata` olduğundan emin olun (büyük/küçük harf duyarlı değil)

### Program tessdata klasörünü bulamıyor

**Çözüm:**
- `Program.cs` dosyasında `OcrService` oluşturulurken tessdata yolunu belirtin:
  ```csharp
  var ocrService = new OcrService(@"C:\Program Files\Tesseract-OCR\tessdata");
  ```

## Önerilen Klasör Yapısı

Proje klasörünüz şöyle görünmeli:

```
OrnekMakOCR/
├── tessdata/
│   ├── eng.traineddata
│   └── tur.traineddata
├── Models/
├── Services/
├── Program.cs
└── ...
```

## Notlar

- Tesseract OCR açık kaynaklı ve ücretsizdir
- Dil dosyaları yaklaşık 2-5 MB arasındadır
- Daha fazla dil desteği için ilgili `.traineddata` dosyalarını indirip `tessdata` klasörüne ekleyebilirsiniz

