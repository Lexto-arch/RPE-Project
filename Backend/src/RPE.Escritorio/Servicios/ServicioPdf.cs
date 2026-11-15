using PdfSharp.Drawing;
using PdfSharp.Pdf;
using RPE.Web.Modelos.Entidades;

namespace RPE.Escritorio.Servicios;

public static class ServicioPdf
{
    private static readonly XColor ColorPrimario  = XColor.FromArgb(30,  41,  59);
    private static readonly XColor ColorAcento    = XColor.FromArgb(21,  101, 192);
    private static readonly XColor ColorFilaAlter = XColor.FromArgb(241, 245, 249);
    private static readonly XColor ColorBorde     = XColor.FromArgb(203, 213, 225);

    private static readonly XFont FuenteTitulo    = new("Segoe UI", 18, XFontStyleEx.Bold);
    private static readonly XFont FuenteSubtitulo = new("Segoe UI", 11, XFontStyleEx.Bold);
    private static readonly XFont FuenteNormal    = new("Segoe UI", 9,  XFontStyleEx.Regular);
    private static readonly XFont FuenteBold      = new("Segoe UI", 9,  XFontStyleEx.Bold);
    private static readonly XFont FuentePequena   = new("Segoe UI", 7.5, XFontStyleEx.Regular);

    // --- FACTURA INDIVIDUAL ---
    public static void GenerarYAbrirFactura(Venta venta, IWin32Window? owner = null)
    {
        try
        {
            var doc  = new PdfDocument();
            doc.Info.Title  = "Factura " + venta.Codigo;
            doc.Info.Author = "RPE Sistema";
            var page = doc.AddPage();
            page.Width  = XUnit.FromMillimeter(148);
            page.Height = XUnit.FromMillimeter(210);
            using var gfx = XGraphics.FromPdfPage(page);
            double y = 20, margen = 15, ancho = page.Width.Point - margen * 2;

            gfx.DrawRectangle(new XSolidBrush(ColorPrimario), margen, y, ancho, 40);
            gfx.DrawString("FACTURA / COMPROBANTE DE VENTA", FuenteSubtitulo, XBrushes.White,
                new XRect(margen, y, ancho, 40), XStringFormats.Center);
            y += 45;

            var campos = new (string L, string V)[]
            {
                ("No. Documento:", venta.Codigo),
                ("Fecha:",         venta.Fecha.ToString("dd/MM/yyyy HH:mm")),
                ("Estado:",        venta.Estado.ToString()),
                ("Metodo pago:",   venta.MetodoPago.ToString()),
                ("Cliente:",       venta.Cliente?.Nombre ?? "Consumidor Final"),
                ("Atendido por:",  venta.Usuario?.NombreUsuario ?? ""),
            };
            foreach (var (l, v) in campos)
            {
                gfx.DrawString(l, FuenteBold, new XSolidBrush(ColorPrimario),
                    new XRect(margen, y, 90, 14), XStringFormats.CenterLeft);
                gfx.DrawString(v, FuenteNormal, XBrushes.Black,
                    new XRect(margen + 92, y, ancho - 92, 14), XStringFormats.CenterLeft);
                y += 14;
            }
            y += 6;

            double[] cols = { margen, margen+ancho*0.45, margen+ancho*0.62, margen+ancho*0.78, margen+ancho };
            string[] hdr  = { "Producto", "Cant.", "Precio", "Total" };
            gfx.DrawRectangle(new XSolidBrush(ColorAcento), cols[0], y, ancho, 16);
            for (int i = 0; i < hdr.Length; i++)
                gfx.DrawString(hdr[i], FuenteBold, XBrushes.White,
                    new XRect(cols[i]+2, y, cols[i+1]-cols[i]-4, 16),
                    i==0?XStringFormats.CenterLeft:XStringFormats.CenterRight);
            y += 16;

            bool altF = false;
            foreach (var d in venta.Detalles)
            {
                var bgF = altF ? new XSolidBrush(ColorFilaAlter) : XBrushes.White;
                gfx.DrawRectangle(bgF, cols[0], y, ancho, 14);
                gfx.DrawLine(new XPen(ColorBorde, 0.3), cols[0], y+14, cols[0]+ancho, y+14);
                gfx.DrawString(d.Producto?.Nombre??"",          FuenteNormal, XBrushes.Black, new XRect(cols[0]+2,y,cols[1]-cols[0]-4,14), XStringFormats.CenterLeft);
                gfx.DrawString(d.Cantidad.ToString("N2"),       FuenteNormal, XBrushes.Black, new XRect(cols[1]+2,y,cols[2]-cols[1]-4,14), XStringFormats.CenterRight);
                gfx.DrawString("$"+d.PrecioUnitario.ToString("N2"), FuenteNormal, XBrushes.Black, new XRect(cols[2]+2,y,cols[3]-cols[2]-4,14), XStringFormats.CenterRight);
                gfx.DrawString("$"+d.TotalLinea.ToString("N2"),     FuenteNormal, XBrushes.Black, new XRect(cols[3]+2,y,cols[4]-cols[3]-4,14), XStringFormats.CenterRight);
                y += 14; altF = !altF;
            }
            y += 8;

            var tots = new (string L, string V)[]
            {
                ("Subtotal:",  "$"+venta.Subtotal.ToString("N2")),
                ("Descuento:", "$"+venta.Descuento.ToString("N2")),
                ("IVA 15pct:", "$"+venta.Impuesto.ToString("N2")),
                ("TOTAL:",     "$"+venta.Total.ToString("N2")),
            };
            double tw = 160, tx = margen+ancho-tw;
            foreach (var (l, v) in tots)
            {
                if (l == "TOTAL:")
                {
                    gfx.DrawRectangle(new XSolidBrush(ColorPrimario), tx, y, tw, 18);
                    gfx.DrawString(l, FuenteBold, XBrushes.White, new XRect(tx+4,y,tw/2,18),      XStringFormats.CenterLeft);
                    gfx.DrawString(v, FuenteBold, XBrushes.White, new XRect(tx+tw/2,y,tw/2-4,18), XStringFormats.CenterRight);
                    y += 18;
                }
                else
                {
                    gfx.DrawString(l, FuenteNormal, XBrushes.Black, new XRect(tx+4,y,tw/2,14),      XStringFormats.CenterLeft);
                    gfx.DrawString(v, FuenteNormal, XBrushes.Black, new XRect(tx+tw/2,y,tw/2-4,14), XStringFormats.CenterRight);
                    y += 14;
                }
            }
            y += 10;
            gfx.DrawLine(new XPen(ColorBorde, 0.5), margen, y, margen+ancho, y);
            y += 6;
            gfx.DrawString("Generado por RPE - Sistema Integral de Gestion Empresarial",
                FuentePequena, XBrushes.Gray, new XRect(margen, y, ancho, 12), XStringFormats.Center);
            AbrirPdf(doc, "Factura_"+venta.Codigo+"_"+DateTime.Now.ToString("yyyyMMddHHmm")+".pdf");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Error generando PDF: " + ex.Message, "Error PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // --- REPORTE SEMANAL ---
    public static void GenerarYAbrirReporteSemanal(
        IEnumerable<Venta> ventas, DateTime desde, DateTime hasta, IWin32Window? owner = null)
    {
        try
        {
            var lista = ventas.ToList();
            var doc  = new PdfDocument();
            doc.Info.Title  = "Reporte Semanal de Ventas";
            doc.Info.Author = "RPE Sistema";
            var page = doc.AddPage();
            page.Width  = XUnit.FromMillimeter(297);
            page.Height = XUnit.FromMillimeter(210);
            using var gfx = XGraphics.FromPdfPage(page);
            double y = 18, margen = 18, ancho = page.Width.Point - margen * 2;

            gfx.DrawRectangle(new XSolidBrush(ColorPrimario), margen, y, ancho, 44);
            gfx.DrawString("REPORTE SEMANAL DE VENTAS", FuenteTitulo, XBrushes.White,
                new XRect(margen, y, ancho, 28), XStringFormats.Center);
            gfx.DrawString("Periodo: "+desde.ToString("dd/MM/yyyy")+" - "+hasta.ToString("dd/MM/yyyy")+"   |   RPE Sistema",
                FuenteNormal, XBrushes.White, new XRect(margen, y+28, ancho, 16), XStringFormats.Center);
            y += 52;

            var totalVentas   = lista.Sum(v => v.Total);
            var numVentas     = lista.Count;
            var ticketProm    = numVentas > 0 ? totalVentas / numVentas : 0;
            var totalEfectivo = lista.Where(v => v.MetodoPago == RPE.Web.Modelos.Enumerados.MetodoPago.Efectivo).Sum(v => v.Total);
            var totalTarjeta  = lista.Where(v => v.MetodoPago == RPE.Web.Modelos.Enumerados.MetodoPago.Tarjeta).Sum(v => v.Total);
            var totalTransf   = lista.Where(v => v.MetodoPago == RPE.Web.Modelos.Enumerados.MetodoPago.Transferencia).Sum(v => v.Total);

            var kpis = new (string L, string V)[]
            {
                ("Total facturado", "$"+totalVentas.ToString("N2")),
                ("No. de ventas",   numVentas.ToString()),
                ("Ticket promedio", "$"+ticketProm.ToString("N2")),
                ("Efectivo",        "$"+totalEfectivo.ToString("N2")),
                ("Tarjeta",         "$"+totalTarjeta.ToString("N2")),
                ("Transferencia",   "$"+totalTransf.ToString("N2")),
            };
            double kpiW = ancho / kpis.Length;
            for (int i = 0; i < kpis.Length; i++)
            {
                double kx = margen + kpiW * i;
                var bg = i % 2 == 0 ? ColorAcento : ColorPrimario;
                gfx.DrawRectangle(new XSolidBrush(bg), kx, y, kpiW-2, 36);
                gfx.DrawString(kpis[i].V, FuenteSubtitulo, XBrushes.White, new XRect(kx, y+2,  kpiW-2, 20), XStringFormats.Center);
                gfx.DrawString(kpis[i].L, FuentePequena,   XBrushes.White, new XRect(kx, y+22, kpiW-2, 14), XStringFormats.Center);
            }
            y += 44;

            var porDia = lista.GroupBy(v => v.Fecha.Date).Select(g => new {
                Dia     = g.Key.ToString("ddd dd/MM"),
                NumV    = g.Count(),
                TEf     = g.Where(x => x.MetodoPago == RPE.Web.Modelos.Enumerados.MetodoPago.Efectivo).Sum(x => x.Total),
                TTar    = g.Where(x => x.MetodoPago == RPE.Web.Modelos.Enumerados.MetodoPago.Tarjeta).Sum(x => x.Total),
                TTr     = g.Where(x => x.MetodoPago == RPE.Web.Modelos.Enumerados.MetodoPago.Transferencia).Sum(x => x.Total),
                TDia    = g.Sum(x => x.Total)
            }).OrderBy(x => x.Dia).ToList();

            double[] cols = { margen, margen+110, margen+190, margen+270, margen+350, margen+430, margen+ancho };
            string[] hdrs = { "Dia", "Ventas", "Efectivo", "Tarjeta", "Transf.", "Total Dia" };
            gfx.DrawRectangle(new XSolidBrush(ColorAcento), cols[0], y, ancho, 16);
            for (int i = 0; i < hdrs.Length; i++)
                gfx.DrawString(hdrs[i], FuenteBold, XBrushes.White,
                    new XRect(cols[i]+2, y, cols[i+1]-cols[i]-4, 16),
                    i==0?XStringFormats.CenterLeft:XStringFormats.CenterRight);
            y += 16;

            bool altR = false;
            foreach (var d in porDia)
            {
                var bgR = altR ? new XSolidBrush(ColorFilaAlter) : XBrushes.White;
                gfx.DrawRectangle(bgR, cols[0], y, ancho, 14);
                gfx.DrawLine(new XPen(ColorBorde, 0.3), cols[0], y+14, cols[0]+ancho, y+14);
                gfx.DrawString(d.Dia,                FuenteNormal, XBrushes.Black, new XRect(cols[0]+2,y,cols[1]-cols[0]-4,14), XStringFormats.CenterLeft);
                gfx.DrawString(d.NumV.ToString(),    FuenteNormal, XBrushes.Black, new XRect(cols[1]+2,y,cols[2]-cols[1]-4,14), XStringFormats.CenterRight);
                gfx.DrawString("$"+d.TEf.ToString("N2"),  FuenteNormal, XBrushes.Black, new XRect(cols[2]+2,y,cols[3]-cols[2]-4,14), XStringFormats.CenterRight);
                gfx.DrawString("$"+d.TTar.ToString("N2"), FuenteNormal, XBrushes.Black, new XRect(cols[3]+2,y,cols[4]-cols[3]-4,14), XStringFormats.CenterRight);
                gfx.DrawString("$"+d.TTr.ToString("N2"),  FuenteNormal, XBrushes.Black, new XRect(cols[4]+2,y,cols[5]-cols[4]-4,14), XStringFormats.CenterRight);
                gfx.DrawString("$"+d.TDia.ToString("N2"), FuenteBold,   XBrushes.Black, new XRect(cols[5]+2,y,cols[6]-cols[5]-4,14), XStringFormats.CenterRight);
                y += 14; altR = !altR;
            }
            gfx.DrawRectangle(new XSolidBrush(ColorPrimario), cols[0], y, ancho, 16);
            gfx.DrawString("TOTALES",                        FuenteBold, XBrushes.White, new XRect(cols[0]+2,y,cols[1]-cols[0]-4,16), XStringFormats.CenterLeft);
            gfx.DrawString(numVentas.ToString(),             FuenteBold, XBrushes.White, new XRect(cols[1]+2,y,cols[2]-cols[1]-4,16), XStringFormats.CenterRight);
            gfx.DrawString("$"+totalEfectivo.ToString("N2"), FuenteBold, XBrushes.White, new XRect(cols[2]+2,y,cols[3]-cols[2]-4,16), XStringFormats.CenterRight);
            gfx.DrawString("$"+totalTarjeta.ToString("N2"),  FuenteBold, XBrushes.White, new XRect(cols[3]+2,y,cols[4]-cols[3]-4,16), XStringFormats.CenterRight);
            gfx.DrawString("$"+totalTransf.ToString("N2"),   FuenteBold, XBrushes.White, new XRect(cols[4]+2,y,cols[5]-cols[4]-4,16), XStringFormats.CenterRight);
            gfx.DrawString("$"+totalVentas.ToString("N2"),   FuenteBold, XBrushes.White, new XRect(cols[5]+2,y,cols[6]-cols[5]-4,16), XStringFormats.CenterRight);
            y += 22;
            gfx.DrawLine(new XPen(ColorBorde, 0.5), margen, y, margen+ancho, y);
            y += 5;
            gfx.DrawString("Generado el "+DateTime.Now.ToString("dd/MM/yyyy HH:mm")+" - RPE Sistema Integral de Gestion Empresarial",
                FuentePequena, XBrushes.Gray, new XRect(margen, y, ancho, 12), XStringFormats.Center);
            AbrirPdf(doc, "ReporteSemanal_"+desde.ToString("yyyyMMdd")+"_"+hasta.ToString("yyyyMMdd")+".pdf");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Error generando PDF semanal: " + ex.Message, "Error PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void AbrirPdf(PdfDocument doc, string nombreArchivo)
    {
        var tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), nombreArchivo);
        doc.Save(tempPath);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName        = tempPath,
            UseShellExecute = true
        });
    }
}
