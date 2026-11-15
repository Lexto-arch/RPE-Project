using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using RPE.Web.Datos;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("auditoria.ver")]
public class AuditoriaController : ControladorBase
{
    private readonly RpeContext _db;

    public AuditoriaController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? modulo, int? usuarioId, DateTime? desde, DateTime? hasta, int pagina = 1)
    {
        var consulta = _db.Auditorias.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(modulo)) consulta = consulta.Where(a => a.Modulo.Contains(modulo.Trim()));
        if (usuarioId.HasValue) consulta = consulta.Where(a => a.UsuarioId == usuarioId);
        if (desde.HasValue) consulta = consulta.Where(a => a.Fecha >= desde.Value.Date);
        if (hasta.HasValue) consulta = consulta.Where(a => a.Fecha < hasta.Value.Date.AddDays(1));

        var resultado = await PaginarAsync(consulta.OrderByDescending(a => a.Fecha).Select(a => new AuditoriaVista
        {
            Id = a.Id, Fecha = a.Fecha.ToString("dd/MM/yyyy HH:mm"), Usuario = a.NombreUsuario,
            Accion = a.Accion, Modulo = a.Modulo, Entidad = a.Entidad, RegistroId = a.RegistroId,
            Detalle = a.Detalle, IP = a.IP
        }), pagina);

        ViewBag.ModuloFiltro = modulo;
        ViewBag.UsuarioFiltro = usuarioId;
        ViewBag.DesdeFiltro = desde;
        ViewBag.HastaFiltro = hasta;
        ViewBag.Usuarios = await _db.Usuarios.Where(u => u.Estado == Modelos.Enumerados.EstadoUsuario.Activo).OrderBy(u => u.NombreUsuario).ToListAsync();
        ViewBag.Modulos = await _db.Auditorias.Select(a => a.Modulo).Distinct().OrderBy(m => m).ToListAsync();
        return View(resultado);
    }

    [PermisoRequerido("auditoria.exportar")]
    public async Task<IActionResult> Excel(string? modulo, int? usuarioId, DateTime? desde, DateTime? hasta)
    {
        var consulta = _db.Auditorias.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(modulo)) consulta = consulta.Where(a => a.Modulo.Contains(modulo.Trim()));
        if (usuarioId.HasValue) consulta = consulta.Where(a => a.UsuarioId == usuarioId);
        if (desde.HasValue) consulta = consulta.Where(a => a.Fecha >= desde.Value.Date);
        if (hasta.HasValue) consulta = consulta.Where(a => a.Fecha < hasta.Value.Date.AddDays(1));
        var registros = await consulta.OrderByDescending(a => a.Fecha).Take(5000).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Auditoría");
        var cab = new[] { "Fecha", "Usuario", "Modulo", "Entidad", "Registro", "Acción", "Detalle", "IP" };
        for (int i = 0; i < cab.Length; i++) ws.Cell(1, i + 1).Value = cab[i];
        ws.Range(1, 1, 1, cab.Length).Style.Font.Bold = true;
        int r = 2;
        foreach (var a in registros)
        {
            ws.Cell(r, 1).Value = a.Fecha.ToString("dd/MM/yyyy HH:mm");
            ws.Cell(r, 2).Value = a.NombreUsuario;
            ws.Cell(r, 3).Value = a.Modulo;
            ws.Cell(r, 4).Value = a.Entidad;
            ws.Cell(r, 5).Value = a.RegistroId?.ToString() ?? "";
            ws.Cell(r, 6).Value = a.Accion;
            ws.Cell(r, 7).Value = a.Detalle;
            ws.Cell(r, 8).Value = a.IP;
            r++;
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Auditoria_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }
}
