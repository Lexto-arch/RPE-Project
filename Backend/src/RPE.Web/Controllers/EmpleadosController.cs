using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("empleados.ver")]
public class EmpleadosController : ControladorBase
{
    private readonly RpeContext _db;

    public EmpleadosController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int? departamentoId, int? estado, int pagina = 1)
    {
        var consulta = _db.Empleados
            .Include(e => e.Departamento).Include(e => e.Puesto).Include(e => e.Supervisor)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var texto = busqueda.Trim();
            consulta = consulta.Where(e => e.Nombres.Contains(texto) || e.Apellidos.Contains(texto) ||
                                           e.Codigo.Contains(texto) || e.Dui.Contains(texto));
        }

        if (departamentoId.HasValue)
            consulta = consulta.Where(e => e.DepartamentoId == departamentoId);
        if (estado.HasValue && estado.Value > 0)
            consulta = consulta.Where(e => (int)e.Estado == estado.Value);

        consulta = consulta.OrderBy(e => e.Apellidos).ThenBy(e => e.Nombres);

        var resultado = await PaginarAsync(consulta.Select(e => new EmpleadoVista
        {
            Id = e.Id,
            Codigo = e.Codigo,
            NombreCompleto = e.Nombres + " " + e.Apellidos,
            Dui = e.Dui,
            Departamento = e.Departamento.Nombre,
            Puesto = e.Puesto.Nombre,
            Telefono = e.Telefono,
            Correo = e.Correo,
            FechaContratacion = e.FechaContratacion,
            SalarioBase = e.SalarioBase,
            Estado = e.Estado,
            Supervisor = e.Supervisor != null ? e.Supervisor.Nombres + " " + e.Supervisor.Apellidos : null
        }), pagina, busqueda: busqueda ?? "");

        await CargarFiltrosAsync(departamentoId, estado);
        return View(resultado);
    }

    [PermisoRequerido("empleados.crear")]
    public async Task<IActionResult> Crear()
    {
        await CargarListasAsync();
        return View("Form", new EmpleadoForm { FechaContratacion = DateTime.Today, Estado = EstadoEmpleado.Activo });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("empleados.crear")]
    public async Task<IActionResult> Crear(EmpleadoForm modelo)
    {
        if (await _db.Empleados.AnyAsync(e => e.Codigo == modelo.Codigo.Trim()))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ese código ya está en uso.");

        if (ModelState.IsValid)
        {
            var empleado = Mapear(new Empleado(), modelo);
            _db.Empleados.Add(empleado);
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "RRHH", "Empleado", empleado.Id,
                $"Registró al empleado '{empleado.Nombres} {empleado.Apellidos}'.");
            TempData["Exito"] = "Empleado registrado.";
            return RedirectToAction("Detalle", new { id = empleado.Id });
        }

        await CargarListasAsync();
        return View("Form", modelo);
    }

    [PermisoRequerido("empleados.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var e = await _db.Empleados.FindAsync(id);
        if (e == null) return NotFound();

        await CargarListasAsync();
        return View("Form", new EmpleadoForm
        {
            Id = e.Id,
            Codigo = e.Codigo,
            Dui = e.Dui,
            Nombres = e.Nombres,
            Apellidos = e.Apellidos,
            FechaNacimiento = e.FechaNacimiento,
            Genero = e.Genero,
            EstadoCivil = e.EstadoCivil,
            Telefono = e.Telefono,
            Correo = e.Correo,
            Direccion = e.Direccion,
            ContactoEmergenciaNombre = e.ContactoEmergenciaNombre,
            ContactoEmergenciaTelefono = e.ContactoEmergenciaTelefono,
            DepartamentoId = e.DepartamentoId,
            PuestoId = e.PuestoId,
            FechaContratacion = e.FechaContratacion,
            TipoContrato = e.TipoContrato,
            Jornada = e.Jornada,
            SalarioBase = e.SalarioBase,
            SupervisorId = e.SupervisorId,
            UsuarioId = e.UsuarioId,
            HorarioId = e.HorarioId,
            Estado = e.Estado
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("empleados.editar")]
    public async Task<IActionResult> Editar(EmpleadoForm modelo)
    {
        var e = await _db.Empleados.FindAsync(modelo.Id);
        if (e == null) return NotFound();

        if (await _db.Empleados.AnyAsync(x => x.Codigo == modelo.Codigo.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ese código ya está en uso.");

        if (ModelState.IsValid)
        {
            Mapear(e, modelo);
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "RRHH", "Empleado", e.Id,
                $"Editó al empleado '{e.Nombres} {e.Apellidos}'.");
            TempData["Exito"] = "Empleado actualizado.";
            return RedirectToAction("Detalle", new { id = e.Id });
        }

        await CargarListasAsync();
        return View("Form", modelo);
    }

    [PermisoRequerido("empleados.editar")]
    public async Task<IActionResult> CambiarEstado(int id, EstadoEmpleado estado)
    {
        var e = await _db.Empleados.FindAsync(id);
        if (e == null) return NotFound();
        e.Estado = estado;
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "RRHH", "Empleado", e.Id, $"Cambió el estado del empleado '{e.Nombres}' a {estado}.");
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Detalle", new { id });
    }

    [PermisoRequerido("empleados.ver")]
    public async Task<IActionResult> Detalle(int id)
    {
        var empleado = await _db.Empleados
            .Include(e => e.Departamento).Include(e => e.Puesto).Include(e => e.Supervisor)
            .Include(e => e.Usuario).Include(e => e.Horario)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (empleado == null) return NotFound();

        ViewBag.CambiosSalariales = await _db.CambiosSalariales.Where(c => c.EmpleadoId == id).OrderByDescending(c => c.Fecha).ToListAsync();
        ViewBag.CambiosPuesto = await _db.CambiosPuesto
            .Include(c => c.PuestoAnterior).Include(c => c.PuestoNuevo)
            .Include(c => c.DepartamentoAnterior).Include(c => c.DepartamentoNuevo)
            .Where(c => c.EmpleadoId == id).OrderByDescending(c => c.Fecha).ToListAsync();
        ViewBag.Vacaciones = await _db.SolicitudesVacaciones.Where(v => v.EmpleadoId == id).OrderByDescending(v => v.FechaCreacion).ToListAsync();

        ViewBag.SalarioActual = empleado.SalarioBase;
        return View(empleado);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("empleados.editar")]
    public async Task<IActionResult> RegistrarCambioSalarial(EmpleadoForm modelo)
    {
        var e = await _db.Empleados.FindAsync(modelo.Id);
        if (e == null) return NotFound();

        if (modelo.SalarioBase <= 0)
        {
            TempData["Error"] = "El salario debe ser mayor que cero.";
            return RedirectToAction("Detalle", new { id = modelo.Id });
        }

        var cambio = new CambioSalarial
        {
            EmpleadoId = e.Id,
            SalarioAnterior = e.SalarioBase,
            SalarioNuevo = modelo.SalarioBase,
            Fecha = DateTime.Today,
            Motivo = modelo.MotivoCambioSalarial ?? "",
            UsuarioId = UsuarioId
        };

        e.SalarioBase = modelo.SalarioBase;
        _db.CambiosSalariales.Add(cambio);
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "RRHH", "CambioSalarial", cambio.Id,
            $"Cambio salarial de '{e.Nombres}': {cambio.SalarioAnterior.ToString("N2")} -> {cambio.SalarioNuevo.ToString("N2")}.");
        TempData["Exito"] = "Cambio salarial registrado.";
        return RedirectToAction("Detalle", new { id = e.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("empleados.editar")]
    public async Task<IActionResult> RegistrarCambioPuesto(CambioPuestoForm modelo)
    {
        var e = await _db.Empleados.FindAsync(modelo.EmpleadoId);
        if (e == null) return NotFound();

        var cambio = new CambioPuesto
        {
            EmpleadoId = e.Id,
            PuestoAnteriorId = e.PuestoId,
            DepartamentoAnteriorId = e.DepartamentoId,
            PuestoNuevoId = modelo.PuestoNuevoId > 0 ? modelo.PuestoNuevoId : null,
            DepartamentoNuevoId = modelo.DepartamentoNuevoId > 0 ? modelo.DepartamentoNuevoId : null,
            Fecha = DateTime.Today,
            Motivo = modelo.Motivo ?? "",
            UsuarioId = UsuarioId
        };

        if (modelo.PuestoNuevoId > 0) e.PuestoId = modelo.PuestoNuevoId;
        if (modelo.DepartamentoNuevoId > 0) e.DepartamentoId = modelo.DepartamentoNuevoId;

        _db.CambiosPuesto.Add(cambio);
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "RRHH", "CambioPuesto", cambio.Id, $"Cambio de puesto para '{e.Nombres}'.");
        TempData["Exito"] = "Cambio de puesto registrado.";
        return RedirectToAction("Detalle", new { id = e.Id });
    }

    private Empleado Mapear(Empleado e, EmpleadoForm m)
    {
        e.Codigo = m.Codigo.Trim().ToUpper();
        e.Dui = m.Dui ?? "";
        e.Nombres = m.Nombres.Trim();
        e.Apellidos = m.Apellidos.Trim();
        e.FechaNacimiento = m.FechaNacimiento;
        e.Genero = m.Genero ?? "";
        e.EstadoCivil = m.EstadoCivil ?? "";
        e.Telefono = m.Telefono ?? "";
        e.Correo = m.Correo ?? "";
        e.Direccion = m.Direccion ?? "";
        e.ContactoEmergenciaNombre = m.ContactoEmergenciaNombre ?? "";
        e.ContactoEmergenciaTelefono = m.ContactoEmergenciaTelefono ?? "";
        e.DepartamentoId = m.DepartamentoId;
        e.PuestoId = m.PuestoId;
        e.FechaContratacion = m.FechaContratacion;
        e.TipoContrato = m.TipoContrato;
        e.Jornada = m.Jornada;
        e.SalarioBase = m.SalarioBase;
        e.SupervisorId = m.SupervisorId > 0 ? m.SupervisorId : null;
        e.UsuarioId = m.UsuarioId > 0 ? m.UsuarioId : null;
        e.HorarioId = m.HorarioId > 0 ? m.HorarioId : null;
        e.Estado = m.Estado;
        return e;
    }

    private async Task CargarListasAsync()
    {
        ViewBag.Departamentos = await _db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        ViewBag.Puestos = await _db.Puestos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        ViewBag.Supervisores = await _db.Empleados.Where(em => em.EstadoRegistro == EstadoRegistro.Activo && em.Estado == EstadoEmpleado.Activo).OrderBy(em => em.Nombres).ToListAsync();
        ViewBag.Usuarios = await _db.Usuarios.Where(u => u.Estado == EstadoUsuario.Activo).OrderBy(u => u.Nombres).ToListAsync();
        ViewBag.Horarios = await _db.Horarios.Where(h => h.Estado == EstadoRegistro.Activo).OrderBy(h => h.Nombre).ToListAsync();
    }

    private async Task CargarFiltrosAsync(int? departamentoId, int? estado)
    {
        ViewBag.Departamentos = await _db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        ViewBag.DepartamentoFiltro = departamentoId;
        ViewBag.EstadoFiltro = estado;
    }
}
