using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;

namespace RPE.Web.Seguridad;

/// <summary>
/// Comprueba que el usuario autenticado tenga al menos uno de los permisos indicados.
/// El Superadministrador siempre tiene acceso.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class PermisoRequeridoAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string[] _permisos;

    public PermisoRequeridoAttribute(params string[] permisos)
    {
        _permisos = permisos;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        var usuario = (IPermisoServicio?)contexto.HttpContext.RequestServices.GetService(typeof(IPermisoServicio))
                      ?? throw new InvalidOperationException("Servicio de permisos no configurado.");

        var contextoUsuario = (IServicioContextoUsuario)contexto.HttpContext.RequestServices.GetService(typeof(IServicioContextoUsuario))!;

        var usuarioId = contextoUsuario.UsuarioId;
        if (usuarioId <= 0)
        {
            contexto.Result = new RedirectToActionResult("IniciarSesion", "Cuenta", null);
            return;
        }

        if (await usuario.EsSuperadministradorAsync(usuarioId))
        {
            return;
        }

        var permite = await usuario.TieneAlgunPermisoAsync(usuarioId, _permisos);
        if (!permite)
        {
            if (contexto.HttpContext.Request.Path.StartsWithSegments("/api"))
            {
                contexto.Result = new JsonResult(new { mensaje = "No tiene permisos para realizar esta operación." })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
            else
            {
                contexto.Result = new RedirectToActionResult("SinPermiso", "Cuenta", null);
            }
        }
    }
}

/// <summary>Servicio que consulta y cachea los permisos de los usuarios.</summary>
public interface IPermisoServicio
{
    Task<bool> TieneAlgunPermisoAsync(int usuarioId, IEnumerable<string> claves);
    Task<bool> TienePermisoAsync(int usuarioId, string clave);
    Task<bool> EsSuperadministradorAsync(int usuarioId);
    Task<List<string>> PermisosDeAsync(int usuarioId);
    void LimpiarCache(int usuarioId);
}

public class PermisoServicio : IPermisoServicio
{
    private readonly Datos.RpeContext _db;
    private readonly IMemoryCache _cache;
    private static readonly TimeSpan DuracionCache = TimeSpan.FromMinutes(1);

    public PermisoServicio(Datos.RpeContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public Task<bool> EsSuperadministradorAsync(int usuarioId)
    {
        var usuario = CacheUsuario(usuarioId);
        return Task.FromResult(usuario?.EsSuperadministrador ?? false);
    }

    private Usuario? CacheUsuario(int usuarioId)
    {
        return _cache.GetOrCreate($"usuario:{usuarioId}", entrada =>
        {
            entrada.SetAbsoluteExpiration(DuracionCache);
            return _db.Usuarios.Include(u => u.PermisosAdicionales).FirstOrDefault(u => u.Id == usuarioId);
        });
    }

    public Task<bool> TieneAlgunPermisoAsync(int usuarioId, IEnumerable<string> claves)
    {
        var lista = claves.ToArray();
        if (lista.Length == 0)
        {
            return Task.FromResult(true);
        }

        var permisos = PermisosDe(usuarioId);
        return Task.FromResult(permisos.Intersect(lista).Any());
    }

    public Task<bool> TienePermisoAsync(int usuarioId, string clave)
        => TieneAlgunPermisoAsync(usuarioId, new[] { clave });

    public Task<List<string>> PermisosDeAsync(int usuarioId)
        => Task.FromResult(PermisosDe(usuarioId));

    public void LimpiarCache(int usuarioId)
    {
        _cache.Remove($"usuario:{usuarioId}");
        _cache.Remove($"permisos:{usuarioId}");
    }

    private List<string> PermisosDe(int usuarioId)
    {
        return _cache.GetOrCreate($"permisos:{usuarioId}", entrada =>
        {
            entrada.SetAbsoluteExpiration(DuracionCache);
            var usuario = _db.Usuarios.FirstOrDefault(u => u.Id == usuarioId);
            if (usuario == null)
            {
                return new List<string>();
            }

            // Usuarios desactivados o bloqueados pierden los permisos activos.
            if (usuario.Estado != Modelos.Enumerados.EstadoUsuario.Activo ||
                usuario.EstadoRegistro != Modelos.Enumerados.EstadoRegistro.Activo)
            {
                return new List<string>();
            }

            var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (usuario.RolId.HasValue)
            {
                var rol = _db.Roles.First(r => r.Id == usuario.RolId.Value);
                foreach (var rp in _db.RolesPermisos.Include(x => x.Permiso).Where(x => x.RolId == rol.Id))
                {
                    claves.Add(rp.Permiso.Clave);
                }
            }

            foreach (var up in _db.UsuariosPermisos.Include(up => up.Permiso).Where(up => up.UsuarioId == usuarioId))
            {
                claves.Add(up.Permiso.Clave);
            }

            return claves.ToList();
        });
    }
}