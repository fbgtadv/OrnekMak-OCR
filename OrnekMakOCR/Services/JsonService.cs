using Newtonsoft.Json;
using OrnekMakOCR.Models;

namespace OrnekMakOCR.Services;

public class JsonService
{
    public string ConvertToJson(Order order)
    {
        var settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore
        };
        
        return JsonConvert.SerializeObject(order, settings);
    }

    public void SaveToFile(Order order, string outputPath)
    {
        var json = ConvertToJson(order);
        File.WriteAllText(outputPath, json);
    }
}

