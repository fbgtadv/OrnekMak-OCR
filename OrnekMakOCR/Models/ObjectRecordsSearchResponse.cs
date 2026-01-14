using System.Text.Json.Serialization;

namespace OrnekMakOCR.Models;

public class ObjectRecordsSearchResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("records")]
    public List<ObjectRecordDto> Records { get; set; } = new();
}

public class ObjectRecordDto
{
    [JsonPropertyName("object_id")]
    public long ObjectId { get; set; }

    [JsonPropertyName("record_id")]
    public long RecordId { get; set; }

    [JsonPropertyName("record_guid")]
    public string? RecordGuid { get; set; }

    [JsonPropertyName("record_name")]
    public string? RecordName { get; set; }

    [JsonPropertyName("fields")]
    public Dictionary<string, string>? Fields { get; set; }
}

