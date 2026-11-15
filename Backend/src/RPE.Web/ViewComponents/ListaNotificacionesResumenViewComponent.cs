using Microsoft.AspNetCore.Mvc;
using RPE.Web.Seguridad;

namespace RPE.Web.ViewComponents;

/// <summary>Resumen de notificaciones para el panel desplegable.</summary>
public class ListaNotificacionesResumenViewComponent : ViewComponent
{
    private readonly Servicios.IServicioNotificaciones _notificaciones;
    private readonly IServicioContextoUsuario _contexto;

    public ListaNotificacionesResumenViewComponent(Servicios.IServicioNotificaciones notificaciones, IServicioContextoUsuario contexto)
    {
        _notificaciones = notificaciones;
        _contexto = contexto;
    }

    public async Task<IViewComponentResult> InvokeAsync(int limite)
    {
        var lista = await _notificaciones.ObtenerAsync(_contexto.UsuarioId, limite: limite);
        return View(lista);
    }
}