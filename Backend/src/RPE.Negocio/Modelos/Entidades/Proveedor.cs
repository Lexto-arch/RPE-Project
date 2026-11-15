using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Proveedor de productos.</summary>
public class Proveedor
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Empresa { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Contacto { get; set; } = string.Empty;

    [MaxLength(20)]
    public string NIT { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Telefono { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Correo { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Direccion { get; set; } = string.Empty;

    /// <summary>Condiciones de pago acordadas, ej. "Crédito 30 días".</summary>
    [MaxLength(120)]
    public string CondicionesPago { get; set; } = string.Empty;

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    public ICollection<Compra> Compras { get; set; } = new List<Compra>();
}