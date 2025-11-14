namespace OrnekMakOCR.Models;

public class CreateRecordRequest
{
    public long ObjectId { get; set; }
    public long FieldGroupId { get; set; }
    public List<PropertyCardFieldsParameters> Fields { get; set; } = new List<PropertyCardFieldsParameters>();
}

