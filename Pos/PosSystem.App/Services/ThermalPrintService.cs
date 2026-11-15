using System.Drawing.Printing;
using System.Runtime.InteropServices;
using PosSystem.App.Models;

namespace PosSystem.App.Services;

public class ThermalPrintService
{
    private readonly string _printerName;

    public ThermalPrintService(string? printerName = null)
    {
        _printerName = printerName ?? GetDefaultPrinter();
    }

    public static string GetDefaultPrinter()
    {
        var printers = PrinterSettings.InstalledPrinters;
        return printers.Count > 0 ? printers[0] : "";
    }

    public void PrintTicket(Invoice invoice)
    {
        var doc = new PrintDocument();
        doc.PrinterSettings.PrinterName = _printerName;
        doc.PrintPage += (sender, e) => PrintTicketPage(sender, e, invoice);
        doc.Print();
    }

    private void PrintTicketPage(object? sender, PrintPageEventArgs e, Invoice invoice)
    {
        var g = e.Graphics;
        if (g == null) return;

        var font = new Font("Consolas", 9);
        var bold = new Font("Consolas", 9, FontStyle.Bold);
        var small = new Font("Consolas", 8);
        var brush = Brushes.Black;
        float y = 5;
        const float leftMargin = 5;
        const float lineHeight = 14;

        void PrintLine(string text, Font? f = null)
        {
            g.DrawString(text, f ?? font, brush, leftMargin, y);
            y += lineHeight;
        }

        // Header
        PrintLine("=================================", bold);
        PrintLine("       AMERICAN USA", bold);
        PrintLine(" Av. Castro Moran Local 10 B", small);
        PrintLine("=================================", bold);
        PrintLine($"Folio: {invoice.Folio}");
        PrintLine($"Fecha: {invoice.Date:dd/MM/yyyy HH:mm}");
        PrintLine($"Cliente: {invoice.Customer?.Name ?? "Sin cliente"}");
        if (!string.IsNullOrEmpty(invoice.PaymentMethod))
            PrintLine($"Pago: {invoice.PaymentMethod}");
        PrintLine("---------------------------------");

        // Items header
        PrintLine($"{"CANT",-5} {"PRENDA/PRODUCTO",-20} {"TOTAL",8}", bold);
        PrintLine("---------------------------------");

        // Items
        foreach (var item in invoice.Items)
        {
            var pName = item.Product?.Name ?? "Prenda";
            if (pName.Length > 20) pName = pName.Substring(0, 20);
            PrintLine($"{item.Quantity,-5} {pName,-20} ${item.Subtotal,6:F2}");
        }

        PrintLine("---------------------------------", bold);
        if (invoice.Discount > 0)
        {
            decimal pct = invoice.Subtotal > 0 ? Math.Round((invoice.Discount / invoice.Subtotal) * 100M, 1) : 0M;
            string pctLabel = pct > 0 ? $"DESCUENTO ({pct:G29}%):" : "DESCUENTO:";
            PrintLine($"{"SUBTOTAL:",-25} ${invoice.Subtotal,6:F2}");
            PrintLine($"{pctLabel,-25} -${invoice.Discount,6:F2}");
        }
        PrintLine($"{"TOTAL:",-25} ${invoice.Total,6:F2}", bold);
        PrintLine("=================================", bold);
        PrintLine(" Gracias por tu compra American USA");
        PrintLine("=================================", bold);
        PrintLine("");
        PrintLine("Ticket generado: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"), small);
    }
}

