using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using System.Drawing;
using System.Drawing.Imaging;

namespace OrnekMakOCR.Services;

public class PdfService : IPdfService
{
    public string? ExtractTextFromPdf(string pdfPath)
    {
        try
        {
            using var document = UglyToad.PdfPig.PdfDocument.Open(pdfPath);
            var textBuilder = new System.Text.StringBuilder();
            
            for (int i = 1; i <= document.NumberOfPages; i++)
            {
                var page = document.GetPage(i);
                textBuilder.AppendLine(page.Text);
            }
            
            var extractedText = textBuilder.ToString().Trim();
            return string.IsNullOrWhiteSpace(extractedText) ? null : extractedText;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"PDF metin çıkarma hatası: {ex.Message}");
            return null;
        }
    }

    public bool IsTextBasedPdf(string pdfPath)
    {
        var text = ExtractTextFromPdf(pdfPath);
        // Eğer çıkarılan metin yeterince uzunsa, metin tabanlı PDF'dir
        return !string.IsNullOrWhiteSpace(text) && text.Length > 50;
    }

    public Bitmap? ExtractImageFromPdf(string pdfPath, int pageNumber = 0)
    {
        // Not: PdfSharp PDF render için uygun değil
        // Görüntü tabanlı PDF'ler için alternatif bir çözüm gerekli
        // Şimdilik null döndürüyoruz - kullanıcıya uyarı verilecek
        Console.WriteLine("Uyarı: Görüntü tabanlı PDF'ler için PDF'i görüntüye dönüştürme özelliği henüz tam desteklenmiyor.");
        Console.WriteLine("Lütfen PDF'i manuel olarak görüntü formatına (PNG/JPG) dönüştürün veya alternatif bir araç kullanın.");
        return null;
    }

    public List<Bitmap> ExtractAllPagesAsImages(string pdfPath)
    {
        // Şimdilik boş liste döndürüyoruz
        // Görüntü tabanlı PDF'ler için kullanıcıya alternatif çözüm önerilecek
        return new List<Bitmap>();
    }
}

