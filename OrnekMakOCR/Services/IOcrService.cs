namespace OrnekMakOCR.Services;

public interface IOcrService
{
    string ExtractTextFromImage(System.Drawing.Bitmap image);
    Task<string> ExtractTextFromImageAsync(System.Drawing.Bitmap image);
}

