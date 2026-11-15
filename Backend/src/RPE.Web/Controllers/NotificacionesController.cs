using Microsoft.AspNetCore.Mvc;
using RPE.Web.Seguridad;
using RPE.Web.Servicios;

namespace RPE.Web.Controllers;

[PermisoRequerido("notificaciones.ver")]
public class NotificacionesController : ControladorBase
{
    private readonly IServicioNotificaciones _servicio;

    public NotificacionesController(IServicioNotificaciones servicio)
    {
        _servicio = servicio;
    }

    public async Task<IActionResult> Index()
    {
        var lista = await _servicio.ObtenerAsync(UsuarioId, limite: 100);
        return View(lista);
    }

    [HttpPost]
    public async Task<IActionResult> MarcarLeida(int id)
    {
        await _servicio.MarcarLeidaAsync(id, UsuarioId);
        return Ok();
    }

    [HttpPost]
    public async Task<IActionResult> MarcarTodas()
    {
        await _servicio.MarcarTodasLeidasAsync(UsuarioId);
        TempData["Exito"] = "Se marcaron todas las notificaciones como leídas.";
        return RedirectToAction("Index");
    }
}