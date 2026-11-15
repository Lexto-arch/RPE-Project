using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("inventario.ver")]
public class InventarioFisicoController : ControladorBase
{
    private readonly RpeContext _db;

    public InventarioFisicoController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int pagina = 1)
    {
        var consulta = _db.InventariosFisicos.Include(i => i.Usuario).Include(i => i.Detalles).AsNoTracking();
        var resultado = await PaginarAsync(consulta.OrderByDescending(i => i.Fecha).Select(i => new InventarioFisicoVista
        {
            Id = i.Id, Codigo = i.Codigo, Fecha = i.Fecha, Estado = i.Estado, Usuario = i.Usuario.NombreUsuario,
            Detalles = i.Detalles.Count
        }), pagina);
        return View(resultado);
    }

    [PermisoRequerido("inventario.ajustar")]
    public async Task<IActionResult> Crear()
    {
        ViewBag.Categorias = await _db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        var ultimo = await _db.InventariosFisicos.OrderByDescending(i => i.Id).Select(i => i.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo)) int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        return View(new InventarioFisicoForm { Codigo = $"CON-{num:D3}" });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("inventario.ajustar")]
    public async Task<IActionResult> Crear(InventarioFisicoForm modelo)
    {
        var productos = await _db.Productos
            .Where(p => p.Estado == EstadoRegistro.Activo && (modelo.CategoriaId == 0 || p.CategoriaId == modelo.CategoriaId))
            .OrderBy(p => p.Nombre).ToListAsync();
        if (productos.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "No hay productos para contar en la categoría seleccionada.");
            ViewBag.Categorias = await _db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
            return View(modelo);
        }

        var inventario = new InventarioFisico
        {
            Codigo = modelo.Codigo.Trim().ToUpper(), Fecha = DateTime.Now,
            Estado = EstadoDocumento.Pendiente, UsuarioId = UsuarioId, Observaciones = modelo.Observaciones ?? ""
        };
        foreach (var p in productos)
            inventario.Detalles.Add(new DetalleInventarioFisico { ProductoId = p.Id, CantidadSistema = p.Existencia, CantidadFisica = p.Existencia });
        _db.InventariosFisicos.Add(inventario);
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Inventario", "InventarioFisico", inventario.Id,
            $"Conteo '{inventario.Codigo}' creado con {productos.Count} productos.");
        return RedirectToAction("Contar", new { id = inventario.Id });
    }

    [PermisoRequerido("inventario.ajustar")]
    public async Task<IActionResult> Contar(int id)
    {
        var inventario = await CargarConteoAsync(id, incluirUsuario: true);
        if (inventario == null) return NotFound();
        ViewBag.Detalles = inventario.Detalles.OrderBy(d => d.Producto!.Nombre).Select(d => new DetalleConteoVista
        {
            Id = d.Id, ProductoId = d.ProductoId, Codigo = d.Producto!.Codigo, Nombre = d.Producto.Nombre,
            Unidad = d.Producto.UnidadMedida.Simbolo, CantidadSistema = d.CantidadSistema, CantidadFisica = d.CantidadFisica
        }).ToList();
        return View(inventario);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("inventario.ajustar")]
    public async Task<IActionResult> GuardarConteo(int id, Dictionary<string, decimal> cantidades)
    {
        var inventario = await CargarConteoAsync(id);
        if (inventario == null) return NotFound();
        if (inventario.Estado != EstadoDocumento.Pendiente)
        {
            TempData["Error"] = "Este conteo ya no está pendiente.";
            return RedirectToAction("Contar", new { id });
        }

        foreach (var detalle in inventario.Detalles)
        {
            if (cantidades.TryGetValue(detalle.ProductoId.ToString(), out var valor) && valor >= 0)
                detalle.CantidadFisica = valor;
        }
        inventario.Estado = EstadoDocumento.Completada;
        inventario.AutorizadoPorId = UsuarioId;
        inventario.FechaAutorizacion = DateTime.Now;

        foreach (var detalle in inventario.Detalles)
        {
            var dif = detalle.CantidadFisica - detalle.CantidadSistema;
            if (dif == 0) continue;
            var producto = await _db.Productos.FindAsync(detalle.ProductoId);
            if (producto == null) continue;
            var anterior = producto.Existencia;
            var nueva = detalle.CantidadFisica;
            producto.Existencia = nueva;
            _db.MovimientosInventario.Add(new MovimientoInventario
            {
                ProductoId = producto.Id, Tipo = TipoMovimientoInventario.Ajuste, Cantidad = Math.Abs(dif),
                ExistenciaAnterior = anterior, ExistenciaPosterior = nueva,
                Motivo = $"Conteo físico {inventario.Codigo}", DocumentoRelacionado = inventario.Codigo,
                UsuarioId = UsuarioId
            });
        }
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Inventario", "InventarioFisico", inventario.Id,
            $"Conteo '{inventario.Codigo}' completado y diferencias aplicadas.");
        TempData["Exito"] = "Conteo guardado y diferencias aplicadas al inventario.";
        return RedirectToAction("Detalle", new { id });
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var inventario = await _db.InventariosFisicos
            .Include(i => i.Usuario).Include(i => i.AutorizadoPor)
            .Include(i => i.Detalles).ThenInclude(d => d.Producto)
            .AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (inventario == null) return NotFound();
        return View(inventario);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("inventario.ajustar")]
    public async Task<IActionResult> Anular(int id)
    {
        var inventario = await _db.InventariosFisicos.FindAsync(id);
        if (inventario == null) return NotFound();
        if (inventario.Estado != EstadoDocumento.Pendiente)
        {
            TempData["Error"] = "Solo puede anular conteos pendientes.";
            return RedirectToAction("Index");
        }
        inventario.Estado = EstadoDocumento.Anulada;
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Inventario", "InventarioFisico", inventario.Id, $"Conteo '{inventario.Codigo}' anulado.");
        TempData["Exito"] = "Conteo anulado.";
        return RedirectToAction("Index");
    }

    [NonAction]
    private async Task<InventarioFisico?> CargarConteoAsync(int id, bool incluirUsuario = false)
    {
        IQueryable<InventarioFisico> q = _db.InventariosFisicos
            .Include(i => i.Detalles).ThenInclude(d => d.Producto).ThenInclude(p => p.UnidadMedida);
        if (incluirUsuario) q = q.Include(i => i.Usuario).Include(i => i.AutorizadoPor);
        return await q.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
    }
}