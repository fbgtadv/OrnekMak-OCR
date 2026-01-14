using System.Text.Json.Serialization;

namespace OrnekMakOCR.Models;

public class AddBomItemRequest
{
    [JsonPropertyName("parent_object_id")]
    public long ParentObjectId { get; set; }

    [JsonPropertyName("parent_record_id")]
    public long ParentRecordId { get; set; }

    [JsonPropertyName("child_object_id")]
    public long ChildObjectId { get; set; }

    [JsonPropertyName("child_record_id")]
    public long ChildRecordId { get; set; }

    [JsonPropertyName("config_id")]
    public long ConfigId { get; set; } = 3;

    [JsonPropertyName("view_name")]
    public string ViewName { get; set; } = "Basic";

    [JsonPropertyName("quantity")]
    public double Quantity { get; set; }
}

