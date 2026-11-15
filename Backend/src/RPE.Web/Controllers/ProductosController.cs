using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("productos.ver")]
public class ProductosController : ControladorBase
{
    private readonly RpeContext _db;

    public ProductosController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int? categoriaId, int? marcaId, int pagina = 1)
    {
        var consulta = _db.Productos.Include(p => p.Categoria).Include(p => p.Marca).Include(p => p.UnidadMedida).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(p => p.Codigo.Contains(busqueda.Trim())
                || p.Nombre.Contains(busqueda.Trim()) || p.CodigoBarras.Contains(busqueda.Trim()));
        if (categoriaId.HasValue) consulta = consulta.Where(p => p.CategoriaId == categoriaId);
        if (marcaId.HasValue) consulta = consulta.Where(p => p.MarcaId == marcaId);

        var resultado = await PaginarAsync(consulta.OrderBy(p => p.Nombre).Select(p => new ProductoVista
        {
            Id = p.Id, Codigo = p.Codigo, Nombre = p.Nombre, Categoria = p.Categoria.Nombre,
            Marca = p.Marca != null ? p.Marca.Nombre : null, UnidadMedida = p.UnidadMedida.Simbolo,
            PrecioCompra = p.PrecioCompra, PrecioVenta = p.PrecioVenta, Existencia = p.Existencia,
            StockMinimo = p.StockMinimo, Activo = p.Estado == EstadoRegistro.Activo,
            RequiereReponer = p.Existencia <= p.StockMinimo
        }), pagina, busqueda: busqueda ?? "");

        ViewBag.CategoriaFiltro = categoriaId;
        ViewBag.MarcaFiltro = marcaId;
        ViewBag.Categorias = await _db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.Marcas = await _db.Marcas.Where(m => m.Estado == EstadoRegistro.Activo).OrderBy(m => m.Nombre).ToListAsync();
        return View(resultado);
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var p = await _db.Productos.Include(p => p.Categoria).Include(p => p.Marca)
            .Include(p => p.UnidadMedida).Include(p => p.Proveedor).Include(p => p.Movimientos)
            .ThenInclude(m => m.Usuario).AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (p == null) return NotFound();
        return View(p);
    }

    [PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Crear()
    {
        await CargarListasVistaAsync();
        return View("Form", new ProductoForm { Codigo = await GenerarCodigoAsync() });
    }

    [PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var p = await _db.Productos.FindAsync(id);
        if (p == null) return NotFound();
        await CargarListasVistaAsync();
        return View("Form", new ProductoForm
        {
            Id = p.Id, Codigo = p.Codigo, SKU = p.SKU, CodigoBarras = p.CodigoBarras, Nombre = p.Nombre,
            Descripcion = p.Descripcion, CategoriaId = p.CategoriaId, MarcaId = p.MarcaId, ProveedorId = p.ProveedorId,
            PrecioCompra = p.PrecioCompra, PrecioVenta = p.PrecioVenta, StockMinimo = p.StockMinimo,
            StockMaximo = p.StockMaximo, UnidadMedidaId = p.UnidadMedidaId, Foto = p.Foto
        });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Crear(ProductoForm modelo)
    {
        if (await _db.Productos.AnyAsync(p => p.Codigo == modelo.Codigo.Trim()))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ya existe un producto con ese código.");
        if (modelo.PrecioVenta <= 0)
            ModelState.AddModelError(nameof(modelo.PrecioVenta), "El precio de venta debe ser mayor a cero.");
        if (ModelState.IsValid)
        {
            var producto = new Producto
            {
                Codigo = modelo.Codigo.Trim().ToUpper(), SKU = modelo.SKU?.Trim() ?? "", CodigoBarras = modelo.CodigoBarras?.Trim() ?? "",
                Nombre = modelo.Nombre.Trim(), Descripcion = modelo.Descripcion ?? "", CategoriaId = modelo.CategoriaId,
                MarcaId = modelo.MarcaId, ProveedorId = modelo.ProveedorId, PrecioCompra = modelo.PrecioCompra,
                PrecioVenta = modelo.PrecioVenta, StockMinimo = modelo.StockMinimo, StockMaximo = modelo.StockMaximo,
                UnidadMedidaId = modelo.UnidadMedidaId, Foto = modelo.Foto ?? "", Existencia = 0
            };
            _db.Productos.Add(producto);
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Inventario", "Producto", producto.Id, $"Producto '{producto.Nombre}' creado.");
            TempData["Exito"] = "Producto creado.";
            return RedirectToAction("Index");
        }
        await CargarListasVistaAsync();
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(ProductoForm modelo)
    {
        var p = await _db.Productos.FindAsync(modelo.Id);
        if (p == null) return NotFound();
        if (await _db.Productos.AnyAsync(x => x.Codigo == modelo.Codigo.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ya existe un producto con ese código.");
        if (modelo.PrecioVenta <= 0)
            ModelState.AddModelError(nameof(modelo.PrecioVenta), "El precio de venta debe ser mayor a cero.");
        if (ModelState.IsValid)
        {
            p.Codigo = modelo.Codigo.Trim().ToUpper(); p.SKU = modelo.SKU?.Trim() ?? ""; p.CodigoBarras = modelo.CodigoBarras?.Trim() ?? "";
            p.Nombre = modelo.Nombre.Trim(); p.Descripcion = modelo.Descripcion ?? ""; p.CategoriaId = modelo.CategoriaId;
            p.MarcaId = modelo.MarcaId; p.ProveedorId = modelo.ProveedorId; p.PrecioCompra = modelo.PrecioCompra;
            p.PrecioVenta = modelo.PrecioVenta; p.StockMinimo = modelo.StockMinimo; p.StockMaximo = modelo.StockMaximo;
            p.UnidadMedidaId = modelo.UnidadMedidaId; p.Foto = modelo.Foto ?? "";
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Inventario", "Producto", p.Id, $"Producto '{p.Nombre}' actualizado.");
            TempData["Exito"] = "Producto actualizado.";
            return RedirectToAction("Index");
        }
        await CargarListasVistaAsync();
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var p = await _db.Productos.FindAsync(id);
        if (p == null) return NotFound();
        p.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }

    [NonAction]
    private async Task CargarListasVistaAsync()
    {
        ViewBag.Categorias = await _db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.Marcas = await _db.Marcas.Where(m => m.Estado == EstadoRegistro.Activo).OrderBy(m => m.Nombre).ToListAsync();
        ViewBag.Unidades = await _db.UnidadesMedida.Where(u => u.Estado == EstadoRegistro.Activo).OrderBy(u => u.Nombre).ToListAsync();
        ViewBag.Proveedores = await _db.Proveedores.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Empresa).ToListAsync();
    }

    [NonAction]
    private async Task<string> GenerarCodigoAsync()
    {
        var ultimo = await _db.Productos.OrderByDescending(p => p.Id).Select(p => p.Codigo).FirstOrDefaultAsync();
        if (string.IsNullOrWhiteSpace(ultimo)) return "PROD-001";
        var num = int.TryParse(ultimo.Split('-').LastOrDefault(), out var n) ? n + 1 : 1;
        return $"PROD-{num:D3}";
    }
}