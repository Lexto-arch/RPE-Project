using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Seguridad;

namespace RPE.Web.Servicios;

public interface IServicioNotificaciones
{
    Task CrearAsync(string titulo, string mensaje, TipoNotificacion tipo, string enlace = "", int? usuarioId = null);
    Task<List<Notificacion>> ObtenerAsync(int usuarioId, bool soloNoLeidas = false, int limite = 20);
    Task<int> ContarNoLeidasAsync(int usuarioId);
    Task MarcarLeidaAsync(int notificacionId, int usuarioId);
    Task MarcarTodasLeidasAsync(int usuarioId);
    Task<Notificacion?> ObtenerPorIdAsync(int id);
}

public class ServicioNotificaciones : IServicioNotificaciones
{
    private readonly RpeContext _db;
    private readonly IServicioContextoUsuario _contexto;

    public ServicioNotificaciones(RpeContext db, IServicioContextoUsuario contexto)
    {
        _db = db;
        _contexto = contexto;
    }

    public async Task CrearAsync(string titulo, string mensaje, TipoNotificacion tipo, string enlace = "", int? usuarioId = null)
    {
        _db.Notificaciones.Add(new Notificacion
        {
            Titulo = titulo,
            Mensaje = mensaje,
            Tipo = tipo,
            Enlace = enlace,
            UsuarioId = usuarioId
        });
        await _db.SaveChangesAsync();
    }

    public async Task<List<Notificacion>> ObtenerAsync(int usuarioId, bool soloNoLeidas = false, int limite = 20)
    {
        var consulta = _db.Notificaciones
            .Where(n => n.UsuarioId == null || n.UsuarioId == usuarioId);

        if (soloNoLeidas)
        {
            consulta = consulta.Where(n => !n.Leida);
        }

        return await consulta
            .OrderByDescending(n => n.FechaCreacion)
            .Take(limite)
            .ToListAsync();
    }

    public async Task<int> ContarNoLeidasAsync(int usuarioId)
        => await _db.Notificaciones
            .Where(n => (n.UsuarioId == null || n.UsuarioId == usuarioId) && !n.Leida)
            .CountAsync();

    public async Task MarcarLeidaAsync(int notificacionId, int usuarioId)
    {
        var notificacion = await _db.Notificaciones.FindAsync(notificacionId);
        if (notificacion != null && (notificacion.UsuarioId == null || notificacion.UsuarioId == usuarioId))
        {
            notificacion.Leida = true;
            await _db.SaveChangesAsync();
        }
    }

    public async Task MarcarTodasLeidasAsync(int usuarioId)
    {
        var noLeidas = await _db.Notificaciones
            .Where(n => (n.UsuarioId == null || n.UsuarioId == usuarioId) && !n.Leida)
            .ToListAsync();

        foreach (var notificacion in noLeidas)
        {
            notificacion.Leida = true;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<Notificacion?> ObtenerPorIdAsync(int id) => await _db.Notificaciones.FindAsync(id);
}