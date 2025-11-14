using OrnekMakOCR.Services;
using OrnekMakOCR.Models;
using System.IO;

namespace OrnekMakOCR;

class Program
{
    private static PdfService? _pdfService;
    private static OcrService? _ocrService;
    private static ParserService? _parserService;
    private static JsonService? _jsonService;
    private static ManageApiService? _manageApiService;
    private static string? _authToken;
    private static readonly HashSet<string> _processingFiles = new HashSet<string>();

    static async Task Main(string[] args)
    {
        Console.WriteLine("=== OrnekMak OCR Sipariş Formu İşleme Sistemi ===\n");

        // Watch mode kontrolü
        if (args.Length > 0 && (args[0] == "--watch" || args[0] == "-w"))
        {
            await RunWatchMode(args);
            return;
        }

        // Normal mode - tek dosya işleme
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

        await InitializeServices();
        await ProcessPdfFile(pdfPath);
    }

    static async Task RunWatchMode(string[] args)
    {
        // Watch klasörünü belirle
        string watchFolder;
        if (args.Length > 1)
        {
            watchFolder = args[1];
        }
        else
        {
            watchFolder = Environment.GetEnvironmentVariable("WATCH_FOLDER") ?? Path.Combine(Directory.GetCurrentDirectory(), "watch");
        }

        if (!Directory.Exists(watchFolder))
        {
            Directory.CreateDirectory(watchFolder);
            Console.WriteLine($"Klasör oluşturuldu: {watchFolder}");
        }

        Console.WriteLine($"📁 Klasör izleniyor: {watchFolder}");
        Console.WriteLine("Yeni PDF dosyaları otomatik olarak işlenecek...");
        Console.WriteLine("Çıkmak için Ctrl+C'ye basın.\n");

        await InitializeServices();

        // Mevcut PDF dosyalarını işle
        var existingPdfs = Directory.GetFiles(watchFolder, "*.pdf", SearchOption.TopDirectoryOnly)
            .Concat(Directory.GetFiles(watchFolder, "*.PDF", SearchOption.TopDirectoryOnly));
        
        foreach (var pdf in existingPdfs)
        {
            await ProcessPdfFile(pdf);
        }

        // FileSystemWatcher oluştur
        using var watcher = new FileSystemWatcher(watchFolder);
        watcher.Filter = "*.pdf";
        watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite;
        watcher.Created += async (sender, e) => await OnFileCreated(e);
        watcher.EnableRaisingEvents = true;

        // Sonsuz döngü - Ctrl+C ile çıkılabilir
        await Task.Delay(Timeout.Infinite);
    }

    static async Task OnFileCreated(FileSystemEventArgs e)
    {
        // Dosya kopyalanırken oluşabilecek çakışmaları önlemek için kısa bir bekleme
        await Task.Delay(1000);

        if (_processingFiles.Contains(e.FullPath))
        {
            return; // Zaten işleniyor
        }

        _processingFiles.Add(e.FullPath);
        try
        {
            await ProcessPdfFile(e.FullPath);
        }
        finally
        {
            _processingFiles.Remove(e.FullPath);
        }
    }

    static async Task InitializeServices()
    {
        // Tessdata yolunu bul
        var tessdataPath = FindTessdataPath();
        if (string.IsNullOrEmpty(tessdataPath))
        {
            Console.WriteLine("Uyarı: tessdata klasörü bulunamadı!");
        }
        else
        {
            Console.WriteLine($"Tessdata klasörü bulundu: {tessdataPath}");
        }

        // Servisleri oluştur
        _pdfService = new PdfService();
        _ocrService = new OcrService(tessdataPath ?? @"./tessdata");
        _parserService = new ParserService();
        _jsonService = new JsonService();
        
        // Manage API servisi
        var apiBaseUrl = Environment.GetEnvironmentVariable("MANAGE_API_URL") ?? "http://localhost:8888";
        _manageApiService = new ManageApiService(apiBaseUrl);

        // Authentication yap (watch mode için)
        var username = Environment.GetEnvironmentVariable("MANAGE_USERNAME") ?? "admin";
        var password = Environment.GetEnvironmentVariable("MANAGE_PASSWORD") ?? "arm";
        var licenseId = Environment.GetEnvironmentVariable("MANAGE_LICENSE_ID") ?? "190";
        
        Console.WriteLine("Authentication yapılıyor...");
        _authToken = await _manageApiService.AuthenticateAsync(username, password, licenseId);
        
        if (string.IsNullOrWhiteSpace(_authToken))
        {
            Console.WriteLine("⚠ Authentication başarısız! API çağrıları yapılamayacak.");
        }
        else
        {
            Console.WriteLine("✓ Authentication başarılı\n");
        }
    }

    static async Task ProcessPdfFile(string pdfPath)
    {
        Console.WriteLine($"\n{new string('=', 60)}");
        Console.WriteLine($"📄 PDF işleniyor: {Path.GetFileName(pdfPath)}");
        Console.WriteLine($"{new string('=', 60)}\n");

        try
        {
            if (_pdfService == null || _ocrService == null || _parserService == null || _jsonService == null)
            {
                await InitializeServices();
            }

            string? extractedText = null;

            // PDF'in metin tabanlı mı görüntü tabanlı mı olduğunu kontrol et
            if (_pdfService!.IsTextBasedPdf(pdfPath))
            {
                Console.WriteLine("Metin tabanlı PDF tespit edildi. Metin çıkarılıyor...");
                extractedText = _pdfService.ExtractTextFromPdf(pdfPath);
                
                if (string.IsNullOrWhiteSpace(extractedText))
                {
                    Console.WriteLine("Uyarı: PDF'ten metin çıkarılamadı. OCR ile deneniyor...");
                    extractedText = await ExtractTextWithOcr(_pdfService, _ocrService!, pdfPath);
                }
            }
            else
            {
                Console.WriteLine("Görüntü tabanlı PDF tespit edildi. OCR ile işleniyor...");
                extractedText = await ExtractTextWithOcr(_pdfService, _ocrService!, pdfPath);
            }

            if (string.IsNullOrWhiteSpace(extractedText))
            {
                Console.WriteLine("✗ Hata: PDF'ten metin çıkarılamadı!");
                return;
            }

            // Metni parse et
            Console.WriteLine("Metin analiz ediliyor ve sipariş bilgileri çıkarılıyor...");
            var order = _parserService!.ParseOrderFromText(extractedText);

            // JSON'u dosyaya kaydet
            var outputPath = Path.ChangeExtension(pdfPath, ".json");
            _jsonService!.SaveToFile(order, outputPath);

            Console.WriteLine("\n✓ İşlem Tamamlandı");
            Console.WriteLine($"  Sipariş No: {order.OrderNumber ?? "Bulunamadı"}");
            Console.WriteLine($"  Müşteri: {order.Customer ?? "Bulunamadı"}");
            Console.WriteLine($"  Ürün Sayısı: {order.Products.Count}");
            Console.WriteLine($"  JSON çıktısı: {outputPath}");

            // Manage API'ye kayıt oluştur
            if (!string.IsNullOrWhiteSpace(_authToken) && _manageApiService != null)
            {
                Console.WriteLine("\nManage API'ye kayıt oluşturuluyor...");
                var success = await _manageApiService.CreateRecordAsync(order, _authToken);
                if (success)
                {
                    Console.WriteLine("✓ Kayıt başarıyla Manage API'ye gönderildi.");
                    
                    // İşlenen dosyayı processed klasörüne taşı
                    var processedFolder = Path.Combine(Path.GetDirectoryName(pdfPath) ?? ".", "processed");
                    if (!Directory.Exists(processedFolder))
                    {
                        Directory.CreateDirectory(processedFolder);
                    }
                    
                    var processedPath = Path.Combine(processedFolder, Path.GetFileName(pdfPath));
                    File.Move(pdfPath, processedPath, overwrite: true);
                    Console.WriteLine($"✓ Dosya taşındı: {processedPath}");
                }
                else
                {
                    Console.WriteLine("✗ Kayıt Manage API'ye gönderilemedi.");
                }
            }
            else
            {
                Console.WriteLine("⚠ Authentication token yok, API çağrısı atlandı.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Hata oluştu: {ex.Message}");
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
