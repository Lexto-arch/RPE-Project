using Microsoft.AspNetCore.Mvc;
using RPE.Web.Seguridad;

namespace RPE.Web.ViewComponents;

/// <summary>Construye el menú lateral mostrando solo los módulos permitidos.</summary>
public class MenuLateralViewComponent : ViewComponent
{
    private readonly IPermisoServicio _permisos;
    private readonly IServicioContextoUsuario _contexto;

    public MenuLateralViewComponent(IPermisoServicio permisos, IServicioContextoUsuario contexto)
    {
        _permisos = permisos;
        _contexto = contexto;
    }

    public async Task<IViewComponentResult> InvokeAsync(string controladorActual)
    {
        var usuarioId = _contexto.UsuarioId;
        var esSuper = await _permisos.EsSuperadministradorAsync(usuarioId);
        HashSet<string> permisos = esSuper
            ? new HashSet<string> { "*" }
            : new HashSet<string>(await _permisos.PermisosDeAsync(usuarioId), StringComparer.OrdinalIgnoreCase);

        ViewBag.ControladorActual = controladorActual;
        ViewBag.EsSuperadministrador = esSuper;
        ViewBag.Permisos = permisos;
        return View();
    }
}

/// <summary>Barra superior: notificaciones y menú del usuario.</summary>
public class BarraSuperiorViewComponent : ViewComponent
{
    private readonly Servicios.IServicioNotificaciones _notificaciones;
    private readonly IServicioContextoUsuario _contexto;

    public BarraSuperiorViewComponent(Servicios.IServicioNotificaciones notificaciones, IServicioContextoUsuario contexto)
    {
        _notificaciones = notificaciones;
        _contexto = contexto;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        ViewBag.NoLeidas = _contexto.Autenticado ? await _notificaciones.ContarNoLeidasAsync(_contexto.UsuarioId) : 0;
        return View();
    }
}