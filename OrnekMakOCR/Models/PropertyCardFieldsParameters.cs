using System.Text.Json.Serialization;

namespace OrnekMakOCR.Models;

public class PropertyCardFieldsParameters
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;
}

