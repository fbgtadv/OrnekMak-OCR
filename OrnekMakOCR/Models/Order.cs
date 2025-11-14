namespace OrnekMakOCR.Models;

public class Order
{
    public string? OrderNumber { get; set; }
    public string? OrderDate { get; set; }
    public string? Supplier { get; set; }
    public string? Customer { get; set; }
    public string? DeliveryDate { get; set; }
    public string? TotalAmount { get; set; }
    public string? ShipVia { get; set; }
    public List<Product> Products { get; set; } = new List<Product>();
}

