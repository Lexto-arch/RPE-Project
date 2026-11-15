using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Sucursal de la empresa.</summary>
public class Sucursal
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Direccion { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Telefono { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Correo { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Responsable { get; set; } = string.Empty;

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public bool EsPrincipal { get; set; }

    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}