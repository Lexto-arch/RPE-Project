using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Seguridad;

/// <summary>
/// Autenticación: inicio/cierre de sesión, control de bloqueos,
/// sesión única opcional y cambio de contraseña.
/// </summary>
public interface IAutenticacionServicio
{
    Task<ResultadoLogin> IniciarSesionAsync(string identificador, string contrasena);
    Task CerrarSesionAsync();
    Task<bool> CambiarContrasenaAsync(int usuarioId, string actual, string nueva);
    Task<bool> ReiniciarContrasenaAsync(int usuarioId, string nueva);
}

public class ResultadoLogin
{
    public bool Exitoso { get; set; }
    public bool DebeCambiarContrasena { get; set; }
    public string Mensaje { get; set; } = string.Empty;
}

public class AutenticacionServicio : IAutenticacionServicio
{
    private readonly RpeContext _db;
    private readonly IHttpContextAccessor _httpContext;
    private readonly IConfiguration _configuracion;
    private readonly IServicioContextoUsuario _contexto;

    public AutenticacionServicio(RpeContext db, IHttpContextAccessor httpContext, IConfiguration configuracion,
        IServicioContextoUsuario contexto)
    {
        _db = db;
        _httpContext = httpContext;
        _configuracion = configuracion;
        _contexto = contexto;
    }

    public async Task<ResultadoLogin> IniciarSesionAsync(string identificador, string contrasena)
    {
        identificador = identificador.Trim();

        var usuario = await _db.Usuarios
            .Include(u => u.Rol)
            .FirstOrDefaultAsync(u => u.NombreUsuario == identificador || u.Correo == identificador);

        if (usuario == null)
        {
            return OcultarMensaje();
        }

        if (usuario.EstadoRegistro == EstadoRegistro.Inactivo)
        {
            return new ResultadoLogin { Mensaje = "Su cuenta se encuentra desactivada. Contacte al administrador." };
        }

        if (usuario.Estado == EstadoUsuario.Bloqueado || (usuario.BloqueoHasta.HasValue && usuario.BloqueoHasta > DateTime.Now))
        {
            return new ResultadoLogin { Mensaje = "Su cuenta está temporalmente bloqueada por intentos fallidos. Inténtelo más tarde." };
        }

        if (!HashContrasena.Verificar(contrasena, usuario.HashContrasena, usuario.SaltContrasena))
        {
            await RegistrarIntentoFallidoAsync(usuario);
            return OcultarMensaje();
        }

        if (usuario.Estado == EstadoUsuario.Inactivo)
        {
            return new ResultadoLogin { Mensaje = "Su cuenta se encuentra inactiva. Contacte al administrador." };
        }

        await EstablecerSesionAsync(usuario);

        return new ResultadoLogin
        {
            Exitoso = true,
            DebeCambiarContrasena = usuario.DebeCambiarContrasena
        };
    }

    private static ResultadoLogin OcultarMensaje()
        => new() { Mensaje = "Credenciales inválidas. Verifique sus datos e inténtelo nuevamente." };

    private async Task RegistrarIntentoFallidoAsync(Usuario usuario)
    {
        usuario.IntentosFallidos++;
        int maximo = ObtenerConfiguracionInt("seguridad.intentos_maximos", 5);
        int minutos = ObtenerConfiguracionInt("seguridad.bloqueo_minutos", 15);

        if (usuario.IntentosFallidos >= maximo)
        {
            usuario.Estado = EstadoUsuario.Bloqueado;
            usuario.BloqueoHasta = DateTime.Now.AddMinutes(minutos);
            usuario.IntentosFallidos = 0;
        }

        await _db.SaveChangesAsync();
    }

    private async Task EstablecerSesionAsync(Usuario usuario)
    {
        var contexto = _httpContext.HttpContext!;

        // Sesión única opcional.
        bool sesionUnica = bool.TryParse(_db.Configuraciones.FirstOrDefault(c => c.Clave == "sesion.sesion_unica")?.Valor, out var unica) && unica;
        if (sesionUnica)
        {
            // En esta versión se revocan las cookies anteriores rotando el salt del ticket:
            var saltSesion = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            contexto.Items["SaltSesion"] = saltSesion;
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new("NombreCompleto", $"{usuario.Nombres} {usuario.Apellidos}"),
            new(ClaimTypes.Role, usuario.Rol?.Nombre ?? "Sin rol"),
            new("RolId", usuario.RolId?.ToString() ?? string.Empty),
            new("SucursalId", usuario.SucursalId?.ToString() ?? string.Empty)
        };

        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        int minutos = ObtenerConfiguracionInt("sesion.minutos_inactividad", 30);
        var propiedades = new AuthenticationProperties
        {
            AllowRefresh = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(minutos),
            IsPersistent = true
        };

        await contexto.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad), propiedades);

        usuario.UltimoAcceso = DateTime.Now;
        usuario.IntentosFallidos = 0;
        usuario.Estado = EstadoUsuario.Activo;
        usuario.BloqueoHasta = null;

        await _db.Auditorias.AddAsync(new Auditoria
        {
            UsuarioId = usuario.Id,
            NombreUsuario = usuario.NombreUsuario,
            Accion = "INICIÓ SESIÓN",
            Modulo = "Seguridad",
            Entidad = "Usuario",
            RegistroId = usuario.Id,
            Detalle = $"Inicio de sesión del usuario {usuario.NombreUsuario}",
            IP = _contexto.IP,
            Fecha = DateTime.Now
        });

        await _db.SaveChangesAsync();
    }

    public async Task CerrarSesionAsync()
    {
        if (_contexto.UsuarioId > 0)
        {
            var usuario = await _db.Usuarios.FindAsync(_contexto.UsuarioId);
            await _db.Auditorias.AddAsync(new Auditoria
            {
                UsuarioId = usuario?.Id,
                NombreUsuario = _contexto.NombreUsuario,
                Accion = "CERRÓ SESIÓN",
                Modulo = "Seguridad",
                Entidad = "Usuario",
                RegistroId = usuario?.Id,
                Detalle = $"Cierre de sesión del usuario {_contexto.NombreUsuario}",
                IP = _contexto.IP,
                Fecha = DateTime.Now
            });
            await _db.SaveChangesAsync();
        }

        if (_httpContext.HttpContext != null)
        {
            await _httpContext.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }

    public async Task<bool> CambiarContrasenaAsync(int usuarioId, string actual, string nueva)
    {
        var usuario = await _db.Usuarios.FindAsync(usuarioId);
        if (usuario == null || !HashContrasena.Verificar(actual, usuario.HashContrasena, usuario.SaltContrasena))
        {
            return false;
        }

        var (hash, salt) = HashContrasena.Cifrar(nueva);
        usuario.HashContrasena = hash;
        usuario.SaltContrasena = salt;
        usuario.DebeCambiarContrasena = false;

        await _db.Auditorias.AddAsync(new Auditoria
        {
            UsuarioId = usuario.Id,
            NombreUsuario = _contexto.NombreUsuario,
            Accion = "CAMBIÓ CONTRASEÑA",
            Modulo = "Seguridad",
            Entidad = "Usuario",
            RegistroId = usuario.Id,
            Detalle = "El usuario cambió su contraseña",
            IP = _contexto.IP,
            Fecha = DateTime.Now
        });

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReiniciarContrasenaAsync(int usuarioId, string nueva)
    {
        var usuario = await _db.Usuarios.FindAsync(usuarioId);
        if (usuario == null)
        {
            return false;
        }

        var (hash, salt) = HashContrasena.Cifrar(nueva);
        usuario.HashContrasena = hash;
        usuario.SaltContrasena = salt;
        usuario.DebeCambiarContrasena = true;
        usuario.Estado = EstadoUsuario.Activo;
        usuario.BloqueoHasta = null;
        usuario.IntentosFallidos = 0;

        await _db.SaveChangesAsync();
        return true;
    }

    private int ObtenerConfiguracionInt(string clave, int porDefecto)
    {
        var valor = _db.Configuraciones.FirstOrDefault(c => c.Clave == clave)?.Valor;
        return int.TryParse(valor, out var numero) ? numero : porDefecto;
    }
}