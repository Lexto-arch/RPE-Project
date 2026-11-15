using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;
using RPE.Web.Servicios;

namespace RPE.Web.Controllers;

/// <summary>
/// Controlador base: expone el acceso al contexto de usuario, empresa,
/// permisos y utilidades comunes de las vistas.
/// </summary>
[Authorize]
public abstract class ControladorBase : Controller
{
    private IServicioContextoUsuario? _contextoUsuario;
    private IPermisoServicio? _permisoServicio;
    private IServicioEmpresa? _servicioEmpresa;
    private IAuditoriaServicio? _auditoriaServicio;

    protected IServicioContextoUsuario ContextoUsuario
        => _contextoUsuario ??= (IServicioContextoUsuario)HttpContext.RequestServices.GetService(typeof(IServicioContextoUsuario))!;

        protected IPermisoServicio PermisoServicio
        => _permisoServicio ??= (IPermisoServicio)HttpContext.RequestServices.GetService(typeof(IPermisoServicio))!;

        protected IServicioEmpresa ServicioEmpresa
        => _servicioEmpresa ??= (IServicioEmpresa)HttpContext.RequestServices.GetService(typeof(IServicioEmpresa))!;

        protected IAuditoriaServicio Auditoria
        => _auditoriaServicio ??= (IAuditoriaServicio)HttpContext.RequestServices.GetService(typeof(IAuditoriaServicio))!;

    protected int UsuarioId => ContextoUsuario.UsuarioId;

    protected string SimboloMoneda => ServicioEmpresa.SimboloMoneda;

    protected string IP => ContextoUsuario.IP;

    [NonAction]
    protected async Task<bool> TienePermisoAsync(params string[] claves)
        => await PermisoServicio.TieneAlgunPermisoAsync(UsuarioId, claves);

    /// <summary>Paginación estándar para listados (sin cargar miles de registros).</summary>
    [NonAction]
    protected async Task<PaginaResultado<T>> PaginarAsync<T>(IQueryable<T> fuente, int pagina, int tamano = 50, string busqueda = "") where T : class
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, 200);
        var total = await fuente.CountAsync();
        var lista = await fuente.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return new PaginaResultado<T>
        {
            Lista = lista,
            Pagina = pagina,
            TamanoPagina = tamano,
            TotalRegistros = total,
            Busqueda = busqueda
        };
    }
}