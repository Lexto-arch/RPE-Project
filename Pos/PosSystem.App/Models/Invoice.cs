namespace PosSystem.App.Models;

public class Invoice
{
    public int Id { get; set; }
    public string Folio { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public decimal Discount { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Total { get; set; }
    public string? PaymentMethod { get; set; }

    public string Status { get; set; } = "Concluida"; // "Abierta" or "Concluida"
    public string? AccountName { get; set; } // Mesa / Nombre de la cuenta (e.g., "Mesa 1")

    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
}


