using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Vista;

public class RolVista
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public bool EsSistema { get; set; }
    public bool Activo { get; set; }
    public int CantidadPermisos { get; set; }
    public int CantidadUsuarios { get; set; }
}

public class RolForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre del rol es obligatorio")]
    [MaxLength(80)]
    public string Nombre { get; set; } = "";

    [MaxLength(250)]
    public string Descripcion { get; set; } = "";

    public int[] PermisoIds { get; set; } = Array.Empty<int>();

    public bool Activo { get; set; } = true;
}