using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Seguridad;

namespace RPE.Escritorio.Servicios;

public sealed class ResultadoAutenticacion
{
    public bool Exitoso { get; set; }
    public bool DebeCambiarContrasena { get; set; }
    public string Mensaje { get; set; } = "";
}

public static class Autenticacion
{
    public static string Origen
        => $"{Environment.MachineName} (escritorio)";

    public static async Task<ResultadoAutenticacion> IniciarSesionAsync(string identificador, string contrasena)
    {
        identificador = identificador.Trim();

        using var db = BaseDatos.Crear();
        var usuario = await db.Usuarios.Include(u => u.Rol)
            .FirstOrDefaultAsync(u => u.NombreUsuario == identificador || u.Correo == identificador);

        if (usuario == null)
        {
            return CredencialesInvalidas();
        }

        if (usuario.EstadoRegistro == EstadoRegistro.Inactivo)
        {
            return new ResultadoAutenticacion { Mensaje = "Su cuenta se encuentra desactivada. Contacte al administrador." };
        }

        if (usuario.Estado == EstadoUsuario.Bloqueado || (usuario.BloqueoHasta.HasValue && usuario.BloqueoHasta > DateTime.Now))
        {
            return new ResultadoAutenticacion { Mensaje = "Su cuenta está temporalmente bloqueada por intentos fallidos. Inténtelo más tarde." };
        }

        if (!HashContrasena.Verificar(contrasena, usuario.HashContrasena, usuario.SaltContrasena))
        {
            await RegistrarIntentoFallidoAsync(db, usuario);
            return CredencialesInvalidas();
        }

        if (usuario.Estado == EstadoUsuario.Inactivo)
        {
            return new ResultadoAutenticacion { Mensaje = "Su cuenta se encuentra inactiva. Contacte al administrador." };
        }

        usuario.UltimoAcceso = DateTime.Now;
        usuario.IntentosFallidos = 0;
        usuario.Estado = EstadoUsuario.Activo;
        usuario.BloqueoHasta = null;

        db.Auditorias.Add(new Auditoria
        {
            UsuarioId = usuario.Id,
            NombreUsuario = usuario.NombreUsuario,
            Accion = "INICIÓ SESIÓN",
            Modulo = "Seguridad",
            Entidad = "Usuario",
            RegistroId = usuario.Id,
            Detalle = $"Inicio de sesión del usuario {usuario.NombreUsuario}",
            IP = Origen,
            Fecha = DateTime.Now
        });

        await db.SaveChangesAsync();

        Sesion.Usuario = usuario;
        Sesion.Permisos.Clear();
        Sesion.Permisos.AddRange(PermisosDe(db, usuario.Id));

        return new ResultadoAutenticacion { Exitoso = true, DebeCambiarContrasena = usuario.DebeCambiarContrasena };
    }

    public static async Task<bool> CambiarContrasenaAsync(string actual, string nueva)
    {
        using var db = BaseDatos.Crear();
        var usuario = await db.Usuarios.FindAsync(Sesion.UsuarioId);
        if (usuario == null || !HashContrasena.Verificar(actual, usuario.HashContrasena, usuario.SaltContrasena))
        {
            return false;
        }

        var (hash, salt) = HashContrasena.Cifrar(nueva);
        usuario.HashContrasena = hash;
        usuario.SaltContrasena = salt;
        usuario.DebeCambiarContrasena = false;

        db.Auditorias.Add(new Auditoria
        {
            UsuarioId = usuario.Id,
            NombreUsuario = usuario.NombreUsuario,
            Accion = "CAMBIÓ CONTRASEÑA",
            Modulo = "Seguridad",
            Entidad = "Usuario",
            RegistroId = usuario.Id,
            Detalle = "El usuario cambió su contraseña",
            IP = Origen,
            Fecha = DateTime.Now
        });

        await db.SaveChangesAsync();
        return true;
    }

    public static async Task RegistrarSesionCerradaAsync()
    {
        using var db = BaseDatos.Crear();
        db.Auditorias.Add(new Auditoria
        {
            UsuarioId = Sesion.UsuarioId,
            NombreUsuario = Sesion.NombreUsuario,
            Accion = "CERRÓ SESIÓN",
            Modulo = "Seguridad",
            Entidad = "Usuario",
            RegistroId = Sesion.UsuarioId,
            Detalle = $"Cierre de sesión del usuario {Sesion.NombreUsuario}",
            IP = Origen,
            Fecha = DateTime.Now
        });
        await db.SaveChangesAsync();
    }

    private static ResultadoAutenticacion CredencialesInvalidas()
        => new() { Mensaje = "Credenciales inválidas. Verifique sus datos e inténtelo nuevamente." };

    private static async Task RegistrarIntentoFallidoAsync(RpeContext db, Usuario usuario)
    {
        usuario.IntentosFallidos++;
        int maximo = int.TryParse(db.Configuraciones.FirstOrDefault(c => c.Clave == "seguridad.intentos_maximos")?.Valor, out var m) ? m : 5;
        int minutos = int.TryParse(db.Configuraciones.FirstOrDefault(c => c.Clave == "seguridad.bloqueo_minutos")?.Valor, out var min) ? min : 15;

        if (usuario.IntentosFallidos >= maximo)
        {
            usuario.Estado = EstadoUsuario.Bloqueado;
            usuario.BloqueoHasta = DateTime.Now.AddMinutes(minutos);
            usuario.IntentosFallidos = 0;
        }

        await db.SaveChangesAsync();
    }

    private static List<string> PermisosDe(RpeContext db, int usuarioId)
    {
        var usuario = db.Usuarios.FirstOrDefault(u => u.Id == usuarioId);
        if (usuario == null || usuario.Estado != EstadoUsuario.Activo || usuario.EstadoRegistro != EstadoRegistro.Activo)
        {
            return new List<string>();
        }

        var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (usuario.RolId.HasValue)
        {
            foreach (var rp in db.RolesPermisos.Include(x => x.Permiso).Where(x => x.RolId == usuario.RolId.Value))
            {
                claves.Add(rp.Permiso.Clave);
            }
        }

        foreach (var up in db.UsuariosPermisos.Include(up => up.Permiso).Where(up => up.UsuarioId == usuarioId))
        {
            claves.Add(up.Permiso.Clave);
        }

        return claves.ToList();
    }
}