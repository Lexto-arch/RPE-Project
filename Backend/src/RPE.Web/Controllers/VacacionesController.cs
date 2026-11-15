using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;
using RPE.Web.Servicios;

namespace RPE.Web.Controllers;

[PermisoRequerido("vacaciones.ver")]
public class VacacionesController : ControladorBase
{
    private readonly RpeContext _db;
    private readonly IServicioEmpresa _servicioEmpresa;

    public VacacionesController(RpeContext db, IServicioEmpresa servicioEmpresa)
    {
        _db = db;
        _servicioEmpresa = servicioEmpresa;
    }

    public async Task<IActionResult> Index(int? estado, int? empleadoId, int pagina = 1)
    {
        var consulta = _db.SolicitudesVacaciones.Include(s => s.Empleado).Include(s => s.CreadaPor).AsNoTracking();

        if (estado.HasValue)
            consulta = consulta.Where(s => (int)s.Estado == estado.Value);
        if (empleadoId.HasValue)
            consulta = consulta.Where(s => s.EmpleadoId == empleadoId);

        consulta = consulta.OrderByDescending(s => s.FechaCreacion);

        var resultado = await PaginarAsync(consulta.Select(s => new SolicitudVacacionVista
        {
            Id = s.Id,
            EmpleadoId = s.EmpleadoId,
            Empleado = s.Empleado.Nombres + " " + s.Empleado.Apellidos,
            FechaInicio = s.FechaInicio,
            FechaFin = s.FechaFin,
            DiasSolicitados = s.DiasSolicitados,
            DiasDisponibles = s.DiasDisponibles,
            Motivo = s.Motivo,
            Estado = s.Estado,
            CreadaPor = s.CreadaPor.NombreUsuario,
            FechaCreacion = s.FechaCreacion
        }), pagina);

        ViewBag.EstadoFiltro = estado;
        ViewBag.EmpleadoFiltro = empleadoId;
        ViewBag.Empleados = await _db.Empleados.Where(e => e.EstadoRegistro == EstadoRegistro.Activo).OrderBy(e => e.Apellidos).ToListAsync();
        return View(resultado);
    }

    public async Task<IActionResult> Crear()
    {
        ViewBag.Empleados = await _db.Empleados.Where(e => e.EstadoRegistro == EstadoRegistro.Activo).OrderBy(e => e.Apellidos).ToListAsync();
        return View(new SolicitudVacacionForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(SolicitudVacacionForm modelo)
    {
        var empleado = await _db.Empleados.Include(e => e.Vacaciones).FirstOrDefaultAsync(e => e.Id == modelo.EmpleadoId);
        if (empleado == null) return NotFound();

        if (modelo.FechaFin < modelo.FechaInicio)
            ModelState.AddModelError("", "La fecha de fin debe ser posterior al inicio.");

        var diasUsados = await _db.SolicitudesVacaciones
            .Where(v => v.EmpleadoId == empleado.Id && v.Estado == EstadoSolicitud.Aprobada)
            .SumAsync(v => v.DiasSolicitados);

        var diasPorAnio = _servicioEmpresa.ObtenerConfiguracionEntero("vacaciones.dias_por_anio", 15);
        var anios = Math.Max(0, (DateTime.Today.Year - empleado.FechaContratacion.Year));
        var diasDisponibles = Math.Max(0, anios * diasPorAnio - diasUsados);
        var diasSolicitados = (decimal)(modelo.FechaFin.Date - modelo.FechaInicio.Date).TotalDays + 1;

        if (ModelState.IsValid)
        {
            if (diasSolicitados > diasDisponibles)
            {
                TempData["Error"] = $"El empleado tiene {diasDisponibles} días disponibles y solicitó {diasSolicitados}.";
                return RedirectToAction("Crear");
            }

            _db.SolicitudesVacaciones.Add(new SolicitudVacacion
            {
                EmpleadoId = empleado.Id,
                FechaInicio = modelo.FechaInicio,
                FechaFin = modelo.FechaFin,
                DiasSolicitados = diasSolicitados,
                DiasDisponibles = diasDisponibles,
                Motivo = modelo.Motivo ?? "",
                CreadaPorId = UsuarioId
            });
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "RRHH", "Vacación", null,
                $"Solicitud de vacaciones ({diasSolicitados} días) para '{empleado.Nombres}'.");
            TempData["Exito"] = "Solicitud registrada.";
            return RedirectToAction("Index");
        }

        ViewBag.Empleados = await _db.Empleados.Where(e => e.EstadoRegistro == EstadoRegistro.Activo).OrderBy(e => e.Apellidos).ToListAsync();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("vacaciones.aprobar")]
    public async Task<IActionResult> Aprobar(int id)
        => await CambiarEstadoAsync(id, EstadoSolicitud.Aprobada, "aprobó");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("vacaciones.aprobar")]
    public async Task<IActionResult> Rechazar(int id)
        => await CambiarEstadoAsync(id, EstadoSolicitud.Rechazada, "rechazó");

    private async Task<IActionResult> CambiarEstadoAsync(int id, EstadoSolicitud estado, string verbo)
    {
        var solicitud = await _db.SolicitudesVacaciones.Include(s => s.Empleado).FirstOrDefaultAsync(s => s.Id == id);
        if (solicitud == null) return NotFound();

        if (solicitud.Estado != EstadoSolicitud.Pendiente)
        {
            TempData["Error"] = "Solo puede modificar solicitudes pendientes.";
            return RedirectToAction("Index");
        }

        solicitud.Estado = estado;
        solicitud.UsuarioApruebaId = UsuarioId;
        solicitud.FechaAprobacion = DateTime.Now;
        await _db.SaveChangesAsync();

        await Auditoria.RegistrarAsync("Acciones", "RRHH", "Vacación", solicitud.Id,
            $"{verbo} la solicitud de vacaciones de '{solicitud.Empleado.Nombres}'.");

        if (estado == EstadoSolicitud.Aprobada)
        {
            solicitud.Empleado.Estado = EstadoEmpleado.Vacaciones;
            await _db.SaveChangesAsync();
        }

        TempData["Exito"] = "Solicitud actualizada.";
        return RedirectToAction("Index");
    }
}
