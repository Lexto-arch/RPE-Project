using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("permisos.ver")]
public class PermisosEmpleadosController : ControladorBase
{
    private readonly RpeContext _db;

    public PermisosEmpleadosController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int? estado, int? empleadoId, int pagina = 1)
    {
        var consulta = _db.PermisosEmpleados.Include(p => p.Empleado).AsNoTracking();

        if (estado.HasValue)
            consulta = consulta.Where(p => (int)p.Estado == estado.Value);
        if (empleadoId.HasValue)
            consulta = consulta.Where(p => p.EmpleadoId == empleadoId);

        consulta = consulta.OrderByDescending(p => p.FechaCreacion);

        var resultado = await PaginarAsync(consulta.Select(p => new PermisoEmpleadoVista
        {
            Id = p.Id,
            EmpleadoId = p.EmpleadoId,
            Empleado = p.Empleado.Nombres + " " + p.Empleado.Apellidos,
            Tipo = p.Tipo,
            Fecha = p.Fecha,
            Hora = p.Hora,
            Motivo = p.Motivo,
            Estado = p.Estado,
            FechaCreacion = p.FechaCreacion
        }), pagina);

        ViewBag.EstadoFiltro = estado;
        ViewBag.EmpleadoFiltro = empleadoId;
        ViewBag.Empleados = await _db.Empleados.Where(e => e.EstadoRegistro == EstadoRegistro.Activo).OrderBy(e => e.Apellidos).ToListAsync();
        return View(resultado);
    }

    public async Task<IActionResult> Crear()
    {
        ViewBag.Empleados = await _db.Empleados.Where(e => e.EstadoRegistro == EstadoRegistro.Activo).OrderBy(e => e.Apellidos).ToListAsync();
        return View(new PermisoEmpleadoForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(PermisoEmpleadoForm modelo)
    {
        var empleado = await _db.Empleados.FindAsync(modelo.EmpleadoId);
        if (empleado == null) return NotFound();

        if (ModelState.IsValid)
        {
            _db.PermisosEmpleados.Add(new PermisoEmpleado
            {
                EmpleadoId = empleado.Id,
                Tipo = modelo.Tipo,
                Fecha = modelo.Fecha,
                Hora = modelo.Hora,
                Motivo = modelo.Motivo ?? "",
                CreadaPorId = UsuarioId
            });
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "RRHH", "PermisoEmpleado", null,
                $"Permiso ({modelo.Tipo}) para '{empleado.Nombres}' el {modelo.Fecha:dd/MM/yyyy}.");
            TempData["Exito"] = "Permiso registrado.";
            return RedirectToAction("Index");
        }

        ViewBag.Empleados = await _db.Empleados.Where(e => e.EstadoRegistro == EstadoRegistro.Activo).OrderBy(e => e.Apellidos).ToListAsync();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("permisos.aprobar")]
    public async Task<IActionResult> Aprobar(int id)
        => await CambiarEstadoAsync(id, EstadoSolicitud.Aprobada);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("permisos.aprobar")]
    public async Task<IActionResult> Rechazar(int id)
        => await CambiarEstadoAsync(id, EstadoSolicitud.Rechazada);

    private async Task<IActionResult> CambiarEstadoAsync(int id, EstadoSolicitud estado)
    {
        var permiso = await _db.PermisosEmpleados.Include(p => p.Empleado).FirstOrDefaultAsync(p => p.Id == id);
        if (permiso == null) return NotFound();

        if (permiso.Estado != EstadoSolicitud.Pendiente)
        {
            TempData["Error"] = "Solo puede modificar solicitudes pendientes.";
            return RedirectToAction("Index");
        }

        permiso.Estado = estado;
        permiso.UsuarioApruebaId = UsuarioId;
        permiso.FechaAprobacion = DateTime.Now;
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "RRHH", "PermisoEmpleado", permiso.Id,
            $"{estado} el permiso de '{permiso.Empleado.Nombres}'.");
        TempData["Exito"] = "Solicitud actualizada.";
        return RedirectToAction("Index");
    }
}
