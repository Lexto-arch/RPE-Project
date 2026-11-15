using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("asistencia.ver")]
public class AsistenciaController : ControladorBase
{
    private readonly RpeContext _db;

    public AsistenciaController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(DateOnly? fecha, int? departamentoId, int pagina = 1)
    {
        var dia = fecha ?? DateOnly.FromDateTime(DateTime.Today);

        var consulta = _db.Asistencias
            .Include(a => a.Empleado).ThenInclude(e => e.Departamento)
            .Where(a => a.Fecha == dia)
            .AsNoTracking();

        if (departamentoId.HasValue)
            consulta = consulta.Where(a => a.Empleado.DepartamentoId == departamentoId);

        consulta = consulta
            .OrderBy(a => a.Empleado.Apellidos).ThenBy(a => a.Empleado.Nombres)
            .ThenBy(a => a.Entrada);

        var registros = await PaginarAsync(consulta.Select(a => new AsistenciaVista
        {
            Id = a.Id,
            EmpleadoId = a.EmpleadoId,
            Empleado = a.Empleado.Nombres + " " + a.Empleado.Apellidos,
            Departamento = a.Empleado.Departamento.Nombre,
            Entrada = a.Entrada,
            Salida = a.Salida,
            EntradaAlmuerzo = a.EntradaAlmuerzo,
            SalidaAlmuerzo = a.SalidaAlmuerzo,
            HorasTrabajadas = a.HorasTrabajadas,
            HorasExtras = a.HorasExtras,
            MinutosRetraso = a.MinutosRetraso,
            Metodo = a.Metodo
        }), pagina);

        var empleados = await _db.Empleados
            .Include(e => e.Horario).Include(e => e.Departamento)
            .Where(e => e.Estado == EstadoEmpleado.Activo && e.EstadoRegistro == EstadoRegistro.Activo &&
                        !_db.Asistencias.Any(a => a.EmpleadoId == e.Id && a.Fecha == dia))
            .OrderBy(e => e.Apellidos).ThenBy(e => e.Nombres)
            .ToListAsync();

        ViewBag.Dia = dia;
        ViewBag.Empleados = empleados;
        ViewBag.DepartamentoFiltro = departamentoId;
        ViewBag.Departamentos = await _db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        return View(registros);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("asistencia.edit")]
    public async Task<IActionResult> RegistrarMarca(int empleadoId, string tipo, DateOnly? fecha)
    {
        var dia = fecha ?? DateOnly.FromDateTime(DateTime.Today);
        var empleado = await _db.Empleados.Include(e => e.Horario).FirstOrDefaultAsync(e => e.Id == empleadoId);
        if (empleado == null) return NotFound();

        var asistencia = await _db.Asistencias.FirstOrDefaultAsync(a => a.EmpleadoId == empleadoId && a.Fecha == dia);
        if (asistencia == null)
        {
            asistencia = new Asistencia { EmpleadoId = empleadoId, Fecha = dia };
            _db.Asistencias.Add(asistencia);
        }

        var ahora = DateTime.Now;
        switch (tipo)
        {
            case "entrada" when asistencia.Entrada == null:
                asistencia.Entrada = ahora;
                asistencia.MinutosRetraso = CalcularRetraso(empleado, asistencia.Entrada.Value);
                break;
            case "salida" when asistencia.Salida == null:
                asistencia.Salida = ahora;
                break;
            case "entrada_almuerzo" when asistencia.EntradaAlmuerzo == null:
                asistencia.EntradaAlmuerzo = ahora;
                break;
            case "salida_almuerzo" when asistencia.SalidaAlmuerzo == null:
                asistencia.SalidaAlmuerzo = ahora;
                break;
            default:
                TempData["Error"] = "Marcaje no válido para hoy.";
                return RedirectToAction("Index", new { fecha = dia });
        }

        asistencia.Metodo = "Usuario";
        asistencia.MarcadoPorId = UsuarioId;
        CalcularHoras(asistencia);
        await _db.SaveChangesAsync();

        TempData["Exito"] = $"Marcaje de {tipo} registrado para {empleado.Nombres} {empleado.Apellidos}.";
        return RedirectToAction("Index", new { fecha = dia, departamentoId = ViewBag.DepartamentoFiltro });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarPin(string pin)
    {
        if (string.IsNullOrWhiteSpace(pin))
        {
            TempData["Error"] = "Ingrese su PIN.";
            return RedirectToAction("Index");
        }

        var coincidencias = await _db.PinesEmpleados
            .Include(p => p.Empleado)
            .Where(p => p.Activo)
            .ToListAsync();

        var pinValido = coincidencias.FirstOrDefault(p => p.Pin == pin.Trim());

        if (pinValido == null)
        {
            TempData["Error"] = "PIN inválido.";
            return RedirectToAction("Index");
        }

        var empleado = pinValido.Empleado;
        var dia = DateOnly.FromDateTime(DateTime.Today);
        var asistencia = await _db.Asistencias.FirstOrDefaultAsync(a => a.EmpleadoId == empleado.Id && a.Fecha == dia);

        if (asistencia == null)
        {
            asistencia = new Asistencia { EmpleadoId = empleado.Id, Fecha = dia, Entrada = DateTime.Now, Metodo = "PIN" };
            asistencia.MinutosRetraso = CalcularRetraso(empleado, asistencia.Entrada!.Value);
            _db.Asistencias.Add(asistencia);
            await _db.SaveChangesAsync();
            TempData["Exito"] = $"Bienvenido {empleado.Nombres} {empleado.Apellidos}. Entrada registrada.";
        }
        else if (asistencia.Salida == null)
        {
            asistencia.Salida = DateTime.Now;
            asistencia.Metodo = "PIN";
            CalcularHoras(asistencia);
            await _db.SaveChangesAsync();
            TempData["Exito"] = $"Hasta luego {empleado.Nombres}. Salida registrada.";
        }
        else
        {
            TempData["Error"] = "Ya registró salida hoy.";
        }

        return RedirectToAction("Index");
    }

    private static int CalcularRetraso(Empleado empleado, DateTime entrada)
    {
        if (empleado.Horario == null) return 0;

        TimeSpan entradaEsperada;
        switch (entrada.DayOfWeek)
        {
            case DayOfWeek.Monday: entradaEsperada = empleado.Horario.LunesEntrada ?? TimeSpan.Zero; break;
            case DayOfWeek.Tuesday: entradaEsperada = empleado.Horario.MartesEntrada ?? TimeSpan.Zero; break;
            case DayOfWeek.Wednesday: entradaEsperada = empleado.Horario.MiercolesEntrada ?? TimeSpan.Zero; break;
            case DayOfWeek.Thursday: entradaEsperada = empleado.Horario.JuevesEntrada ?? TimeSpan.Zero; break;
            case DayOfWeek.Friday: entradaEsperada = empleado.Horario.ViernesEntrada ?? TimeSpan.Zero; break;
            case DayOfWeek.Saturday: entradaEsperada = empleado.Horario.SabadoEntrada ?? TimeSpan.Zero; break;
            default: entradaEsperada = empleado.Horario.DomingoEntrada ?? TimeSpan.Zero; break;
        }

        var diferencia = entrada.TimeOfDay - entradaEsperada;
        return diferencia > TimeSpan.FromMinutes(10) ? (int)diferencia.TotalMinutes : 0;
    }

    private static void CalcularHoras(Asistencia a)
    {
        if (a.Entrada != null && a.Salida != null)
        {
            var total = a.Salida.Value - a.Entrada.Value;
            if (a.EntradaAlmuerzo != null && a.SalidaAlmuerzo != null)
                total -= a.SalidaAlmuerzo.Value - a.EntradaAlmuerzo.Value;
            a.HorasTrabajadas = Math.Round(Math.Max(0, (decimal)total.TotalHours), 2);
        }
    }

    [PermisoRequerido("asistencia.ver")]
    public async Task<IActionResult> Resumen(DateOnly? desde, DateOnly? hasta)
    {
        var desdeDia = desde ?? DateOnly.FromDateTime(DateTime.Today.AddDays(-30));
        var hastaDia = hasta ?? DateOnly.FromDateTime(DateTime.Today);

        ViewBag.Desde = desdeDia;
        ViewBag.Hasta = hastaDia;

        var resumen = await _db.Asistencias
            .Include(a => a.Empleado)
            .Where(a => a.Fecha >= desdeDia && a.Fecha <= hastaDia)
            .GroupBy(a => new { a.EmpleadoId, a.Empleado.Nombres, a.Empleado.Apellidos })
            .Select(g => new ResumenAsistencia
            {
                Empleado = g.Key.Nombres + " " + g.Key.Apellidos,
                Horas = Math.Round(g.Sum(a => a.HorasTrabajadas), 2),
                Extras = Math.Round(g.Sum(a => a.HorasExtras), 2),
                Dias = g.Count(),
                RetrasosTotalMin = g.Sum(a => a.MinutosRetraso)
            })
            .OrderByDescending(x => x.Horas)
            .ToListAsync();

        return View(resumen);
    }
}
