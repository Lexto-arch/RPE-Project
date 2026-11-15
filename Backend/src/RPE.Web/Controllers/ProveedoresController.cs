using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("productos.ver")]
public class ProveedoresController : ControladorBase
{
    private readonly RpeContext _db;

    public ProveedoresController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Proveedores.Where(p => string.IsNullOrWhiteSpace(busqueda)
            || p.Empresa.Contains(busqueda.Trim()) || p.NIT.Contains(busqueda.Trim()) || p.Contacto.Contains(busqueda.Trim()))
            .OrderBy(p => p.Empresa).AsNoTracking();
        var resultado = await PaginarAsync(consulta.Select(p => new ProveedorVista
        {
            Id = p.Id, Codigo = p.Codigo, Empresa = p.Empresa, Contacto = p.Contacto, NIT = p.NIT,
            Telefono = p.Telefono, Correo = p.Correo, CantidadProductos = p.Productos.Count,
            Activo = p.Estado == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");
        return View(resultado);
    }

    [PermisoRequerido("productos.editar")]
    public IActionResult Crear() => View("Form", new ProveedorForm());

    [PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var p = await _db.Proveedores.FindAsync(id);
        if (p == null) return NotFound();
        return View("Form", new ProveedorForm
        {
            Id = p.Id, Codigo = p.Codigo, Empresa = p.Empresa, Contacto = p.Contacto, NIT = p.NIT,
            Telefono = p.Telefono, Correo = p.Correo, Direccion = p.Direccion, CondicionesPago = p.CondicionesPago
        });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Crear(ProveedorForm modelo)
    {
        if (await _db.Proveedores.AnyAsync(p => p.Empresa == modelo.Empresa.Trim()))
            ModelState.AddModelError(nameof(modelo.Empresa), "Ya existe un proveedor con ese nombre.");
        if (ModelState.IsValid)
        {
            _db.Proveedores.Add(new Proveedor
            {
                Codigo = modelo.Codigo.Trim().ToUpper(), Empresa = modelo.Empresa.Trim(), Contacto = modelo.Contacto,
                NIT = modelo.NIT?.Trim(), Telefono = modelo.Telefono?.Trim(), Correo = modelo.Correo?.Trim(),
                Direccion = modelo.Direccion, CondicionesPago = modelo.CondicionesPago
            });
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Proveedor creado.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> Editar(ProveedorForm modelo)
    {
        var p = await _db.Proveedores.FindAsync(modelo.Id);
        if (p == null) return NotFound();
        if (await _db.Proveedores.AnyAsync(x => x.Empresa == modelo.Empresa.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Empresa), "Ya existe un proveedor con ese nombre.");
        if (ModelState.IsValid)
        {
            p.Codigo = modelo.Codigo.Trim().ToUpper();
            p.Empresa = modelo.Empresa.Trim();
            p.Contacto = modelo.Contacto ?? "";
            p.NIT = modelo.NIT?.Trim() ?? "";
            p.Telefono = modelo.Telefono?.Trim() ?? "";
            p.Correo = modelo.Correo?.Trim() ?? "";
            p.Direccion = modelo.Direccion ?? "";
            p.CondicionesPago = modelo.CondicionesPago ?? "";
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Proveedor actualizado.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("productos.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var p = await _db.Proveedores.FindAsync(id);
        if (p == null) return NotFound();
        p.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }
}