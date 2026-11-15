using System.Drawing.Printing;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Modelos.Entidades;

namespace RPE.Escritorio.Servicios;

public static class ThermalPrintService
{
    public static void ImprimirTicket(Venta venta, IWin32Window? parent = null)
    {
        try
        {
            var doc = new PrintDocument();
            doc.PrintPage += (_, e) => DibujarTicket(e, venta);

            using var dlg = new PrintPreviewDialog
            {
                Document = doc,
                Width = 460,
                Height = 650,
                StartPosition = FormStartPosition.CenterParent
            };
            dlg.ShowDialog(parent);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al generar ticket de impresión: {ex.Message}", "Error de Impresión", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public static string GenerarTextoTicket(Venta venta)
    {
        using var db = BaseDatos.Crear();
        var emp = db.Empresa.FirstOrDefault();
        var nombreEmpresa = emp?.Nombre ?? "Grupo Nova Empresarial, S.A. de C.V.";
        var direccion = emp?.Direccion ?? "San Salvador, El Salvador";
        var telefono = emp?.Telefono ?? "2222-2222";
        var nit = emp?.NIT ?? "0614-010101-101-1";

        var sb = new StringBuilder();
        sb.AppendLine("==========================================");
        sb.AppendLine(CentrarTexto(nombreEmpresa, 42));
        sb.AppendLine(CentrarTexto(direccion, 42));
        sb.AppendLine(CentrarTexto($"Tel: {telefono} | NIT: {nit}", 42));
        sb.AppendLine("==========================================");
        sb.AppendLine($"COMPROBANTE N°: {venta.Codigo}");
        sb.AppendLine($"FECHA: {venta.Fecha:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"CLIENTE: {(venta.Cliente != null ? venta.Cliente.Nombre : "Consumidor Final")}");
        sb.AppendLine($"ATENDIDO POR: {(venta.Usuario != null ? venta.Usuario.NombreUsuario : "Cajero")}");
        sb.AppendLine($"MÉTODO DE PAGO: {venta.MetodoPago}");
        sb.AppendLine("------------------------------------------");
        sb.AppendLine($"{"CANT",-5} {"DESCRIPCIÓN",-22} {"P.UNIT",7} {"TOTAL",7}");
        sb.AppendLine("------------------------------------------");

        foreach (var det in venta.Detalles)
        {
            var pNombre = det.Producto != null ? det.Producto.Nombre : "Artículo";
            if (pNombre.Length > 22) pNombre = pNombre.Substring(0, 22);
            sb.AppendLine($"{det.Cantidad,-5:N0} {pNombre,-22} ${det.PrecioUnitario,6:N2} ${det.TotalLinea,6:N2}");
        }

        sb.AppendLine("------------------------------------------");
        sb.AppendLine($"{"SUBTOTAL:",-30} ${venta.Subtotal,10:N2}");
        if (venta.Descuento > 0)
        {
            sb.AppendLine($"{"DESCUENTO:",-30} -${venta.Descuento,9:N2}");
        }
        sb.AppendLine($"{"IVA INCLUIDO:",-30} ${venta.Impuesto,10:N2}");
        sb.AppendLine($"{"TOTAL A PAGAR:",-30} ${venta.Total,10:N2}");
        sb.AppendLine("------------------------------------------");
        if (venta.MetodoPago == Web.Modelos.Enumerados.MetodoPago.Efectivo)
        {
            sb.AppendLine($"{"EFECTIVO RECIBIDO:",-30} ${venta.EfectivoRecibido,10:N2}");
            sb.AppendLine($"{"CAMBIO / VUELTO:",-30} ${venta.Cambio,10:N2}");
        }
        sb.AppendLine("==========================================");
        sb.AppendLine(CentrarTexto("¡Gracias por su compra y preferencia!", 42));
        sb.AppendLine(CentrarTexto("Grupo Nova Empresarial", 42));
        sb.AppendLine("==========================================");

        return sb.ToString();
    }

    private static void DibujarTicket(PrintPageEventArgs e, Venta venta)
    {
        var g = e.Graphics;
        if (g == null) return;

        using var font = new Font("Consolas", 8.5F);
        using var bold = new Font("Consolas", 8.5F, FontStyle.Bold);
        using var small = new Font("Consolas", 7.5F);
        using var brush = new SolidBrush(Color.Black);

        float y = 10;
        const float left = 10;
        const float lineH = 14;

        using var db = BaseDatos.Crear();
        var emp = db.Empresa.FirstOrDefault();
        var nombreEmpresa = emp?.Nombre ?? "Grupo Nova Empresarial";
        var direccion = emp?.Direccion ?? "San Salvador, El Salvador";
        var telefono = emp?.Telefono ?? "2222-2222";
        var nit = emp?.NIT ?? "0614-010101-101-1";

        void Imprimir(string texto, Font? f = null, bool centro = false)
        {
            var fn = f ?? font;
            if (centro)
            {
                var sz = g.MeasureString(texto, fn);
                var x = Math.Max(left, (e.PageBounds.Width - sz.Width) / 2);
                g.DrawString(texto, fn, brush, x, y);
            }
            else
            {
                g.DrawString(texto, fn, brush, left, y);
            }
            y += lineH;
        }

        Imprimir("==================================", bold, true);
        Imprimir(nombreEmpresa, bold, true);
        Imprimir(direccion, small, true);
        Imprimir($"Tel: {telefono} | NIT: {nit}", small, true);
        Imprimir("==================================", bold, true);
        Imprimir($"DOC: {venta.Codigo}   {venta.Fecha:dd/MM/yyyy HH:mm}", small);
        Imprimir($"CLIENTE: {(venta.Cliente != null ? venta.Cliente.Nombre : "Consumidor Final")}", small);
        Imprimir($"PAGO: {venta.MetodoPago}", small);
        Imprimir("----------------------------------", bold);
        Imprimir($"{"CANT",-4} {"PRODUCTO",-18} {"TOTAL",8}", bold);
        Imprimir("----------------------------------", bold);

        foreach (var det in venta.Detalles)
        {
            var pNombre = det.Producto?.Nombre ?? "Producto";
            if (pNombre.Length > 18) pNombre = pNombre.Substring(0, 18);
            Imprimir($"{det.Cantidad,-4:N0} {pNombre,-18} ${det.TotalLinea,7:N2}");
        }

        Imprimir("----------------------------------", bold);
        Imprimir($"{"SUBTOTAL:",-22} ${venta.Subtotal,8:N2}");
        if (venta.Descuento > 0)
        {
            Imprimir($"{"DESCUENTO:",-22} -${venta.Descuento,7:N2}");
        }
        Imprimir($"{"TOTAL:",-22} ${venta.Total,8:N2}", bold);
        if (venta.MetodoPago == Web.Modelos.Enumerados.MetodoPago.Efectivo)
        {
            Imprimir($"{"RECIBIDO:",-22} ${venta.EfectivoRecibido,8:N2}");
            Imprimir($"{"CAMBIO:",-22} ${venta.Cambio,8:N2}");
        }
        Imprimir("==================================", bold, true);
        Imprimir("¡Gracias por su preferencia!", small, true);
    }

    private static string CentrarTexto(string texto, int ancho)
    {
        if (texto.Length >= ancho) return texto.Substring(0, ancho);
        var espacio = (ancho - texto.Length) / 2;
        return texto.PadLeft(texto.Length + espacio).PadRight(ancho);
    }
}
