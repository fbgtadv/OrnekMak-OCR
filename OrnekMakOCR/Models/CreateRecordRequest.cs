using System.Text.Json.Serialization;

namespace OrnekMakOCR.Models;

public class CreateRecordRequest
{
    [JsonPropertyName("object_id")]
    public long ObjectId { get; set; }

    [JsonPropertyName("field_group_id")]
    public long FieldGroupId { get; set; }

    [JsonPropertyName("fields")]
    public List<PropertyCardFieldsParameters> Fields { get; set; } = new List<PropertyCardFieldsParameters>();
}

