using OrnekMakOCR.Services;
using OrnekMakOCR.Models;

namespace OrnekMakOCR;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== OrnekMak OCR Sipariş Formu İşleme Sistemi ===\n");

        // PDF dosya yolu - komut satırından alınabilir veya sabit bir yol
        string pdfPath;
        if (args.Length > 0)
        {
            pdfPath = args[0];
        }
        else
        {
            // Varsayılan olarak ana dizindeki PDF'i kullan
            pdfPath = Path.Combine("..", "..", "..", "..", "PO MS2563 Coupling shaft list.PDF");
            if (!File.Exists(pdfPath))
            {
                Console.WriteLine("Lütfen PDF dosya yolunu girin:");
                pdfPath = Console.ReadLine() ?? string.Empty;
            }
        }

        if (!File.Exists(pdfPath))
        {
            Console.WriteLine($"Hata: PDF dosyası bulunamadı: {pdfPath}");
            return;
        }

        Console.WriteLine($"PDF dosyası işleniyor: {pdfPath}\n");

        try
        {
            // Tessdata yolunu bul
            var tessdataPath = FindTessdataPath();
            if (string.IsNullOrEmpty(tessdataPath))
            {
                Console.WriteLine("Uyarı: tessdata klasörü bulunamadı!");
                Console.WriteLine("Lütfen TESSERACT_KURULUM.md dosyasındaki talimatları takip edin.");
                Console.WriteLine("Devam etmek için Enter'a basın (OCR çalışmayabilir)...");
                Console.ReadLine();
            }
            else
            {
                Console.WriteLine($"Tessdata klasörü bulundu: {tessdataPath}");
            }

            // Servisleri oluştur
            var pdfService = new PdfService();
            var ocrService = new OcrService(tessdataPath ?? @"./tessdata");
            var parserService = new ParserService();
            var jsonService = new JsonService();
            
            // Manage API servisi - base URL environment variable'dan veya varsayılan değer
            var apiBaseUrl = Environment.GetEnvironmentVariable("MANAGE_API_URL") ?? "http://localhost:8888";
            var manageApiService = new ManageApiService(apiBaseUrl);

            string? extractedText = null;

            // PDF'in metin tabanlı mı görüntü tabanlı mı olduğunu kontrol et
            if (pdfService.IsTextBasedPdf(pdfPath))
            {
                Console.WriteLine("Metin tabanlı PDF tespit edildi. Metin çıkarılıyor...");
                extractedText = pdfService.ExtractTextFromPdf(pdfPath);
                
                if (string.IsNullOrWhiteSpace(extractedText))
                {
                    Console.WriteLine("Uyarı: PDF'ten metin çıkarılamadı. OCR ile deneniyor...");
                    extractedText = await ExtractTextWithOcr(pdfService, ocrService, pdfPath);
                }
            }
            else
            {
                Console.WriteLine("Görüntü tabanlı PDF tespit edildi. OCR ile işleniyor...");
                extractedText = await ExtractTextWithOcr(pdfService, ocrService, pdfPath);
            }

            if (string.IsNullOrWhiteSpace(extractedText))
            {
                Console.WriteLine("Hata: PDF'ten metin çıkarılamadı!");
                return;
            }

            Console.WriteLine("\nÇıkarılan metin:");
            Console.WriteLine("---");
            Console.WriteLine(extractedText);
            Console.WriteLine("---\n");

            // Metni parse et
            Console.WriteLine("Metin analiz ediliyor ve sipariş bilgileri çıkarılıyor...");
            var order = parserService.ParseOrderFromText(extractedText);

            // JSON'a dönüştür
            var jsonOutput = jsonService.ConvertToJson(order);
            
            // JSON'u dosyaya kaydet
            var outputPath = Path.ChangeExtension(pdfPath, ".json");
            jsonService.SaveToFile(order, outputPath);

            Console.WriteLine("\n=== İşlem Tamamlandı ===");
            Console.WriteLine($"JSON çıktısı: {outputPath}\n");
            Console.WriteLine("Çıkarılan Bilgiler:");
            Console.WriteLine($"  Sipariş No: {order.OrderNumber ?? "Bulunamadı"}");
            Console.WriteLine($"  Tarih: {order.OrderDate ?? "Bulunamadı"}");
            Console.WriteLine($"  Tedarikçi: {order.Supplier ?? "Bulunamadı"}");
            Console.WriteLine($"  Müşteri: {order.Customer ?? "Bulunamadı"}");
            Console.WriteLine($"  Teslim Tarihi: {order.DeliveryDate ?? "Bulunamadı"}");
            Console.WriteLine($"  Transfer Yöntemi: {order.ShipVia ?? "Bulunamadı"}");
            Console.WriteLine($"  Toplam Tutar: {order.TotalAmount ?? "Bulunamadı"}");
            Console.WriteLine($"  Ürün Sayısı: {order.Products.Count}");
            Console.WriteLine("\nJSON İçeriği:");
            Console.WriteLine(jsonOutput);
            
            // Manage API'ye kayıt oluştur
            Console.WriteLine("\n=== Manage API'ye Kayıt Oluşturuluyor ===");
            
            // Authentication bilgilerini al
            var username = Environment.GetEnvironmentVariable("MANAGE_USERNAME") ?? "admin";
            var password = Environment.GetEnvironmentVariable("MANAGE_PASSWORD") ?? "arm";
            var licenseId = Environment.GetEnvironmentVariable("MANAGE_LICENSE_ID") ?? "190";
            
            // Eğer environment variable yoksa kullanıcıdan al
            if (Environment.GetEnvironmentVariable("MANAGE_USERNAME") == null)
            {
                Console.WriteLine("Manage API kimlik bilgileri (Enter'a basarak varsayılanları kullanabilirsiniz):");
                Console.Write($"Kullanıcı adı [{username}]: ");
                var input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input)) username = input;
                
                Console.Write($"Şifre [{password}]: ");
                input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input)) password = input;
                
                Console.Write($"License ID [{licenseId}]: ");
                input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input)) licenseId = input;
            }
            
            // Authentication yap
            Console.WriteLine("Authentication yapılıyor...");
            var authToken = await manageApiService.AuthenticateAsync(username, password, licenseId);
            
            if (!string.IsNullOrWhiteSpace(authToken))
            {
                var success = await manageApiService.CreateRecordAsync(order, authToken);
                if (success)
                {
                    Console.WriteLine("✓ Kayıt başarıyla Manage API'ye gönderildi.");
                }
                else
                {
                    Console.WriteLine("✗ Kayıt Manage API'ye gönderilemedi.");
                }
            }
            else
            {
                Console.WriteLine("⚠ Authentication başarısız olduğu için API çağrısı atlandı.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Hata oluştu: {ex.Message}");
            Console.WriteLine($"Detay: {ex.StackTrace}");
        }
    }

    static async Task<string> ExtractTextWithOcr(IPdfService pdfService, IOcrService ocrService, string pdfPath)
    {
        var textBuilder = new System.Text.StringBuilder();
        
        Console.WriteLine("PDF sayfaları görüntüye dönüştürülüyor...");
        var images = pdfService.ExtractAllPagesAsImages(pdfPath);
        
        if (images.Count == 0)
        {
            Console.WriteLine("Uyarı: PDF'ten görüntü çıkarılamadı!");
            return string.Empty;
        }

        Console.WriteLine($"{images.Count} sayfa bulundu. OCR işlemi başlatılıyor...");
        
        for (int i = 0; i < images.Count; i++)
        {
            Console.WriteLine($"Sayfa {i + 1}/{images.Count} işleniyor...");
            var pageText = await ocrService.ExtractTextFromImageAsync(images[i]);
            textBuilder.AppendLine($"--- Sayfa {i + 1} ---");
            textBuilder.AppendLine(pageText);
            textBuilder.AppendLine();
            
            // Bellek yönetimi
            images[i].Dispose();
        }

        return textBuilder.ToString();
    }

    static string? FindTessdataPath()
    {
        // Önce proje klasöründe tessdata klasörünü ara
        var currentDir = Directory.GetCurrentDirectory();
        var localTessdata = Path.Combine(currentDir, "tessdata");
        if (Directory.Exists(localTessdata) && File.Exists(Path.Combine(localTessdata, "eng.traineddata")))
        {
            return localTessdata;
        }

        // Tesseract'ın varsayılan kurulum yolunu kontrol et
        var defaultPath = @"C:\Program Files\Tesseract-OCR\tessdata";
        if (Directory.Exists(defaultPath) && File.Exists(Path.Combine(defaultPath, "eng.traineddata")))
        {
            return defaultPath;
        }

        // Alternatif kurulum yolu
        var altPath = @"C:\Program Files (x86)\Tesseract-OCR\tessdata";
        if (Directory.Exists(altPath) && File.Exists(Path.Combine(altPath, "eng.traineddata")))
        {
            return altPath;
        }

        return null;
    }
}
