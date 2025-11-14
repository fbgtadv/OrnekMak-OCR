# OrnekMak OCR - Sipariş Formu İşleme Sistemi

Bu proje, PDF formatındaki sipariş formlarını işleyerek metin çıkarır ve JSON formatında analiz eder.

## Özellikler

- **Dijital PDF Desteği**: Metin tabanlı PDF'lerden doğrudan metin çıkarır
- **Görüntü Tabanlı PDF Desteği**: Taranmış PDF'ler için OCR (Optical Character Recognition) kullanır
- **Otomatik Format Analizi**: PDF'in metin tabanlı mı görüntü tabanlı mı olduğunu otomatik tespit eder
- **JSON Çıktı**: Çıkarılan bilgileri JSON formatında kaydeder
- **Türkçe Dil Desteği**: Tesseract OCR ile Türkçe ve İngilizce dil desteği

## Gereksinimler

1. **.NET 8.0 SDK** veya üzeri
2. **Tesseract OCR** ve dil veri dosyaları

### Tesseract OCR Kurulumu

#### Windows:
1. Tesseract OCR'yi indirin: https://github.com/UB-Mannheim/tesseract/wiki
2. Kurulum yapın (varsayılan yol: `C:\Program Files\Tesseract-OCR`)
3. Türkçe dil paketini indirin ve `tessdata` klasörüne kopyalayın
4. Proje klasöründe `tessdata` klasörü oluşturun ve dil dosyalarını kopyalayın:
   - `eng.traineddata`
   - `tur.traineddata`

Alternatif olarak, Tesseract'ın kurulu olduğu `tessdata` klasörünün yolunu program başlatılırken belirtebilirsiniz.

## Kullanım

### Komut Satırından:

```bash
cd OrnekMakOCR
dotnet run -- "path/to/your/document.pdf"
```

### Program İçinden:

Program çalıştırıldığında, eğer komut satırından dosya yolu verilmezse, dosya yolunu girmeniz istenir.

## Çıktı Formatı

Program, PDF'ten çıkarılan bilgileri aşağıdaki JSON formatında kaydeder:

```json
{
  "OrderNumber": "PO MS2563",
  "OrderDate": "01/01/2024",
  "Supplier": "Tedarikçi Adı",
  "Customer": "Müşteri Adı",
  "DeliveryDate": "15/01/2024",
  "TotalAmount": "1000.00",
  "Products": [
    {
      "ItemNumber": "ITEM001",
      "Description": "Ürün Açıklaması",
      "Quantity": "10",
      "UnitPrice": "100.00",
      "TotalPrice": "1000.00"
    }
  ]
}
```

## Görüntü Tabanlı PDF'ler İçin Not

Görüntü tabanlı (taranmış) PDF'ler için PDF'i görüntüye dönüştürme özelliği şu anda tam desteklenmemektedir. Bu durumda:

1. PDF'i manuel olarak görüntü formatına (PNG/JPG) dönüştürebilirsiniz
2. Veya alternatif bir PDF-to-image aracı kullanabilirsiniz (ör: ImageMagick, Ghostscript)

## Proje Yapısı

```
OrnekMakOCR/
├── Models/
│   ├── Order.cs          # Sipariş modeli
│   └── Product.cs         # Ürün modeli
├── Services/
│   ├── IPdfService.cs     # PDF servis arayüzü
│   ├── PdfService.cs      # PDF işleme servisi
│   ├── IOcrService.cs     # OCR servis arayüzü
│   ├── OcrService.cs      # OCR işleme servisi
│   ├── IParserService.cs  # Parser servis arayüzü
│   ├── ParserService.cs  # Metin analiz servisi
│   └── JsonService.cs     # JSON çıktı servisi
├── Program.cs             # Ana program
└── README.md              # Bu dosya
```

## Geliştirme Notları

- Parser servisi, sabit formata göre çalışır. Farklı formatlar için `ParserService.cs` dosyasındaki regex pattern'leri güncellemeniz gerekebilir.
- OCR kalitesi, görüntü kalitesine bağlıdır. Daha iyi sonuçlar için yüksek çözünürlüklü görüntüler kullanın.

## Lisans

Bu proje özel kullanım içindir.

