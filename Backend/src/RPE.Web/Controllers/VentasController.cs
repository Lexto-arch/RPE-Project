using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("ventas.ver")]
public class VentasController : ControladorBase
{
    private readonly RpeContext _db;

    public VentasController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Ventas.Include(v => v.Usuario).Include(v => v.Cliente).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(v => v.Codigo.Contains(busqueda.Trim()) || v.Cliente!.Nombre.Contains(busqueda.Trim()));
        var resultado = await PaginarAsync(consulta.OrderByDescending(v => v.Fecha).Select(v => new VentaVista
        {
            Id = v.Id, Codigo = v.Codigo, Cliente = v.Cliente != null ? v.Cliente.Nombre : "Consumidor Final",
            Fecha = v.Fecha.ToString("dd/MM/yyyy HH:mm"), Estado = v.Estado, Total = v.Total,
            MetodoPago = v.MetodoPago, Usuario = v.Usuario.NombreUsuario
        }), pagina, busqueda: busqueda ?? "");
        return View(resultado);
    }

    [PermisoRequerido("ventas.crear")]
    public async Task<IActionResult> Nueva()
    {
        ViewBag.Clientes = await _db.Clientes.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.Productos = await _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        return View(new VentaForm());
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("ventas.crear")]
    public async Task<IActionResult> Nueva(VentaForm modelo)
    {
        modelo.Detalles = modelo.Detalles?.Where(d => d.ProductoId > 0 && d.Cantidad > 0).ToList() ?? new();
        if (modelo.Detalles.Count == 0)
            ModelState.AddModelError(string.Empty, "Agregue al menos un producto.");

        var permitirSinExistencia = (await _db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == "inventario.permitir_venta_sin_existencia"))?.Valor == "true";
        if (!permitirSinExistencia && ModelState.IsValid)
        {
            foreach (var d in modelo.Detalles)
            {
                var p = await _db.Productos.FindAsync(d.ProductoId);
                if (p != null && d.Cantidad > p.Existencia)
                {
                    ModelState.AddModelError(string.Empty, $"No hay existencia suficiente de '{p.Nombre}' (disponible: {p.Existencia:N0}).");
                    break;
                }
            }
        }

        if (ModelState.IsValid)
        {
            var codigo = await GenerarCodigoAsync();
            var venta = new Venta
            {
                Codigo = codigo, ClienteId = modelo.ClienteId, Fecha = DateTime.Now,
                Estado = EstadoDocumento.Completada, MetodoPago = modelo.MetodoPago,
                EfectivoRecibido = modelo.EfectivoRecibido, Observaciones = modelo.Observaciones ?? "",
                UsuarioId = UsuarioId
            };
            var cajaAbierta = await _db.Cajas.FirstOrDefaultAsync(c => c.UsuarioId == UsuarioId && c.Estado == EstadoCaja.Abierta);
            if (cajaAbierta != null) venta.CajaId = cajaAbierta.Id;
            decimal sub = 0;
            foreach (var d in modelo.Detalles)
            {
                var producto = await _db.Productos.FindAsync(d.ProductoId);
                if (producto == null) continue;
                var st = d.Cantidad * d.PrecioUnitario;
                sub += st;
                venta.Detalles.Add(new DetalleVenta
                {
                    ProductoId = producto.Id, Cantidad = d.Cantidad, PrecioUnitario = d.PrecioUnitario,
                    Descuento = 0, Impuesto = 0, Subtotal = st, TotalLinea = st
                });
                producto.Existencia -= d.Cantidad;
                _db.MovimientosInventario.Add(new MovimientoInventario
                {
                    ProductoId = producto.Id, Tipo = TipoMovimientoInventario.Salida, Cantidad = d.Cantidad,
                    ExistenciaAnterior = producto.Existencia + d.Cantidad, ExistenciaPosterior = producto.Existencia,
                    Motivo = "Venta", DocumentoRelacionado = codigo, UsuarioId = UsuarioId
                });
            }
            venta.Subtotal = sub;
            venta.Descuento = modelo.Descuento;
            venta.Impuesto = sub * 0.15m;
            venta.Total = sub - modelo.Descuento + venta.Impuesto;
            venta.Cambio = Math.Max(0, modelo.EfectivoRecibido - venta.Total);
            _db.Ventas.Add(venta);
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Ventas", "Venta", venta.Id,
                $"Venta '{venta.Codigo}' registrada por {venta.Total:N2} ({modelo.MetodoPago}).");
            TempData["Exito"] = $"Venta {venta.Codigo} registrada.";
            return RedirectToAction("Detalle", new { id = venta.Id });
        }

        ViewBag.Clientes = await _db.Clientes.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.Productos = await _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        return View(modelo);
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var venta = await _db.Ventas.Include(v => v.Cliente).Include(v => v.Usuario).Include(v => v.AnuladaPor)
            .Include(v => v.Detalles).ThenInclude(d => d.Producto)
            .AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (venta == null) return NotFound();
        return View(venta);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("ventas.anular")]
    public async Task<IActionResult> Anular(int id, string motivo)
    {
        var venta = await _db.Ventas.Include(v => v.Detalles).FirstOrDefaultAsync(v => v.Id == id);
        if (venta == null) return NotFound();
        if (venta.Estado != EstadoDocumento.Completada)
        {
            TempData["Error"] = "Esta venta no puede anularse.";
            return RedirectToAction("Detalle", new { id });
        }
        foreach (var d in venta.Detalles)
        {
            var producto = await _db.Productos.FindAsync(d.ProductoId);
            if (producto == null) continue;
            var anterior = producto.Existencia;
            producto.Existencia += d.Cantidad;
            _db.MovimientosInventario.Add(new MovimientoInventario
            {
                ProductoId = producto.Id, Tipo = TipoMovimientoInventario.Devolucion, Cantidad = d.Cantidad,
                ExistenciaAnterior = anterior, ExistenciaPosterior = producto.Existencia,
                Motivo = $"Anulación de venta {venta.Codigo}", DocumentoRelacionado = venta.Codigo, UsuarioId = UsuarioId
            });
        }
        venta.Estado = EstadoDocumento.Anulada;
        venta.AnuladaPorId = UsuarioId;
        venta.FechaAnulacion = DateTime.Now;
        venta.MotivoAnulacion = motivo ?? "";
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Ventas", "Venta", venta.Id, $"Venta '{venta.Codigo}' anulada.");
        TempData["Exito"] = "Venta anulada y existencias restauradas.";
        return RedirectToAction("Detalle", new { id });
    }

    [NonAction]
    private async Task<string> GenerarCodigoAsync()
    {
        var ultimo = await _db.Ventas.OrderByDescending(v => v.Id).Select(v => v.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo)) int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        return $"VEN-{num:D3}";
    }
}