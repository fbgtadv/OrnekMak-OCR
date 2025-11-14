using OrnekMakOCR.Models;

namespace OrnekMakOCR.Services;

public interface IParserService
{
    Order ParseOrderFromText(string ocrText);
}

