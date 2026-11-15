using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Seguridad;

namespace RPE.Web.Servicios;

/// <summary>
/// Registro de operaciones críticas en la tabla de auditoría.
/// </summary>
public interface IAuditoriaServicio
{
    Task RegistrarAsync(string accion, string modulo, string entidad, int? registroId, string detalle,
        string valorAnterior = "", string valorNuevo = "");
}

public class AuditoriaServicio : IAuditoriaServicio
{
    private readonly RpeContext _db;
    private readonly IServicioContextoUsuario _contexto;

    public AuditoriaServicio(RpeContext db, IServicioContextoUsuario contexto)
    {
        _db = db;
        _contexto = contexto;
    }

    public async Task RegistrarAsync(string accion, string modulo, string entidad, int? registroId, string detalle,
        string valorAnterior = "", string valorNuevo = "")
    {
        _db.Auditorias.Add(new Auditoria
        {
            UsuarioId = _contexto.UsuarioId > 0 ? _contexto.UsuarioId : null,
            NombreUsuario = _contexto.NombreUsuario,
            Accion = accion,
            Modulo = modulo,
            Entidad = entidad,
            RegistroId = registroId,
            Detalle = detalle,
            ValorAnterior = valorAnterior,
            ValorNuevo = valorNuevo,
            IP = _contexto.IP,
            Fecha = DateTime.Now
        });

        await _db.SaveChangesAsync();
    }
}

/// <summary>
/// Registro interno de errores técnicos. Los errores nunca se muestran
/// directamente al usuario final (requisito de manejo de errores).
/// </summary>
public interface IRegistroErrores
{
    Task RegistrarAsync(Exception ex, string origen);
}

public class RegistroErrores : IRegistroErrores
{
    private readonly RpeContext _db;
    private readonly IServicioContextoUsuario _contexto;

    public RegistroErrores(RpeContext db, IServicioContextoUsuario contexto)
    {
        _db = db;
        _contexto = contexto;
    }

    public async Task RegistrarAsync(Exception ex, string origen)
    {
        _db.LogErrores.Add(new LogError
        {
            Mensaje = ex.Message,
            Excepcion = ex.GetType().FullName ?? "Desconocida",
            Origen = origen,
            Traza = ex.StackTrace ?? string.Empty,
            UsuarioId = _contexto.UsuarioId > 0 ? _contexto.UsuarioId : null,
            IP = _contexto.IP,
            Fecha = DateTime.Now
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            // Si la base de datos falla, no podemos registrar; se descarta para no romper la respuesta.
        }
    }
}