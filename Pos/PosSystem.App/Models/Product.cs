namespace PosSystem.App.Models;

public class Product
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Category { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsInventoryItem { get; set; } = true;
    public int StockQuantity { get; set; }
    public int MinimumStock { get; set; } = 5;

    public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
}

