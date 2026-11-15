using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("configuracion.ver")]
public class ConfiguracionController : ControladorBase
{
    private readonly RpeContext _db;

    public ConfiguracionController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string pestana = "empresa")
    {
        ViewBag.Pestana = pestana;
        ViewBag.Configuraciones = await _db.Configuraciones.AsNoTracking().OrderBy(c => c.Grupo).ThenBy(c => c.Clave).ToListAsync();
        return View(await _db.Empresa.FirstAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("configuracion.ver")]
    public async Task<IActionResult> GuardarEmpresa(Empresa modelo)
    {
        var empresa = await _db.Empresa.FirstAsync();
        if (empresa != null)
        {
            empresa.Nombre = modelo.Nombre.Trim();
            empresa.Direccion = modelo.Direccion;
            empresa.Telefono = modelo.Telefono;
            empresa.Correo = modelo.Correo;
            empresa.NIT = modelo.NIT;
            empresa.Moneda = modelo.Moneda;
            empresa.SimboloMoneda = modelo.SimboloMoneda;
            empresa.ImpuestoPorcentaje = modelo.ImpuestoPorcentaje;
            empresa.FormatoDocumento = modelo.FormatoDocumento;
            empresa.PrefijoFactura = modelo.PrefijoFactura;
            empresa.PrefijoTicket = modelo.PrefijoTicket;
            empresa.PrefijoCompra = modelo.PrefijoCompra;
        }

        await _db.SaveChangesAsync();
        ServicioEmpresa.LimpiarCache();
        await Auditoria.RegistrarAsync("Acciones", "Configuración", "Empresa", empresa.Id, "Actualizó los datos de la empresa.");
        TempData["Exito"] = "Datos de la empresa guardados.";
        return RedirectToAction("Index", new { pestana = "empresa" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("configuracion.ver")]
    public async Task<IActionResult> GuardarConfiguraciones(Dictionary<string, string> configuraciones)
    {
        foreach (var par in configuraciones)
        {
            var config = await _db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == par.Key);
            if (config != null)
            {
                config.Valor = par.Value?.Trim() ?? "";
            }
        }

        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Configuración", "Configuraciones", null, "Actualizó las configuraciones del sistema.");
        TempData["Exito"] = "Configuraciones guardadas.";
        return RedirectToAction("Index", new { pestana = "general" });
    }

    [PermisoRequerido("configuracion.ver")]
    public async Task<IActionResult> Sucursales(int pagina = 1)
        => View(await PaginarAsync(_db.Sucursales.AsNoTracking().OrderBy(s => s.Nombre), pagina));

    [PermisoRequerido("configuracion.ver")]
    public IActionResult CrearSucursal()
        => PartialView("_FormSucursal", new SucursalForm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("configuracion.ver")]
    public async Task<IActionResult> CrearSucursal(SucursalForm modelo)
    {
        if (await _db.Sucursales.AnyAsync(s => s.Codigo == modelo.Codigo))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ese código ya está en uso.");

        if (ModelState.IsValid)
        {
            var sucursal = new Sucursal
            {
                Codigo = modelo.Codigo.Trim().ToUpper(),
                Nombre = modelo.Nombre.Trim(),
                Direccion = modelo.Direccion,
                Telefono = modelo.Telefono,
                Correo = modelo.Correo,
                Responsable = modelo.Responsable,
                EsPrincipal = modelo.EsPrincipal
            };
            await AjustarPrincipalAsync(sucursal);
            _db.Sucursales.Add(sucursal);
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Configuración", "Sucursal", sucursal.Id, $"Creó la sucursal '{sucursal.Nombre}'.");
            TempData["Exito"] = "Sucursal creada.";
            return RedirectToAction("Sucursales");
        }

        return PartialView("_FormSucursal", modelo);
    }

    [PermisoRequerido("configuracion.ver")]
    public async Task<IActionResult> EditarSucursal(int id)
    {
        var sucursal = await _db.Sucursales.FindAsync(id);
        if (sucursal == null) return NotFound();
        return PartialView("_FormSucursal", new SucursalForm
        {
            Id = sucursal.Id,
            Codigo = sucursal.Codigo,
            Nombre = sucursal.Nombre,
            Direccion = sucursal.Direccion,
            Telefono = sucursal.Telefono,
            Correo = sucursal.Correo,
            Responsable = sucursal.Responsable,
            EsPrincipal = sucursal.EsPrincipal
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("configuracion.ver")]
    public async Task<IActionResult> EditarSucursal(SucursalForm modelo)
    {
        var sucursal = await _db.Sucursales.FindAsync(modelo.Id);
        if (sucursal == null) return NotFound();

        if (await _db.Sucursales.AnyAsync(s => s.Codigo == modelo.Codigo && s.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Codigo), "Ese código ya está en uso.");

        if (ModelState.IsValid)
        {
            sucursal.Codigo = modelo.Codigo.Trim().ToUpper();
            sucursal.Nombre = modelo.Nombre.Trim();
            sucursal.Direccion = modelo.Direccion;
            sucursal.Telefono = modelo.Telefono;
            sucursal.Correo = modelo.Correo;
            sucursal.Responsable = modelo.Responsable;
            if (modelo.EsPrincipal) await AjustarPrincipalAsync(sucursal);
            else sucursal.EsPrincipal = false;

            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Configuración", "Sucursal", sucursal.Id, $"Editó la sucursal '{sucursal.Nombre}'.");
            TempData["Exito"] = "Sucursal actualizada.";
            return RedirectToAction("Sucursales");
        }

        return PartialView("_FormSucursal", modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("configuracion.ver")]
    public async Task<IActionResult> CambiarEstadoSucursal(int id, bool activo)
    {
        var sucursal = await _db.Sucursales.FindAsync(id);
        if (sucursal == null) return NotFound();

        if (sucursal.EsPrincipal && !activo)
        {
            TempData["Error"] = "No puede desactivar la sucursal principal.";
            return RedirectToAction("Sucursales");
        }

        sucursal.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Configuración", "Sucursal", sucursal.Id,
            $"{(activo ? "Activó" : "Desactivó")} la sucursal '{sucursal.Nombre}'.");
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Sucursales");
    }

    private async Task AjustarPrincipalAsync(Sucursal nueva)
    {
        if (!nueva.EsPrincipal) return;
        var actuales = await _db.Sucursales.Where(s => s.EsPrincipal).ToListAsync();
        foreach (var s in actuales) s.EsPrincipal = false;
    }
}