namespace RPE.Web.Modelos.Entidades;

/// <summary>Asignación de un permiso a un rol.</summary>
public class RolPermiso
{
    public int RolId { get; set; }
    public Rol Rol { get; set; } = null!;

    public int PermisoId { get; set; }
    public Permiso Permiso { get; set; } = null!;
}