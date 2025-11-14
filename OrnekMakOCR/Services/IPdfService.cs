namespace OrnekMakOCR.Services;

public interface IPdfService
{
    string? ExtractTextFromPdf(string pdfPath);
    System.Drawing.Bitmap? ExtractImageFromPdf(string pdfPath, int pageNumber = 0);
    List<System.Drawing.Bitmap> ExtractAllPagesAsImages(string pdfPath);
    bool IsTextBasedPdf(string pdfPath);
}

