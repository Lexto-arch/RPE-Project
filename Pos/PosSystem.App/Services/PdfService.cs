using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PosSystem.App.Models;

namespace PosSystem.App.Services;

public class PdfService
{
    public PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateInvoicePdf(Invoice invoice)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(50);
                page.DefaultTextStyle(style => style.FontSize(12));

                page.Header().Element(c => ComposeHeader(c, invoice));
                page.Content().Element(c => ComposeContent(c, invoice));
                page.Footer().Element(c => ComposeFooter(c));
            });
        });

        return document.GeneratePdf();
    }

    private void ComposeHeader(IContainer container, Invoice invoice)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("AMERICAN USA").Bold().FontSize(18);
                    col.Item().Text($"Folio: {invoice.Folio}");
                    col.Item().Text($"Fecha: {invoice.Date:dd/MM/yyyy HH:mm}");
                });

                row.ConstantItem(150).Column(col =>
                {
                    col.Item().Text("CLIENTE").Bold();
                    col.Item().Text(invoice.Customer?.Name ?? "Sin cliente");
                    if (!string.IsNullOrEmpty(invoice.Customer?.Phone))
                        col.Item().Text($"Tel: {invoice.Customer.Phone}");
                });
            });

            column.Item().PaddingVertical(5).LineHorizontal(1);
        });
    }

    private void ComposeContent(IContainer container, Invoice invoice)
    {
        container.Column(column =>
        {
            // Table header
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                table.Header(header =>
                {
                    header.Cell().Background(Colors.Grey.Lighten3).Text("#").Bold();
                    header.Cell().Background(Colors.Grey.Lighten3).Text("Producto").Bold();
                    header.Cell().Background(Colors.Grey.Lighten3).AlignRight().Text("Cantidad").Bold();
                    header.Cell().Background(Colors.Grey.Lighten3).AlignRight().Text("Precio").Bold();
                    header.Cell().Background(Colors.Grey.Lighten3).AlignRight().Text("Subtotal").Bold();
                });

                for (int i = 0; i < invoice.Items.Count; i++)
                {
                    var item = invoice.Items.ElementAt(i);
                    var bgColor = i % 2 == 0 ? Colors.White : Colors.Grey.Lighten5;

                    table.Cell().Background(bgColor).Text((i + 1).ToString());
                    table.Cell().Background(bgColor).Text(item.Product?.Name ?? "Producto no disponible");
                    table.Cell().Background(bgColor).AlignRight().Text(item.Quantity.ToString());
                    table.Cell().Background(bgColor).AlignRight().Text($"${item.UnitPrice:F2}");
                    table.Cell().Background(bgColor).AlignRight().Text($"${item.Subtotal:F2}");
                }
            });

            column.Item().PaddingVertical(10);

            // Totals
            column.Item().AlignRight().Column(col =>
            {
                col.Item().PaddingVertical(3).LineHorizontal(1);
                if (invoice.Discount > 0)
                {
                    decimal pct = invoice.Subtotal > 0 ? Math.Round((invoice.Discount / invoice.Subtotal) * 100M, 1) : 0M;
                    string pctLabel = pct > 0 ? $"Descuento ({pct:G29}%):" : "Descuento:";
                    col.Item().Text($"Subtotal: ${invoice.Subtotal:F2}").FontSize(12);
                    col.Item().Text($"{pctLabel} -${invoice.Discount:F2}").FontSize(12).FontColor(Colors.Red.Medium);
                }
                col.Item().Text($"TOTAL: ${invoice.Total:F2}").Bold().FontSize(16);
            });

            if (!string.IsNullOrEmpty(invoice.PaymentMethod))
            {
                column.Item().PaddingTop(10).Text($"Forma de pago: {invoice.PaymentMethod}");
            }
        });
    }

    private void ComposeFooter(IContainer container)
    {
        container.AlignCenter().Text(text =>
        {
            text.Span("¡Gracias por su compra!").FontSize(10).FontColor(Colors.Grey.Darken2);
            text.EmptyLine();
            text.Span($"Documento generado el {DateTime.Now:dd/MM/yyyy HH:mm:ss}").FontSize(8).FontColor(Colors.Grey.Medium);
        });
    }

    public byte[] GenerateWeeklyReport(List<Invoice> invoices, DateTime weekStart, DateTime weekEnd)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(50);
                page.DefaultTextStyle(style => style.FontSize(11));

                page.Header().Element(c => ComposeReportHeader(c, weekStart, weekEnd));
                page.Content().Element(c => ComposeReportContent(c, invoices));
                page.Footer().Element(c => ComposeFooter(c));
            });
        });

        return document.GeneratePdf();
    }

    private void ComposeReportHeader(IContainer container, DateTime weekStart, DateTime weekEnd)
    {
        container.Column(column =>
        {
            column.Item().Text("AMERICAN USA").Bold().FontSize(18);
            column.Item().Text("REPORTE SEMANAL DE VENTAS").FontSize(15).FontColor(Colors.Blue.Medium);
            column.Item().Text($"Del {weekStart:dd/MM/yyyy} al {weekEnd:dd/MM/yyyy}").FontSize(12);
            column.Item().PaddingVertical(5).LineHorizontal(1);
        });
    }

    private void ComposeReportContent(IContainer container, List<Invoice> invoices)
    {
        container.Column(column =>
        {
            if (invoices.Count == 0)
            {
                column.Item().Text("No hay ventas registradas en este período.");
                return;
            }

            // Group by day
            var dailyGroups = invoices
                .GroupBy(i => i.Date.Date)
                .OrderBy(g => g.Key);

            decimal totalGeneral = 0;

            foreach (var dayGroup in dailyGroups)
            {
                column.Item().PaddingVertical(5).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(2); // Folio
                        cols.RelativeColumn(3); // Cliente
                        cols.RelativeColumn(2); // Hora
                        cols.RelativeColumn(2); // Total
                    });

                    table.Header(header =>
                    {
                        header.Cell().ColumnSpan(4).Background(Colors.Grey.Lighten2)
                            .Text($"DÍA: {dayGroup.Key:dddd dd/MM/yyyy}").Bold().FontSize(12);
                        header.Cell().Background(Colors.Grey.Lighten3).Text("Folio").Bold();
                        header.Cell().Background(Colors.Grey.Lighten3).Text("Cliente").Bold();
                        header.Cell().Background(Colors.Grey.Lighten3).Text("Hora").Bold();
                        header.Cell().Background(Colors.Grey.Lighten3).AlignRight().Text("Total").Bold();
                    });

                    decimal dayTotal = 0;

                    foreach (var inv in dayGroup)
                    {
                        table.Cell().Text(inv.Folio);
                        table.Cell().Text(inv.Customer?.Name ?? "Sin cliente");
                        table.Cell().Text(inv.Date.ToString("HH:mm"));
                        table.Cell().AlignRight().Text($"${inv.Total:F2}");

                        dayTotal += inv.Total;
                    }

                    // Day total row
                    table.Cell().ColumnSpan(3).Background(Colors.Grey.Lighten4).Text("").Bold();
                    table.Cell().Background(Colors.Grey.Lighten4).AlignRight().Text($"${dayTotal:F2}").Bold();

                    totalGeneral += dayTotal;
                });

                column.Item().PaddingBottom(5);
            }

            // Grand total
            column.Item().PaddingTop(10).LineHorizontal(2);
            column.Item().PaddingTop(5).AlignRight().Column(col =>
            {
                col.Item().Text($"TOTAL GENERAL: ${totalGeneral:F2}").Bold().FontSize(16);
            });
        });
    }

    public void SavePdf(byte[] pdfBytes, string filePath)
    {
        File.WriteAllBytes(filePath, pdfBytes);
    }
}

