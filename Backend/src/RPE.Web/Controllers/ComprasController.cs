using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("compras.ver")]
public class ComprasController : ControladorBase
{
    private readonly RpeContext _db;

    public ComprasController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Compras.Include(c => c.Proveedor).Include(c => c.Usuario).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(c => c.Codigo.Contains(busqueda.Trim())
                || c.Proveedor.Empresa.Contains(busqueda.Trim()) || c.NumeroFactura.Contains(busqueda.Trim()));
        var resultado = await PaginarAsync(consulta.OrderByDescending(c => c.Fecha).Select(c => new CompraVista
        {
            Id = c.Id, Codigo = c.Codigo, Proveedor = c.Proveedor.Empresa, Fecha = c.Fecha.ToString("dd/MM/yyyy"),
            Estado = c.Estado, Total = c.Total, MetodoPago = c.MetodoPago, NumeroFactura = c.NumeroFactura,
            Usuario = c.Usuario.NombreUsuario
        }), pagina, busqueda: busqueda ?? "");
        return View(resultado);
    }

    [PermisoRequerido("compras.crear")]
    public async Task<IActionResult> Crear()
    {
        ViewBag.Proveedores = await _db.Proveedores.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Empresa).ToListAsync();
        ViewBag.Productos = await _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        var ultimo = await _db.Compras.OrderByDescending(c => c.Id).Select(c => c.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo)) int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        return View(new CompraForm { Codigo = $"COM-{num:D3}" });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("compras.crear")]
    public async Task<IActionResult> Crear(CompraForm modelo)
    {
        modelo.Detalles = modelo.Detalles?.Where(d => d.ProductoId > 0 && d.Cantidad > 0).ToList() ?? new();
        if (modelo.Detalles.Count == 0)
            ModelState.AddModelError(string.Empty, "Agregue al menos un producto con cantidad mayor a cero.");

        if (ModelState.IsValid)
        {
            var subtotal = modelo.Detalles.Sum(d => d.Cantidad * d.PrecioUnitario);
            var compra = new Compra
            {
                Codigo = modelo.Codigo.Trim().ToUpper(), ProveedorId = modelo.ProveedorId, Fecha = modelo.Fecha,
                Estado = EstadoDocumento.Pendiente, Subtotal = subtotal, Descuento = modelo.Descuento,
                Impuesto = modelo.Impuesto, Total = subtotal - modelo.Descuento + modelo.Impuesto,
                MetodoPago = modelo.MetodoPago, NumeroFactura = modelo.NumeroFactura?.Trim() ?? "",
                Observaciones = modelo.Observaciones ?? "", UsuarioId = UsuarioId
            };
            foreach (var d in modelo.Detalles)
                compra.Detalles.Add(new DetalleCompra { ProductoId = d.ProductoId, Cantidad = d.Cantidad, PrecioUnitario = d.PrecioUnitario });
            _db.Compras.Add(compra);
            await _db.SaveChangesAsync();
            ViewData["RecienCreada"] = true;
            await Auditoria.RegistrarAsync("Acciones", "Compras", "Compra", compra.Id, $"Compra '{compra.Codigo}' creada por {compra.Total:N2}.");
            TempData["Exito"] = $"Compra {compra.Codigo} registrada.";
            return RedirectToAction("Detalle", new { id = compra.Id });
        }

        ViewBag.Proveedores = await _db.Proveedores.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Empresa).ToListAsync();
        ViewBag.Productos = await _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        return View(modelo);
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var compra = await _db.Compras.Include(c => c.Proveedor).Include(c => c.Usuario)
            .Include(c => c.Detalles).ThenInclude(d => d.Producto)
            .AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (compra == null) return NotFound();
        return View(compra);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("compras.recibir")]
    public async Task<IActionResult> Recibir(int id)
    {
        var compra = await _db.Compras.Include(c => c.Detalles).FirstOrDefaultAsync(c => c.Id == id);
        if (compra == null) return NotFound();
        if (compra.Estado != EstadoDocumento.Pendiente)
        {
            TempData["Error"] = "Solo las compras pendientes pueden recibirse.";
            return RedirectToAction("Detalle", new { id });
        }

        foreach (var d in compra.Detalles)
        {
            var producto = await _db.Productos.FirstOrDefaultAsync(p => p.Id == d.ProductoId);
            if (producto == null) continue;
            var anterior = producto.Existencia;
            producto.Existencia += d.Cantidad;
            if (d.PrecioUnitario > 0) producto.PrecioCompra = d.PrecioUnitario;
            _db.MovimientosInventario.Add(new MovimientoInventario
            {
                ProductoId = producto.Id, Tipo = TipoMovimientoInventario.Entrada, Cantidad = d.Cantidad,
                ExistenciaAnterior = anterior, ExistenciaPosterior = producto.Existencia,
                Motivo = $"Recepción de compra {compra.Codigo}", DocumentoRelacionado = compra.Codigo, UsuarioId = UsuarioId
            });
        }
        compra.Estado = EstadoDocumento.Recibida;
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Compras", "Compra", compra.Id, $"Compra '{compra.Codigo}' recibida.");
        TempData["Exito"] = "Compra recibida; existencias actualizadas.";
        return RedirectToAction("Detalle", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("compras.anular")]
    public async Task<IActionResult> Anular(int id, string motivo)
    {
        var compra = await _db.Compras.FindAsync(id);
        if (compra == null) return NotFound();
        if (compra.Estado != EstadoDocumento.Pendiente)
        {
            TempData["Error"] = "Solo las compras pendientes pueden anularse.";
            return RedirectToAction("Detalle", new { id });
        }
        compra.Estado = EstadoDocumento.Anulada;
        compra.AnuladaPorId = UsuarioId;
        compra.FechaAnulacion = DateTime.Now;
        compra.MotivoAnulacion = motivo ?? "";
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Compras", "Compra", compra.Id, $"Compra '{compra.Codigo}' anulada.");
        TempData["Exito"] = "Compra anulada.";
        return RedirectToAction("Detalle", new { id });
    }

    public async Task<IActionResult> ListaProductos(string term = "")
    {
        var productos = await _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo
                && (term == "" || p.Nombre.Contains(term) || p.Codigo.Contains(term)))
            .OrderBy(p => p.Nombre).Take(20)
            .Select(p => new { id = p.Id, nombre = p.Nombre, codigo = p.Codigo, precio = p.PrecioCompra })
            .ToListAsync();
        return Json(productos);
    }
}