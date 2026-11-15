using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Vista;

public class UsuarioVista
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string NombreUsuario { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string? Rol { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public bool EsSuperadministrador { get; set; }
    public bool EstaBloqueado { get; set; }
    public bool DebeCambiarContrasena { get; set; }
    public bool Activo { get; set; }
}

public class UsuarioForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Los nombres son obligatorios")]
    [Display(Name = "Nombres")]
    [MaxLength(60)]
    public string Nombres { get; set; } = "";

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    [Display(Name = "Apellidos")]
    [MaxLength(60)]
    public string Apellidos { get; set; } = "";

    [Required(ErrorMessage = "El nombre de usuario es obligatorio")]
    [Display(Name = "Nombre de usuario")]
    [MaxLength(50)]
    public string NombreUsuario { get; set; } = "";

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "Correo electrónico inválido")]
    [Display(Name = "Correo electrónico")]
    [MaxLength(120)]
    public string Correo { get; set; } = "";

    [Display(Name = "Contraseña")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
    public string? Contrasena { get; set; }

    public int? RolId { get; set; }

    public int? SucursalId { get; set; }

    public int[] PermisosAdicionales { get; set; } = Array.Empty<int>();

    public bool EsSuperadministrador { get; set; }

    public bool Activo { get; set; } = true;
}