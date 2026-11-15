using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("horarios.ver")]
public class HorariosController : ControladorBase
{
    private readonly RpeContext _db;

    public HorariosController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Horarios.Include(h => h.Empleados).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(h => h.Nombre.Contains(busqueda.Trim()));
        consulta = consulta.OrderBy(h => h.Nombre);

        var resultado = await PaginarAsync(consulta.Select(h => new HorarioVista
        {
            Id = h.Id,
            Nombre = h.Nombre,
            Descripcion = h.Descripcion,
            EmpleadosAsignados = h.Empleados.Count,
            Activo = h.Estado == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");

        return View(resultado);
    }

    [PermisoRequerido("horarios.editar")]
    public IActionResult Crear() => View("Form", new HorarioForm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("horarios.editar")]
    public async Task<IActionResult> Crear(HorarioForm modelo)
    {
        if (await _db.Horarios.AnyAsync(h => h.Nombre == modelo.Nombre.Trim()))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un horario con ese nombre.");

        if (ModelState.IsValid)
        {
            var horario = new Horario { Nombre = modelo.Nombre.Trim(), Descripcion = modelo.Descripcion };
            AplicarDias(horario, modelo);
            _db.Horarios.Add(horario);
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Horario creado.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [PermisoRequerido("horarios.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var h = await _db.Horarios.FindAsync(id);
        if (h == null) return NotFound();

        var modelo = new HorarioForm { Id = h.Id, Nombre = h.Nombre, Descripcion = h.Descripcion };
        DiasDesde(h, modelo);
        return View("Form", modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("horarios.editar")]
    public async Task<IActionResult> Editar(HorarioForm modelo)
    {
        var h = await _db.Horarios.FindAsync(modelo.Id);
        if (h == null) return NotFound();

        if (await _db.Horarios.AnyAsync(x => x.Nombre == modelo.Nombre.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un horario con ese nombre.");

        if (ModelState.IsValid)
        {
            h.Nombre = modelo.Nombre.Trim();
            h.Descripcion = modelo.Descripcion;
            AplicarDias(h, modelo);
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Horario actualizado.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("horarios.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var h = await _db.Horarios.FindAsync(id);
        if (h == null) return NotFound();
        h.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }

    private static void AplicarDias(Horario h, HorarioForm m)
    {
        h.LunesEntrada = m.LunesEntrada; h.LunesSalida = m.LunesSalida;
        h.MartesEntrada = m.MartesEntrada; h.MartesSalida = m.MartesSalida;
        h.MiercolesEntrada = m.MiercolesEntrada; h.MiercolesSalida = m.MiercolesSalida;
        h.JuevesEntrada = m.JuevesEntrada; h.JuevesSalida = m.JuevesSalida;
        h.ViernesEntrada = m.ViernesEntrada; h.ViernesSalida = m.ViernesSalida;
        h.SabadoEntrada = m.SabadoEntrada; h.SabadoSalida = m.SabadoSalida;
        h.DomingoEntrada = m.DomingoEntrada; h.DomingoSalida = m.DomingoSalida;
    }

    private static void DiasDesde(Horario h, HorarioForm m)
    {
        m.LunesEntrada = h.LunesEntrada; m.LunesSalida = h.LunesSalida;
        m.MartesEntrada = h.MartesEntrada; m.MartesSalida = h.MartesSalida;
        m.MiercolesEntrada = h.MiercolesEntrada; m.MiercolesSalida = h.MiercolesSalida;
        m.JuevesEntrada = h.JuevesEntrada; m.JuevesSalida = h.JuevesSalida;
        m.ViernesEntrada = h.ViernesEntrada; m.ViernesSalida = h.ViernesSalida;
        m.SabadoEntrada = h.SabadoEntrada; m.SabadoSalida = h.SabadoSalida;
        m.DomingoEntrada = h.DomingoEntrada; m.DomingoSalida = h.DomingoSalida;
    }
}

public class HorarioForm
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";

    public TimeSpan? LunesEntrada { get; set; } public TimeSpan? LunesSalida { get; set; }
    public TimeSpan? MartesEntrada { get; set; } public TimeSpan? MartesSalida { get; set; }
    public TimeSpan? MiercolesEntrada { get; set; } public TimeSpan? MiercolesSalida { get; set; }
    public TimeSpan? JuevesEntrada { get; set; } public TimeSpan? JuevesSalida { get; set; }
    public TimeSpan? ViernesEntrada { get; set; } public TimeSpan? ViernesSalida { get; set; }
    public TimeSpan? SabadoEntrada { get; set; } public TimeSpan? SabadoSalida { get; set; }
    public TimeSpan? DomingoEntrada { get; set; } public TimeSpan? DomingoSalida { get; set; }
}
