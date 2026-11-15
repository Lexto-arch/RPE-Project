using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Usuario del sistema con acceso autenticado.</summary>
public class Usuario
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Nombres { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string Apellidos { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Hash de la contraseña (nunca se almacena en texto plano).</summary>
    public string HashContrasena { get; set; } = string.Empty;

    /// <summary>Salt aleatoria usada en el hash de la contraseña.</summary>
    public string SaltContrasena { get; set; } = string.Empty;

    public int? RolId { get; set; }
    public Rol? Rol { get; set; }

    /// <summary>Sucursal a la que pertenece el usuario (opcional).</summary>
    public int? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    public EstadoUsuario Estado { get; set; } = EstadoUsuario.Activo;

    public int IntentosFallidos { get; set; }

    public DateTime? BloqueoHasta { get; set; }

    public DateTime? UltimoAcceso { get; set; }

    /// <summary>Indica si debe cambiar la contraseña en el siguiente inicio de sesión.</summary>
    public bool DebeCambiarContrasena { get; set; }

    /// <summary>Acceso total, sin restricciones de permisos.</summary>
    public bool EsSuperadministrador { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    public EstadoRegistro EstadoRegistro { get; set; } = EstadoRegistro.Activo;

    public ICollection<UsuarioPermiso> PermisosAdicionales { get; set; } = new List<UsuarioPermiso>();
    public ICollection<Notificacion> Notificaciones { get; set; } = new List<Notificacion>();
}