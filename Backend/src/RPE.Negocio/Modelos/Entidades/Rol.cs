using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Rol o perfil de acceso que agrupa permisos.</summary>
public class Rol
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Los roles de sistema (Superadministrador) no pueden eliminarse.</summary>
    public bool EsSistema { get; set; }

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<RolPermiso> Permisos { get; set; } = new List<RolPermiso>();
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}