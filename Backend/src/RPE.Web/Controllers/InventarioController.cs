using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("inventario.ver")]
public class InventarioController : ControladorBase
{
    private readonly RpeContext _db;

    public InventarioController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int categoriaId = 0, int pagina = 1)
    {
        var consulta = _db.Productos.Include(p => p.Categoria).Include(p => p.UnidadMedida).Where(p => p.Estado == EstadoRegistro.Activo).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(p => p.Codigo.Contains(busqueda.Trim()) || p.Nombre.Contains(busqueda.Trim()));
        if (categoriaId > 0) consulta = consulta.Where(p => p.CategoriaId == categoriaId);

        var resultado = await PaginarAsync(consulta.OrderBy(p => p.Nombre).Select(p => new ExistenciasVista
        {
            ProductoId = p.Id, Codigo = p.Codigo, Nombre = p.Nombre, Categoria = p.Categoria.Nombre,
            UnidadMedida = p.UnidadMedida.Simbolo, Existencia = p.Existencia, StockMinimo = p.StockMinimo,
            CostoUnitario = p.PrecioCompra
        }), pagina, busqueda: busqueda ?? "");

        ViewBag.CategoriaFiltro = categoriaId;
        ViewBag.Categorias = await _db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();

        var resumen = await consulta.GroupBy(p => 1).Select(g => new
        {
            Valor = g.Sum(p => p.Existencia * p.PrecioCompra),
            Unidades = g.Sum(p => p.Existencia),
            Bajos = g.Count(p => p.Existencia <= p.StockMinimo)
        }).FirstOrDefaultAsync();
        ViewBag.ValorInventario = resumen?.Valor ?? 0;
        ViewBag.TotalUnidades = resumen?.Unidades ?? 0;
        ViewBag.ProductosBajos = resumen?.Bajos ?? 0;
        return View(resultado);
    }

    public async Task<IActionResult> Movimientos(int? productoId, int? tipo, int pagina = 1)
    {
        var consulta = _db.MovimientosInventario.Include(m => m.Producto).Include(m => m.Usuario).AsNoTracking();
        if (productoId.HasValue) consulta = consulta.Where(m => m.ProductoId == productoId);
        if (tipo.HasValue) consulta = consulta.Where(m => (int)m.Tipo == tipo);

        var resultado = await PaginarAsync(consulta.OrderByDescending(m => m.Fecha).Select(m => new MovimientoVista
        {
            Id = m.Id, ProductoId = m.ProductoId, Producto = m.Producto.Nombre, Tipo = m.Tipo,
            Cantidad = m.Cantidad, Posterior = m.ExistenciaPosterior.ToString("N0"),
            Fecha = m.Fecha.ToString("dd/MM/yyyy HH:mm"), Motivo = m.Motivo,
            DocumentoRelacionado = m.DocumentoRelacionado, Usuario = m.Usuario.NombreUsuario
        }), pagina);

        ViewBag.ProductoFiltro = productoId;
        ViewBag.TipoFiltro = tipo;
        ViewBag.Productos = await _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        return View(resultado);
    }

    [PermisoRequerido("inventario.ajustar")]
    public async Task<IActionResult> Ajustar(int? productoId)
    {
        var productos = await _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        if (productoId == null && productos.Count > 0) productoId = productos[0].Id;
        ViewBag.Productos = productos;
        var p = productos.FirstOrDefault(x => x.Id == productoId);
        return View(new AjusteStockForm { ProductoId = productoId ?? 0, ProductoNombre = p?.Nombre, ExistenciaActual = p?.Existencia ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("inventario.ajustar")]
    public async Task<IActionResult> Ajustar(AjusteStockForm modelo)
    {
        var producto = await _db.Productos.FindAsync(modelo.ProductoId);
        if (producto == null) { ModelState.AddModelError(nameof(modelo.ProductoId), "Producto inválido."); }
        else
        {
            if (modelo.Tipo != TipoMovimientoInventario.Devolucion && modelo.Tipo != TipoMovimientoInventario.Entrada
                && producto.Existencia < modelo.Cantidad)
                ModelState.AddModelError(nameof(modelo.Cantidad), "No hay existencia suficiente para esta salida.");
            if (string.IsNullOrWhiteSpace(modelo.Motivo))
                ModelState.AddModelError(nameof(modelo.Motivo), "Indique el motivo del ajuste.");
        }

        if (ModelState.IsValid && producto != null)
        {
            var anterior = producto.Existencia;
            var nueva = modelo.Tipo switch
            {
                TipoMovimientoInventario.Entrada or TipoMovimientoInventario.Devolucion => anterior + modelo.Cantidad,
                _ => anterior - modelo.Cantidad
            };
            producto.Existencia = nueva;
            _db.MovimientosInventario.Add(new MovimientoInventario
            {
                ProductoId = producto.Id, Tipo = modelo.Tipo, Cantidad = modelo.Cantidad,
                ExistenciaAnterior = anterior, ExistenciaPosterior = nueva, Motivo = modelo.Motivo.Trim(),
                UsuarioId = UsuarioId, DocumentoRelacionado = "AJUSTE"
            });
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Inventario", "Movimiento", null,
                $"Ajuste {modelo.Tipo} de {modelo.Cantidad} '{producto.Nombre}' ({anterior} → {nueva}).");
            TempData["Exito"] = "Stock ajustado.";
            return RedirectToAction("Movimientos", new { productoId = producto.Id });
        }

        ViewBag.Productos = await _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        var prod = await _db.Productos.FindAsync(modelo.ProductoId);
        modelo.ProductoNombre = prod?.Nombre;
        modelo.ExistenciaActual = prod?.Existencia ?? 0;
        return View(modelo);
    }

    [HttpPost, PermisoRequerido("inventario.ajustar")]
    public async Task<IActionResult> CambiarProducto([FromBody] int productoId)
    {
        var p = await _db.Productos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == productoId);
        if (p == null) return NotFound();
        return Json(new { nombre = p.Nombre, existencia = p.Existencia });
    }
}