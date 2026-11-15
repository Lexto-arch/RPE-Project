using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("puestos.ver")]
public class PuestosController : ControladorBase
{
    private readonly RpeContext _db;

    public PuestosController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int? departamentoId, int pagina = 1)
    {
        var consulta = _db.Puestos.Include(p => p.Departamento).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(p => p.Nombre.Contains(busqueda.Trim()) || p.Codigo.Contains(busqueda.Trim()));
        if (departamentoId.HasValue)
            consulta = consulta.Where(p => p.DepartamentoId == departamentoId);
        consulta = consulta.OrderBy(p => p.Departamento.Nombre).ThenBy(p => p.Nombre);

        var resultado = await PaginarAsync(consulta.Select(p => new PuestoVista
        {
            Id = p.Id,
            Codigo = p.Codigo,
            Nombre = p.Nombre,
            Departamento = p.Departamento.Nombre,
            SalarioMinimo = p.SalarioMinimo,
            SalarioMaximo = p.SalarioMaximo,
            CantidadEmpleados = p.Empleados.Count,
            Activo = p.Estado == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");

        ViewBag.DepartamentoFiltro = departamentoId;
        ViewBag.Departamentos = await _db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        return View(resultado);
    }

    [PermisoRequerido("puestos.editar")]
    public async Task<IActionResult> Crear()
    {
        await CargarDepartamentosAsync();
        return View("Form", new PuestoForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("puestos.editar")]
    public async Task<IActionResult> Crear(PuestoForm modelo)
    {
        if (await _db.Puestos.AnyAsync(p => p.Codigo == modelo.Codigo.Trim()))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ese código ya está en uso.");

        if (ModelState.IsValid)
        {
            _db.Puestos.Add(new Puesto
            {
                Codigo = modelo.Codigo.Trim().ToUpper(),
                Nombre = modelo.Nombre.Trim(),
                Descripcion = modelo.Descripcion,
                DepartamentoId = modelo.DepartamentoId,
                SalarioMinimo = modelo.SalarioMinimo,
                SalarioMaximo = modelo.SalarioMaximo
            });
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "RRHH", "Puesto", null, $"Creó el puesto '{modelo.Nombre}'.");
            TempData["Exito"] = "Puesto creado.";
            return RedirectToAction("Index");
        }
        await CargarDepartamentosAsync();
        return View("Form", modelo);
    }

    [PermisoRequerido("puestos.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var p = await _db.Puestos.FindAsync(id);
        if (p == null) return NotFound();
        await CargarDepartamentosAsync();
        return View("Form", new PuestoForm
        {
            Id = p.Id,
            Codigo = p.Codigo,
            Nombre = p.Nombre,
            Descripcion = p.Descripcion,
            DepartamentoId = p.DepartamentoId,
            SalarioMinimo = p.SalarioMinimo,
            SalarioMaximo = p.SalarioMaximo
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("puestos.editar")]
    public async Task<IActionResult> Editar(PuestoForm modelo)
    {
        var p = await _db.Puestos.FindAsync(modelo.Id);
        if (p == null) return NotFound();

        if (await _db.Puestos.AnyAsync(x => x.Codigo == modelo.Codigo.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ese código ya está en uso.");

        if (ModelState.IsValid)
        {
            p.Codigo = modelo.Codigo.Trim().ToUpper();
            p.Nombre = modelo.Nombre.Trim();
            p.Descripcion = modelo.Descripcion;
            p.DepartamentoId = modelo.DepartamentoId;
            p.SalarioMinimo = modelo.SalarioMinimo;
            p.SalarioMaximo = modelo.SalarioMaximo;
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "RRHH", "Puesto", p.Id, $"Editó el puesto '{p.Nombre}'.");
            TempData["Exito"] = "Puesto actualizado.";
            return RedirectToAction("Index");
        }
        await CargarDepartamentosAsync();
        return View("Form", modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("puestos.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var p = await _db.Puestos.FindAsync(id);
        if (p == null) return NotFound();
        p.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }

    private async Task CargarDepartamentosAsync()
        => ViewBag.Departamentos = await _db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
}

public class PuestoForm
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int DepartamentoId { get; set; }
    public decimal SalarioMinimo { get; set; }
    public decimal SalarioMaximo { get; set; }
}
