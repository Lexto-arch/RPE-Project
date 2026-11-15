using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;
using RPE.Web.Servicios;

namespace RPE.Web.Controllers;

/// <summary>Autenticación y cuenta del usuario.</summary>
public class CuentaController : Controller
{
    private readonly IAutenticacionServicio _autenticacion;
    private readonly IServicioContextoUsuario _contexto;
    private readonly IServicioEmpresa _empresa;
    private readonly IPermisoServicio _permisos;

    public CuentaController(IAutenticacionServicio autenticacion, IServicioContextoUsuario contexto,
        IServicioEmpresa empresa, IPermisoServicio permisos)
    {
        _autenticacion = autenticacion;
        _contexto = contexto;
        _empresa = empresa;
        _permisos = permisos;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult IniciarSesion(string? retorno)
    {
        if (_contexto.Autenticado)
        {
            return RedirectToAction("Panel", "Inicio");
        }

        ViewBag.Empresa = _empresa.Obtener();
        ViewBag.Retorno = retorno;
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IniciarSesion(string identificador, string contrasena, string? retorno)
    {
        if (string.IsNullOrWhiteSpace(identificador) || string.IsNullOrWhiteSpace(contrasena))
        {
            ViewBag.Error = "Ingrese su usuario y contraseña.";
            ViewBag.Empresa = _empresa.Obtener();
            return View();
        }

        var resultado = await _autenticacion.IniciarSesionAsync(identificador, contrasena);

        if (!resultado.Exitoso)
        {
            ViewBag.Error = resultado.Mensaje;
            ViewBag.Empresa = _empresa.Obtener();
            return View();
        }

        if (resultado.DebeCambiarContrasena)
        {
            return RedirectToAction("CambiarContrasena");
        }

        if (!string.IsNullOrWhiteSpace(retorno) && Url.IsLocalUrl(retorno))
        {
            return Redirect(retorno);
        }

        return RedirectToAction("Panel", "Inicio");
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> CambiarContrasena()
    {
        if (!_contexto.Autenticado)
        {
            return RedirectToAction("IniciarSesion");
        }

        if (!await _permisos.EsSuperadministradorAsync(_contexto.UsuarioId))
        {
            return View();
        }

        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarContrasena(string contrasenaActual, string nuevaContrasena, string confirmacion)
    {
        if (!_contexto.Autenticado)
        {
            return RedirectToAction("IniciarSesion");
        }

        if (string.IsNullOrEmpty(contrasenaActual) || string.IsNullOrEmpty(nuevaContrasena) || nuevaContrasena.Length < 8)
        {
            ViewBag.Error = "La nueva contraseña debe tener al menos 8 caracteres.";
            return View();
        }

        if (nuevaContrasena != confirmacion)
        {
            ViewBag.Error = "La confirmación no coincide con la nueva contraseña.";
            return View();
        }

        var ok = await _autenticacion.CambiarContrasenaAsync(_contexto.UsuarioId, contrasenaActual, nuevaContrasena);
        if (!ok)
        {
            ViewBag.Error = "La contraseña actual no es correcta.";
            return View();
        }

        TempData["Exito"] = "Su contraseña fue actualizada correctamente.";
        return RedirectToAction("Panel", "Inicio");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CerrarSesion()
    {
        await _autenticacion.CerrarSesionAsync();
        return RedirectToAction("IniciarSesion");
    }

    [AllowAnonymous]
    public IActionResult SinPermiso() => View();

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Error() => View(new ErrorViewModel { Mensaje = "No fue posible completar la operación. Inténtelo nuevamente." });
}