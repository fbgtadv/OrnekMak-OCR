using Tesseract;
using System.Drawing;
using System.Drawing.Imaging;

namespace OrnekMakOCR.Services;

public class OcrService : IOcrService
{
    private readonly string _tesseractDataPath;
    
    public OcrService(string tesseractDataPath = @"./tessdata")
    {
        _tesseractDataPath = tesseractDataPath;
    }

    public string ExtractTextFromImage(Bitmap image)
    {
        try
        {
            using var engine = new TesseractEngine(_tesseractDataPath, "eng+tur", EngineMode.Default);
            
            // Bitmap'i byte array'e dönüştür
            byte[] imageBytes;
            using (var ms = new MemoryStream())
            {
                image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                imageBytes = ms.ToArray();
            }
            
            // Byte array'den Pix oluştur
            using var pix = Pix.LoadFromMemory(imageBytes);
            using var page = engine.Process(pix);
            return page.GetText();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"OCR hatası: {ex.Message}");
            Console.WriteLine($"Detay: {ex.StackTrace}");
            return string.Empty;
        }
    }

    public async Task<string> ExtractTextFromImageAsync(Bitmap image)
    {
        return await Task.Run(() => ExtractTextFromImage(image));
    }
}

