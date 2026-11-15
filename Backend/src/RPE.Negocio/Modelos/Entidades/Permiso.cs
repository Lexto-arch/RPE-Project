using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Permiso granular del sistema, ej. "ventas.ver".</summary>
public class Permiso
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Clave { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string Modulo { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Los permisos de sistema no pueden eliminarse.</summary>
    public bool EsSistema { get; set; }

    public ICollection<RolPermiso> Roles { get; set; } = new List<RolPermiso>();
    public ICollection<UsuarioPermiso> Usuarios { get; set; } = new List<UsuarioPermiso>();
}