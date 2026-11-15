using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Categoría de productos, configurable.</summary>
public class Categoria
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
}

/// <summary>Marca de productos.</summary>
public class Marca
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
}

/// <summary>Unidad de medida de productos.</summary>
public class UnidadMedida
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(10)]
    public string Simbolo { get; set; } = string.Empty;

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
}