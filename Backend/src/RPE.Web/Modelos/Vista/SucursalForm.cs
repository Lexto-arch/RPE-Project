using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Vista;

public class SucursalForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El código es obligatorio")]
    [MaxLength(20, ErrorMessage = "Máximo 20 caracteres")]
    public string Codigo { get; set; } = "";

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [MaxLength(100)]
    public string Nombre { get; set; } = "";

    [MaxLength(200)]
    public string Direccion { get; set; } = "";

    [MaxLength(30)]
    public string Telefono { get; set; } = "";

    [MaxLength(120)]
    [EmailAddress(ErrorMessage = "Correo inválido")]
    public string Correo { get; set; } = "";

    [MaxLength(80)]
    public string Responsable { get; set; } = "";

    public bool EsPrincipal { get; set; }
}