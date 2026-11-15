using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("reportes.ver")]
public class ReportesController : ControladorBase
{
    private readonly RpeContext _db;

    public ReportesController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["FilaMaxima"] = (await _db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == "reportes.fila_maxima"))?.Valor ?? "5000";
        return View();
    }

    // ---------- Reporte de ventas ----------
    public async Task<IActionResult> Ventas(DateTime? desde, DateTime? hasta)
    {
        var hoy = DateTime.Today;
        var d = desde ?? hoy.AddMonths(-1);
        var h = (hasta ?? hoy).Date.AddDays(1).AddSeconds(-1);

        var consulta = _db.Ventas.Include(v => v.Usuario).Include(v => v.Cliente)
            .Where(v => v.Fecha >= d && v.Fecha <= h && v.Estado != EstadoDocumento.Anulada);

        var totales = await consulta
            .GroupBy(v => 1)
            .Select(g => new { Total = g.Sum(x => x.Total), Ventas = g.Count(), Efectivo = g.Count(x => x.MetodoPago == MetodoPago.Efectivo) })
            .FirstOrDefaultAsync();

        ViewBag.Desde = d;
        ViewBag.Hasta = (hasta ?? hoy);
        ViewBag.TotalVentas = totales?.Total ?? 0;
        ViewBag.CantidadVentas = totales?.Ventas ?? 0;
        ViewBag.TotalEfectivo = totales?.Efectivo ?? 0;

        var resumen = await consulta.GroupBy(v => v.MetodoPago)
            .Select(g => new ResumenMetodoPagoVista { MetodoPago = g.Key, Cantidad = g.Count(), Monto = g.Sum(x => x.Total) })
            .OrderBy(r => r.MetodoPago).ToListAsync();

        return View(resumen);
    }

    public async Task<IActionResult> VentasExcel(DateTime? desde, DateTime? hasta)
    {
        var d = desde ?? DateTime.Today.AddMonths(-1);
        var h = (hasta ?? DateTime.Today).Date.AddDays(1).AddSeconds(-1);
        var ventas = await _db.Ventas.Include(v => v.Usuario).Include(v => v.Cliente)
            .Where(v => v.Fecha >= d && v.Fecha <= h && v.Estado != EstadoDocumento.Anulada)
            .OrderBy(v => v.Fecha).ToListAsync();
        var nombre = $"Reporte_Ventas_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
        return File(GenerarExcelVentas(ventas), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
    }

    public async Task<IActionResult> VentasPdf(DateTime? desde, DateTime? hasta)
    {
        var d = desde ?? DateTime.Today.AddMonths(-1);
        var h = (hasta ?? DateTime.Today).Date.AddDays(1).AddSeconds(-1);
        var ventas = await _db.Ventas.Include(v => v.Usuario).Include(v => v.Cliente)
            .Where(v => v.Fecha >= d && v.Fecha <= h && v.Estado != EstadoDocumento.Anulada)
            .OrderBy(v => v.Fecha).ToListAsync();
        return File(await GenerarPdfVentasAsync(ventas, d, h), "application/pdf", $"Reporte_Ventas_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
    }

    // ---------- Reporte de inventario ----------
    public async Task<IActionResult> Inventario()
    {
        var productos = await _db.Productos.Include(p => p.Categoria).Include(p => p.UnidadMedida)
            .Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        return View(productos);
    }

    public async Task<IActionResult> InventarioExcel()
    {
        var productos = await _db.Productos.Include(p => p.Categoria).Include(p => p.UnidadMedida)
            .Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        var nombre = $"Inventario_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
        return File(GenerarExcelInventario(productos), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
    }

    // ---------- Reporte de RRHH ----------
    public async Task<IActionResult> Rrhh()
    {
        var empleados = await _db.Empleados.Include(e => e.Departamento).Include(e => e.Puesto)
            .Where(e => e.EstadoRegistro == EstadoRegistro.Activo).OrderBy(e => e.Apellidos).ToListAsync();
        ViewBag.TotalSalarios = empleados.Sum(e => e.SalarioBase);
        return View(empleados);
    }

    // ---------- Exportaciones Excel ----------
    [NonAction]
    private byte[] GenerarExcelVentas(List<Venta> ventas)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Ventas");
        ws.Cell(1, 1).Value = "Reporte de ventas";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        var cab = new[] { "Código", "Fecha", "Cliente", "Método", "Usuario", "Subtotal", "Impuesto", "Descuento", "Total" };
        for (int i = 0; i < cab.Length; i++) ws.Cell(2, i + 1).Value = cab[i];
        ws.Range(2, 1, 2, cab.Length).Style.Font.Bold = true;
        int r = 3;
        foreach (var v in ventas)
        {
            ws.Cell(r, 1).Value = v.Codigo;
            ws.Cell(r, 2).Value = v.Fecha.ToString("dd/MM/yyyy HH:mm");
            ws.Cell(r, 3).Value = v.Cliente?.Nombre ?? "Consumidor Final";
            ws.Cell(r, 4).Value = v.MetodoPago.ToString();
            ws.Cell(r, 5).Value = v.Usuario?.NombreUsuario ?? "";
            ws.Cell(r, 6).Value = (double)v.Subtotal;
            ws.Cell(r, 7).Value = (double)v.Impuesto;
            ws.Cell(r, 8).Value = (double)v.Descuento;
            ws.Cell(r, 9).Value = (double)v.Total;
            r++;
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    [NonAction]
    private byte[] GenerarExcelInventario(List<Producto> productos)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Inventario");
        ws.Cell(1, 1).Value = "Inventario de existencias";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        var cab = new[] { "Código", "Producto", "Categoría", "Unidad", "Existencia", "Stock mínimo", "Costo unit.", "Valor" };
        for (int i = 0; i < cab.Length; i++) ws.Cell(2, i + 1).Value = cab[i];
        ws.Range(2, 1, 2, cab.Length).Style.Font.Bold = true;
        int r = 3;
        foreach (var p in productos)
        {
            ws.Cell(r, 1).Value = p.Codigo;
            ws.Cell(r, 2).Value = p.Nombre;
            ws.Cell(r, 3).Value = p.Categoria?.Nombre ?? "";
            ws.Cell(r, 4).Value = p.UnidadMedida?.Simbolo ?? "";
            ws.Cell(r, 5).Value = (double)p.Existencia;
            ws.Cell(r, 6).Value = (double)p.StockMinimo;
            ws.Cell(r, 7).Value = (double)p.PrecioCompra;
            ws.Cell(r, 8).Value = (double)(p.Existencia * p.PrecioCompra);
            r++;
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // ---------- PDF ----------
    [NonAction]
    private async Task<byte[]> GenerarPdfVentasAsync(List<Venta> ventas, DateTime desde, DateTime hasta)
    {
        using var doc = new PdfDocument();
        var page = doc.AddPage();
        page.Size = PdfSharp.PageSize.A4;
        using var gfx = XGraphics.FromPdfPage(page);
        const double margin = 40;
        var width = page.Width.Point - margin * 2;
        double y = 40;
        var empresa = (await _db.Empresa.FirstOrDefaultAsync())?.Nombre ?? "RPE";

        gfx.DrawString(empresa ?? "RPE", new XFont("Arial", 16, XFontStyleEx.Bold), XBrushes.Black, margin, y);
        y += 18;
        gfx.DrawString("Reporte de ventas", new XFont("Arial", 12), XBrushes.DarkGray, margin, y);
        y += 14;
        gfx.DrawString($"Período: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy}", new XFont("Arial", 9), XBrushes.DarkGray, margin, y);
        y += 6;
        gfx.DrawLine(XPens.Gray, margin, y, margin + width, y);
        y += 8;

        var cols = new[] { 0.18, 0.2, 0.22, 0.1, 0.12, 0.18 };
        var cab = new[] { "Código", "Fecha", "Cliente", "Método", "Usuario", "Total" };
        double x = margin;
        for (int i = 0; i < cab.Length; i++)
        {
            gfx.DrawString(cab[i], new XFont("Arial", 9, XFontStyleEx.Bold), XBrushes.Black, x, y);
            x += cols[i] * width;
        }
        y += 14;
        foreach (var v in ventas)
        {
            gfx.DrawString(v.Codigo, new XFont("Arial", 8), XBrushes.Black, margin, y);
            gfx.DrawString(v.Fecha.ToString("dd/MM/yyyy"), new XFont("Arial", 8), XBrushes.Black, margin + cols[0] * width, y);
            gfx.DrawString(v.Cliente?.Nombre ?? "Consumidor Final", new XFont("Arial", 8), XBrushes.Black, margin + (cols[0] + cols[1]) * width, y);
            gfx.DrawString(v.MetodoPago.ToString(), new XFont("Arial", 8), XBrushes.Black, margin + (cols[0] + cols[1] + cols[2]) * width, y);
            gfx.DrawString(v.Usuario?.NombreUsuario ?? "", new XFont("Arial", 8), XBrushes.Black, margin + (cols[0] + cols[1] + cols[2] + cols[3]) * width, y);
            gfx.DrawString(v.Total.ToString("N2"), new XFont("Arial", 8, XFontStyleEx.Bold), XBrushes.Black, margin + (cols[0] + cols[1] + cols[2] + cols[3] + cols[4]) * width, y);
            y += 14;
            if (y > 780) { y = 40; }
        }
        using var ms = new MemoryStream();
        doc.Save(ms);
        return ms.ToArray();
    }
}