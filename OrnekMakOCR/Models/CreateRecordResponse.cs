using System.Text.Json.Serialization;

namespace OrnekMakOCR.Models;

public class CreateRecordResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("data")]
    public long? Data { get; set; }

    [JsonPropertyName("customAttributes")]
    public CreateRecordCustomAttributes? CustomAttributes { get; set; }

    [JsonIgnore]
    public WorkingObjectContextResource? WorkingObjectContext => CustomAttributes?.WorkingObjectContextResource;

    [JsonIgnore]
    public long? ObjectId => WorkingObjectContext?.ObjectId;

    [JsonIgnore]
    public long? RecordId => WorkingObjectContext?.RecordId;

    [JsonIgnore]
    public string? RecordGuid => WorkingObjectContext?.RecordGuid;
}

public class CreateRecordCustomAttributes
{
    [JsonPropertyName("WorkingObjectContextResource")]
    public WorkingObjectContextResource? WorkingObjectContextResource { get; set; }
}

public class WorkingObjectContextResource
{
    [JsonPropertyName("ObjectId")]
    public long? ObjectId { get; set; }

    [JsonPropertyName("RecordId")]
    public long? RecordId { get; set; }

    [JsonPropertyName("RecordGuid")]
    public string? RecordGuid { get; set; }

    [JsonPropertyName("ObjectGuid")]
    public string? ObjectGuid { get; set; }

    [JsonPropertyName("StageId")]
    public long? StageId { get; set; }
}

