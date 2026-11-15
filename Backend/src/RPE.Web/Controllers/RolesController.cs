using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("roles.ver")]
public class RolesController : ControladorBase
{
    private readonly RpeContext _db;

    public RolesController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Roles.Include(r => r.Usuarios).Include(r => r.Permisos).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(r => r.Nombre.Contains(busqueda.Trim()) || r.Descripcion.Contains(busqueda.Trim()));

        consulta = consulta.OrderBy(r => r.Nombre);

        var result = await PaginarAsync(consulta.Select(r => new RolVista
        {
            Id = r.Id,
            Nombre = r.Nombre,
            Descripcion = r.Descripcion,
            EsSistema = r.EsSistema,
            Activo = r.Estado == EstadoRegistro.Activo,
            CantidadPermisos = r.Permisos.Count,
            CantidadUsuarios = r.Usuarios.Count
        }), pagina, busqueda: busqueda ?? "");

        return View(result);
    }

    [PermisoRequerido("roles.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var rol = await _db.Roles.Include(r => r.Permisos).FirstOrDefaultAsync(r => r.Id == id);
        if (rol == null) return NotFound();

        var modelo = new RolForm { Id = rol.Id, Nombre = rol.Nombre, Descripcion = rol.Descripcion };
        if (!rol.EsSistema)
        {
            modelo.PermisoIds = rol.Permisos.Select(p => p.PermisoId).ToArray();
            modelo.Activo = rol.Estado == EstadoRegistro.Activo;
        }

        ViewBag.EsSistema = rol.EsSistema;
        ViewBag.Permisos = await _db.Permisos.OrderBy(p => p.Modulo).ThenBy(p => p.Nombre).ToListAsync();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("roles.editar")]
    public async Task<IActionResult> Editar(RolForm modelo)
    {
        var rol = await _db.Roles.Include(r => r.Permisos).FirstOrDefaultAsync(r => r.Id == modelo.Id);
        if (rol == null) return NotFound();

        if (await _db.Roles.AnyAsync(r => r.Nombre == modelo.Nombre.Trim() && r.Id != rol.Id))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un rol con ese nombre.");

        if (ModelState.IsValid)
        {
            rol.Nombre = modelo.Nombre.Trim();
            rol.Descripcion = modelo.Descripcion.Trim();

            if (!rol.EsSistema)
            {
                rol.Estado = modelo.Activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
                rol.Permisos.Clear();
                foreach (var id in modelo.PermisoIds.Distinct())
                {
                    if (await _db.Permisos.AnyAsync(p => p.Id == id))
                        rol.Permisos.Add(new RolPermiso { PermisoId = id });
                }
            }

            await _db.SaveChangesAsync();
            foreach (var usuarioId in await _db.Usuarios.Where(u => u.RolId == rol.Id).Select(u => u.Id).ToListAsync())
                PermisoServicio.LimpiarCache(usuarioId);

            await Auditoria.RegistrarAsync("Acciones", "Roles", "Acciones", null, $"Editó el rol '{rol.Nombre}'.");
            TempData["Exito"] = "Rol actualizado correctamente.";
            return RedirectToAction("Index");
        }

        ViewBag.EsSistema = rol.EsSistema;
        ViewBag.Permisos = await _db.Permisos.OrderBy(p => p.Modulo).ThenBy(p => p.Nombre).ToListAsync();
        return View(modelo);
    }

    [PermisoRequerido("roles.editar")]
    public async Task<IActionResult> Crear()
    {
        ViewBag.Permisos = await _db.Permisos.OrderBy(p => p.Modulo).ThenBy(p => p.Nombre).ToListAsync();
        return View(new RolForm { Activo = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("roles.editar")]
    public async Task<IActionResult> Crear(RolForm modelo)
    {
        if (await _db.Roles.AnyAsync(r => r.Nombre == modelo.Nombre.Trim()))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un rol con ese nombre.");

        if (ModelState.IsValid)
        {
            var rol = new Rol
            {
                Nombre = modelo.Nombre.Trim(),
                Descripcion = modelo.Descripcion.Trim(),
                Estado = modelo.Activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo
            };

            foreach (var id in modelo.PermisoIds.Distinct())
            {
                if (await _db.Permisos.AnyAsync(p => p.Id == id))
                    rol.Permisos.Add(new RolPermiso { PermisoId = id });
            }

            _db.Roles.Add(rol);
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Roles", "Acciones", null, $"Creó el rol '{rol.Nombre}'.");
            TempData["Exito"] = "Rol creado correctamente.";
            return RedirectToAction("Index");
        }

        ViewBag.Permisos = await _db.Permisos.OrderBy(p => p.Modulo).ThenBy(p => p.Nombre).ToListAsync();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("roles.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var rol = await _db.Roles.FindAsync(id);
        if (rol == null) return NotFound();

        if (rol.EsSistema)
        {
            TempData["Error"] = "Los roles de sistema no pueden desactivarse.";
            return RedirectToAction("Index");
        }

        rol.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();

        foreach (var usuarioId in await _db.Usuarios.Where(u => u.RolId == rol.Id).Select(u => u.Id).ToListAsync())
            PermisoServicio.LimpiarCache(usuarioId);

        await Auditoria.RegistrarAsync("Acciones", "Roles", "Acciones", null,
            $"{(activo ? "Activó" : "Desactivó")} el rol '{rol.Nombre}'.");
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }
}