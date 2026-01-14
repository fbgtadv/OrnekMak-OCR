using OrnekMakOCR.Services;
using OrnekMakOCR.Models;
using System.IO;
using System.Globalization;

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

        // Tek dosya işleme modu kontrolü
        if (args.Length > 0 && (args[0] == "--file" || args[0] == "-f"))
        {
            // Normal mode - tek dosya işleme
            string pdfPath;
            if (args.Length > 1)
            {
                pdfPath = args[1];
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
            return;
        }

        // Varsayılan: Watch mode - klasör izleme
        // Eğer args[0] varsa ve --file/-f değilse, watch klasörü yolu olarak kabul et
        string? watchFolderArg = null;
        if (args.Length > 0 && args[0] != "--file" && args[0] != "-f")
        {
            watchFolderArg = args[0];
        }
        await RunWatchMode(watchFolderArg);
    }

    static async Task RunWatchMode(string? watchFolderArg = null)
    {
        // Watch klasörünü belirle
        // Öncelik sırası: 1) Komut satırı parametresi, 2) Environment variable, 3) Varsayılan
        string watchFolder;
        if (!string.IsNullOrWhiteSpace(watchFolderArg))
        {
            watchFolder = watchFolderArg;
        }
        else
        {
            // Varsayılan watch klasörü - kalıcı ayar
            watchFolder = Environment.GetEnvironmentVariable("WATCH_FOLDER") ?? @"\\192.168.2.213\Users\Administrator\Desktop\OrderForms";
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
        // Varsayılan API URL - kalıcı ayar
        var apiBaseUrl = Environment.GetEnvironmentVariable("MANAGE_API_URL") ?? "http://192.168.2.213:8888";
        _manageApiService = new ManageApiService(apiBaseUrl);

        // Authentication yap (watch mode için)
        // Varsayılan kimlik bilgileri - kalıcı ayarlar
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
                var createResponse = await _manageApiService.CreateRecordAsync(order, _authToken);
                if (createResponse?.Success == true && createResponse.ObjectId.HasValue && createResponse.RecordId.HasValue)
                {
                    Console.WriteLine("✓ Kayıt başarıyla Manage API'ye gönderildi.");

                    if (order.Products.Count > 0)
                    {
                        await AddProductsToBomAsync(order, createResponse);
                    }
                    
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
                    if (createResponse != null)
                    {
                        Console.WriteLine($"API Mesajı: {createResponse.Message}");
                    }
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

    static async Task AddProductsToBomAsync(Order order, CreateRecordResponse parentRecord)
    {
        if (_manageApiService == null || string.IsNullOrWhiteSpace(_authToken))
        {
            return;
        }

        if (!parentRecord.ObjectId.HasValue || !parentRecord.RecordId.HasValue)
        {
            Console.WriteLine("⚠ Parent kayıt bilgileri eksik olduğu için BOM işlemi atlandı.");
            return;
        }

        Console.WriteLine("\nBOM işlemleri başlatılıyor...");

        foreach (var product in order.Products)
        {
            var description = product.Description?.Trim();
            Console.WriteLine($"\nÜrün BOM'a ekleniyor: {description ?? "(Açıklama yok)"}");

            var childRecord = await _manageApiService.FindChildRecordByDescriptionAsync(description ?? string.Empty, product.ItemNumber, _authToken!);
            if (childRecord == null)
            {
                Console.WriteLine("✗ Ürün kaydı bulunamadı, BOM ekleme atlandı.");
                continue;
            }

            if (!TryParseQuantity(product.Quantity, out var quantity))
            {
                Console.WriteLine($"✗ Ürün miktarı parse edilemedi: {product.Quantity}");
                continue;
            }

            var bomRequest = new AddBomItemRequest
            {
                ParentObjectId = parentRecord.ObjectId.Value,
                ParentRecordId = parentRecord.RecordId.Value,
                ChildObjectId = childRecord.ObjectId,
                ChildRecordId = childRecord.RecordId,
                ConfigId = 3,
                ViewName = "Basic",
                Quantity = quantity
            };

            var bomSuccess = await _manageApiService.AddItemToBomAsync(bomRequest, _authToken!);
            if (!bomSuccess)
            {
                Console.WriteLine("✗ BOM ekleme başarısız.");
            }
        }
    }

    static bool TryParseQuantity(string? quantityText, out double quantity)
    {
        quantity = 0;
        if (string.IsNullOrWhiteSpace(quantityText))
        {
            return false;
        }

        var cleaned = quantityText.Replace(",", "").Trim();
        return double.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out quantity);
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
