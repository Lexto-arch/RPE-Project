using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("usuarios.ver")]
public class UsuariosController : ControladorBase
{
    private readonly RpeContext _db;
    private readonly IAutenticacionServicio _autenticacion;
    private readonly IPermisoServicio _permisoServicio;

    public UsuariosController(RpeContext db, IAutenticacionServicio autenticacion, IPermisoServicio permisoServicio)
    {
        _db = db;
        _autenticacion = autenticacion;
        _permisoServicio = permisoServicio;
    }

    public async Task<IActionResult> Index(string? busqueda, int? estado, int pagina = 1)
    {
        var consulta = _db.Usuarios
            .Include(u => u.Rol)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var texto = busqueda.Trim();
            consulta = consulta.Where(u =>
                u.Nombres.Contains(texto) || u.Apellidos.Contains(texto) ||
                u.NombreUsuario.Contains(texto) || u.Correo.Contains(texto));
        }

        if (estado.HasValue)
        {
            if (estado == 1) consulta = consulta.Where(u => u.Estado == EstadoUsuario.Activo);
            else if (estado == 2) consulta = consulta.Where(u => u.Estado != EstadoUsuario.Activo);
        }

        consulta = consulta.OrderBy(u => u.Nombres).ThenBy(u => u.Apellidos);

        var paginaResultado = await PaginarAsync(consulta.Select(u => new UsuarioVista
        {
            Id = u.Id,
            NombreCompleto = u.Nombres + " " + u.Apellidos,
            NombreUsuario = u.NombreUsuario,
            Correo = u.Correo,
            Rol = u.Rol != null ? u.Rol.Nombre : null,
            UltimoAcceso = u.UltimoAcceso,
            EsSuperadministrador = u.EsSuperadministrador,
            EstaBloqueado = u.Estado == EstadoUsuario.Bloqueado || (u.BloqueoHasta.HasValue && u.BloqueoHasta > DateTime.Now),
            DebeCambiarContrasena = u.DebeCambiarContrasena,
            Activo = u.Estado == EstadoUsuario.Activo && u.EstadoRegistro == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");

        ViewBag.Estado = estado;
        ViewBag.TotalRoles = await _db.Roles.CountAsync();
        return View(paginaResultado);
    }

    [PermisoRequerido("usuarios.crear")]
    public async Task<IActionResult> Crear()
    {
        await CargarListasAsync();
        return View(new UsuarioForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("usuarios.crear")]
    public async Task<IActionResult> Crear(UsuarioForm modelo)
    {
        if (!string.IsNullOrWhiteSpace(modelo.Contrasena) && !EsContrasenaValida(modelo.Contrasena))
        {
            ModelState.AddModelError(nameof(modelo.Contrasena), "La contraseña debe tener una mayúscula, una minúscula, un número y al menos 8 caracteres.");
        }

        modelo.NombreUsuario = modelo.NombreUsuario.Trim();
        modelo.Correo = modelo.Correo.Trim().ToLower();

        if (await _db.Usuarios.AnyAsync(u => u.NombreUsuario == modelo.NombreUsuario))
            ModelState.AddModelError(nameof(modelo.NombreUsuario), "Ese nombre de usuario ya está en uso.");

        if (await _db.Usuarios.AnyAsync(u => u.Correo == modelo.Correo))
            ModelState.AddModelError(nameof(modelo.Correo), "Ya existe un usuario con ese correo electrónico.");

        if (!modelo.EsSuperadministrador && !modelo.RolId.HasValue)
            ModelState.AddModelError(nameof(modelo.RolId), "Debe asignar un rol o marcar como superadministrador.");

        if (string.IsNullOrWhiteSpace(modelo.Contrasena))
            ModelState.AddModelError(nameof(modelo.Contrasena), "Debe indicar una contraseña inicial.");

        if (ModelState.IsValid)
        {
            var (hash, salt) = HashContrasena.Cifrar(modelo.Contrasena!);
            var usuario = new Usuario
            {
                Nombres = modelo.Nombres.Trim(),
                Apellidos = modelo.Apellidos.Trim(),
                NombreUsuario = modelo.NombreUsuario,
                Correo = modelo.Correo,
                HashContrasena = hash,
                SaltContrasena = salt,
                RolId = modelo.RolId,
                SucursalId = modelo.SucursalId,
                EsSuperadministrador = modelo.EsSuperadministrador,
                DebeCambiarContrasena = true,
                Estado = modelo.Activo ? EstadoUsuario.Activo : EstadoUsuario.Inactivo,
                FechaCreacion = DateTime.Now
            };

            foreach (var id in modelo.PermisosAdicionales.Distinct())
            {
                if (await _db.Permisos.AnyAsync(p => p.Id == id))
                    usuario.PermisosAdicionales.Add(new UsuarioPermiso { PermisoId = id });
            }

            _db.Usuarios.Add(usuario);
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Usuarios", "Acciones", null, $"Creó el usuario '{usuario.NombreUsuario}'.");
            TempData["Exito"] = "Usuario creado correctamente.";
            return RedirectToAction("Index");
        }

        await CargarListasAsync();
        return View(modelo);
    }

    [PermisoRequerido("usuarios.editar")]
    public async Task<IActionResult> Editar(int id)
    {
        var usuario = await _db.Usuarios.Include(u => u.PermisosAdicionales).FirstOrDefaultAsync(u => u.Id == id);
        if (usuario == null) return NotFound();

        if (usuario.EsSuperadministrador && id != UsuarioId)
        {
            TempData["Error"] = "No puede editar a otro superadministrador.";
            return RedirectToAction("Index");
        }

        var modelo = new UsuarioForm
        {
            Id = usuario.Id,
            Nombres = usuario.Nombres,
            Apellidos = usuario.Apellidos,
            NombreUsuario = usuario.NombreUsuario,
            Correo = usuario.Correo,
            RolId = usuario.RolId,
            SucursalId = usuario.SucursalId,
            PermisosAdicionales = usuario.PermisosAdicionales.Select(p => p.PermisoId).ToArray(),
            EsSuperadministrador = usuario.EsSuperadministrador,
            Activo = usuario.Estado == EstadoUsuario.Activo
        };

        ViewBag.UsuarioEsSuperadmin = usuario.EsSuperadministrador;
        ViewBag.MiId = UsuarioId;
        await CargarListasAsync();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("usuarios.editar")]
    public async Task<IActionResult> Editar(UsuarioForm modelo)
    {
        var usuario = await _db.Usuarios.Include(u => u.PermisosAdicionales).FirstOrDefaultAsync(u => u.Id == modelo.Id);
        if (usuario == null) return NotFound();

        if (usuario.EsSuperadministrador && modelo.Id != UsuarioId)
        {
            TempData["Error"] = "No puede editar a otro superadministrador.";
            return RedirectToAction("Index");
        }

        if (modelo.NombreUsuario.Trim() != usuario.NombreUsuario &&
            await _db.Usuarios.AnyAsync(u => u.NombreUsuario == modelo.NombreUsuario.Trim() && u.Id != usuario.Id))
            ModelState.AddModelError(nameof(modelo.NombreUsuario), "Ese nombre de usuario ya está en uso.");

        if (modelo.Correo.Trim().ToLower() != usuario.Correo &&
            await _db.Usuarios.AnyAsync(u => u.Correo == modelo.Correo.Trim().ToLower() && u.Id != usuario.Id))
            ModelState.AddModelError(nameof(modelo.Correo), "Ya existe un usuario con ese correo electrónico.");

        if (!string.IsNullOrWhiteSpace(modelo.Contrasena) && !EsContrasenaValida(modelo.Contrasena))
            ModelState.AddModelError(nameof(modelo.Contrasena), "La contraseña debe tener una mayúscula, una minúscula, un número y al menos 8 caracteres.");

        if (!usuario.EsSuperadministrador && !modelo.EsSuperadministrador && !modelo.RolId.HasValue)
            ModelState.AddModelError(nameof(modelo.RolId), "Debe asignar un rol o marcar como superadministrador.");

        if (ModelState.IsValid)
        {
            if (!usuario.EsSuperadministrador)
            {
                usuario.Nombres = modelo.Nombres.Trim();
                usuario.Apellidos = modelo.Apellidos.Trim();
                usuario.NombreUsuario = modelo.NombreUsuario.Trim();
                usuario.Correo = modelo.Correo.Trim().ToLower();
                usuario.RolId = modelo.RolId;
                usuario.SucursalId = modelo.SucursalId;
                usuario.EsSuperadministrador = modelo.EsSuperadministrador;
                usuario.Estado = modelo.Activo ? EstadoUsuario.Activo : EstadoUsuario.Inactivo;

                usuario.PermisosAdicionales.Clear();
                foreach (var id in modelo.PermisosAdicionales.Distinct())
                {
                    if (await _db.Permisos.AnyAsync(p => p.Id == id))
                        usuario.PermisosAdicionales.Add(new UsuarioPermiso { PermisoId = id });
                }
            }
            else
            {
                usuario.Estado = modelo.Activo ? EstadoUsuario.Activo : EstadoUsuario.Inactivo;
            }

            if (!string.IsNullOrWhiteSpace(modelo.Contrasena))
            {
                var (hash, salt) = HashContrasena.Cifrar(modelo.Contrasena);
                usuario.HashContrasena = hash;
                usuario.SaltContrasena = salt;
                usuario.DebeCambiarContrasena = true;
            }

            await _db.SaveChangesAsync();
            _permisoServicio.LimpiarCache(usuario.Id);
            await Auditoria.RegistrarAsync("Acciones", "Usuarios", "Acciones", null, $"Editó el usuario '{usuario.NombreUsuario}'.");
            TempData["Exito"] = "Usuario actualizado correctamente.";
            return RedirectToAction("Index");
        }

        ViewBag.UsuarioEsSuperadmin = usuario.EsSuperadministrador;
        ViewBag.MiId = UsuarioId;
        await CargarListasAsync();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("usuarios.editar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var usuario = await _db.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound();

        if (usuario.EsSuperadministrador && id != UsuarioId)
        {
            TempData["Error"] = "No puede desactivar a otro superadministrador.";
            return RedirectToAction("Index");
        }

        usuario.Estado = activo ? EstadoUsuario.Activo : EstadoUsuario.Inactivo;
        usuario.BloqueoHasta = null;
        await _db.SaveChangesAsync();
        _permisoServicio.LimpiarCache(usuario.Id);
        await Auditoria.RegistrarAsync("Acciones", "Usuarios", "Acciones", null,
            $"{(activo ? "Activó" : "Desactivó")} el usuario '{usuario.NombreUsuario}'.");
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermisoRequerido("usuarios.editar")]
    public async Task<IActionResult> ReiniciarContrasena(int id)
    {
        var usuario = await _db.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound();

        const string nueva = "Temporal123!";
        if (!await _autenticacion.ReiniciarContrasenaAsync(usuario.Id, nueva))
        {
            TempData["Error"] = "No se pudo reiniciar la contraseña.";
            return RedirectToAction("Index");
        }

        _permisoServicio.LimpiarCache(usuario.Id);
        await Auditoria.RegistrarAsync("Acciones", "Usuarios", "Acciones", null, $"Reinició la contraseña del usuario '{usuario.NombreUsuario}'.");
        TempData["Exito"] = $"Contraseña reiniciada. Contraseña temporal: {nueva}";
        return RedirectToAction("Index");
    }

    private async Task CargarListasAsync()
    {
        ViewBag.RolesDisponibles = await _db.Roles.Where(r => r.Estado == EstadoRegistro.Activo).OrderBy(r => r.Nombre).ToListAsync();
        ViewBag.SucursalesDisponibles = await _db.Sucursales.Where(s => s.Estado == EstadoRegistro.Activo).OrderBy(s => s.Nombre).ToListAsync();
        ViewBag.PermisosDisponibles = await _db.Permisos.OrderBy(p => p.Modulo).ThenBy(p => p.Nombre).ToListAsync();
    }

    private static bool EsContrasenaValida(string? contrasena)
    {
        if (string.IsNullOrWhiteSpace(contrasena) || contrasena.Length < 8) return false;
        return contrasena.Any(char.IsUpper) && contrasena.Any(char.IsLower) && contrasena.Any(char.IsDigit);
    }
}