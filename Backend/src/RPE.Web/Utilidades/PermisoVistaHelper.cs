using Microsoft.AspNetCore.Mvc.Rendering;
using RPE.Web.Seguridad;

namespace RPE.Web.Utilidades;

/// <summary>
/// Extensión para comprobar permisos directamente desde las vistas,
/// sin exponer servicios en cada página.
/// </summary>
public static class PermisoVistaHelper
{
    public static async Task<bool> PuedeAsync(this IHtmlHelper html, params string[] claves)
    {
        var servicios = html.ViewContext.HttpContext.RequestServices;
        var permiso = (IPermisoServicio)servicios.GetService(typeof(IPermisoServicio))!;
        var contexto = (IServicioContextoUsuario)servicios.GetService(typeof(IServicioContextoUsuario))!;
        return await permiso.TieneAlgunPermisoAsync(contexto.UsuarioId, claves);
    }
}