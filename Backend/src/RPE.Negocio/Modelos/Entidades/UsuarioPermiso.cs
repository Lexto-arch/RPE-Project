namespace RPE.Web.Modelos.Entidades;

/// <summary>
/// Permiso adicional asignado de forma individual a un usuario.
/// Permite crear accesos personalizados más allá del rol.
/// </summary>
public class UsuarioPermiso
{
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public int PermisoId { get; set; }
    public Permiso Permiso { get; set; } = null!;
}