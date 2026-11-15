using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("departamentos.ver")]
public class DepartamentosController : ControladorBase
{
    private readonly RpeContext _db;

    public DepartamentosController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Departamentos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(d => d.Nombre.Contains(busqueda.Trim()) || d.Codigo.Contains(busqueda.Trim()));
        consulta = consulta.OrderBy(d => d.Nombre);

        var resultado = await PaginarAsync(consulta.Select(d => new DepartamentoVista
        {
            Id = d.Id,
            Codigo = d.Codigo,
            Nombre = d.Nombre,
            Descripcion = d.Descripcion,
            CantidadEmpleados = d.Empleados.Count,
            CantidadPuestos = d.Puestos.Count,
            Activo = d.Estado == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");

        return View(resultado);
    }

    [PermisoRequerido("departamentos.editar")]
    public IActionResult Crear() => View("Form", new DepartamentoForm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("departamentos.editar")]
    public async Task<IActionResult> Crear(DepartamentoForm modelo)
    {
        if (await _db.Departamentos.AnyAsync(d => d.Codigo == modelo.Codigo.Trim()))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ese código ya está en uso.");
        if (await _db.Departamentos.AnyAsync(d => d.Nombre == modelo.Nombre.Trim()))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un departamento con ese nombre.");

        if (ModelState.IsValid)
        {
            _db.Departamentos.Add(new Departamento
            {
                Codigo = modelo.Codigo.Trim().ToUpper(),
                Nombre = modelo.Nombre.Trim(),
                Descripcion = modelo.Descripcion
            });
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "RRHH", "Departamento", null, $"Creó el departamento '{modelo.Nombre}'.");
            TempData["Exito"] = "Departamento creado.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [PermisoRequerido("departamentos.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var d = await _db.Departamentos.FindAsync(id);
        if (d == null) return NotFound();
        return View("Form", new DepartamentoForm { Id = d.Id, Codigo = d.Codigo, Nombre = d.Nombre, Descripcion = d.Descripcion });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("departamentos.editar")]
    public async Task<IActionResult> Editar(DepartamentoForm modelo)
    {
        var d = await _db.Departamentos.FindAsync(modelo.Id);
        if (d == null) return NotFound();

        if (await _db.Departamentos.AnyAsync(x => (x.Codigo == modelo.Codigo.Trim() || x.Nombre == modelo.Nombre.Trim()) && x.Id != modelo.Id))
            ModelState.AddModelError("", "Código o nombre ya en uso por otro departamento.");

        if (ModelState.IsValid)
        {
            d.Codigo = modelo.Codigo.Trim().ToUpper();
            d.Nombre = modelo.Nombre.Trim();
            d.Descripcion = modelo.Descripcion;
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "RRHH", "Departamento", d.Id, $"Editó el departamento '{d.Nombre}'.");
            TempData["Exito"] = "Departamento actualizado.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("departamentos.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var d = await _db.Departamentos.FindAsync(id);
        if (d == null) return NotFound();
        d.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }
}

