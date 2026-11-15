using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("productos.ver")]
public class CategoriasController : ControladorBase
{
    private readonly RpeContext _db;

    public CategoriasController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Categorias.Where(c => !string.IsNullOrWhiteSpace(busqueda)
            ? c.Nombre.Contains(busqueda.Trim()) || c.Codigo.Contains(busqueda.Trim())
            : true).OrderBy(c => c.Nombre).AsNoTracking();
        var resultado = await PaginarAsync(consulta.Select(c => new CatalogoVista
        {
            Id = c.Id,
            Codigo = c.Codigo,
            Nombre = c.Nombre,
            Descripcion = c.Descripcion,
            CantidadProductos = c.Productos.Count,
            Activo = c.Estado == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");
        return View(resultado);
    }

    [PermisoRequerido("productos.editar")]
    public IActionResult Crear() => View("Form", new CatalogoForm());
    [PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var c = await _db.Categorias.FindAsync(id);
        if (c == null) return NotFound();
        return View("Form", new CatalogoForm { Id = c.Id, Codigo = c.Codigo, Nombre = c.Nombre, Descripcion = c.Descripcion });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Crear(CatalogoForm modelo)
    {
        if (await _db.Categorias.AnyAsync(c => c.Nombre == modelo.Nombre.Trim()))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe una categoría con ese nombre.");
        if (ModelState.IsValid)
        {
            _db.Categorias.Add(new Categoria { Codigo = modelo.Codigo.Trim().ToUpper(), Nombre = modelo.Nombre.Trim(), Descripcion = modelo.Descripcion });
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Categoría creada.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(CatalogoForm modelo)
    {
        var c = await _db.Categorias.FindAsync(modelo.Id);
        if (c == null) return NotFound();
        if (await _db.Categorias.AnyAsync(x => x.Nombre == modelo.Nombre.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe una categoría con ese nombre.");
        if (ModelState.IsValid)
        {
            c.Codigo = modelo.Codigo.Trim().ToUpper();
            c.Nombre = modelo.Nombre.Trim();
            c.Descripcion = modelo.Descripcion;
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Categoría actualizada.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var c = await _db.Categorias.FindAsync(id);
        if (c == null) return NotFound();
        c.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }
}

[PermisoRequerido("productos.ver")]
public class MarcasController : ControladorBase
{
    private readonly RpeContext _db;

    public MarcasController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Marcas.Where(m => string.IsNullOrWhiteSpace(busqueda) || m.Nombre.Contains(busqueda.Trim())).OrderBy(m => m.Nombre).AsNoTracking();
        var resultado = await PaginarAsync(consulta.Select(m => new CatalogoVista
        {
            Id = m.Id, Codigo = m.Codigo, Nombre = m.Nombre,
            CantidadProductos = m.Productos.Count,
            Activo = m.Estado == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");
        return View(resultado);
    }

    [PermisoRequerido("productos.editar")]
    public IActionResult Crear() => View("Form", new CatalogoForm());
    [PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var m = await _db.Marcas.FindAsync(id);
        if (m == null) return NotFound();
        return View("Form", new CatalogoForm { Id = m.Id, Codigo = m.Codigo, Nombre = m.Nombre });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Crear(CatalogoForm modelo)
    {
        if (await _db.Marcas.AnyAsync(m => m.Nombre == modelo.Nombre.Trim()))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe una marca con ese nombre.");
        if (ModelState.IsValid)
        {
            _db.Marcas.Add(new Marca { Codigo = modelo.Codigo.Trim().ToUpper(), Nombre = modelo.Nombre.Trim() });
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Marca creada.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(CatalogoForm modelo)
    {
        var m = await _db.Marcas.FindAsync(modelo.Id);
        if (m == null) return NotFound();
        if (await _db.Marcas.AnyAsync(x => x.Nombre == modelo.Nombre.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe una marca con ese nombre.");
        if (ModelState.IsValid)
        {
            m.Codigo = modelo.Codigo.Trim().ToUpper();
            m.Nombre = modelo.Nombre.Trim();
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Marca actualizada.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var m = await _db.Marcas.FindAsync(id);
        if (m == null) return NotFound();
        m.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }
}

[PermisoRequerido("productos.ver")]
public class UnidadesMedidaController : ControladorBase
{
    private readonly RpeContext _db;

    public UnidadesMedidaController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.UnidadesMedida.Where(u => string.IsNullOrWhiteSpace(busqueda) || u.Nombre.Contains(busqueda.Trim())).OrderBy(u => u.Nombre).AsNoTracking();
        var resultado = await PaginarAsync(consulta.Select(u => new CatalogoVista
        {
            Id = u.Id, Codigo = u.Codigo, Nombre = u.Nombre, Descripcion = u.Simbolo,
            CantidadProductos = u.Productos.Count,
            Activo = u.Estado == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");
        return View(resultado);
    }

    [PermisoRequerido("productos.editar")]
    public IActionResult Crear() => View("Form", new CatalogoForm());
    [PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var u = await _db.UnidadesMedida.FindAsync(id);
        if (u == null) return NotFound();
        return View("Form", new CatalogoForm { Id = u.Id, Codigo = u.Codigo, Nombre = u.Nombre, Descripcion = u.Simbolo });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Crear(CatalogoForm modelo)
    {
        if (await _db.UnidadesMedida.AnyAsync(u => u.Nombre == modelo.Nombre.Trim()))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe una unidad con ese nombre.");
        if (ModelState.IsValid)
        {
            _db.UnidadesMedida.Add(new UnidadMedida { Codigo = modelo.Codigo.Trim().ToUpper(), Nombre = modelo.Nombre.Trim(), Simbolo = modelo.Descripcion });
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Unidad creada.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(CatalogoForm modelo)
    {
        var u = await _db.UnidadesMedida.FindAsync(modelo.Id);
        if (u == null) return NotFound();
        if (await _db.UnidadesMedida.AnyAsync(x => x.Nombre == modelo.Nombre.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe una unidad con ese nombre.");
        if (ModelState.IsValid)
        {
            u.Codigo = modelo.Codigo.Trim().ToUpper();
            u.Nombre = modelo.Nombre.Trim();
            u.Simbolo = modelo.Descripcion;
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Unidad actualizada.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var u = await _db.UnidadesMedida.FindAsync(id);
        if (u == null) return NotFound();
        u.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }
}