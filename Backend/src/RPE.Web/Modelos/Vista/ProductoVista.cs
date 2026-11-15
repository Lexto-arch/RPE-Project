using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Entidades;

namespace RPE.Web.Modelos.Vista;

public class ProductoVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Categoria { get; set; } = "";
    public string? Marca { get; set; }
    public string UnidadMedida { get; set; } = "";
    public decimal PrecioCompra { get; set; }
    public decimal PrecioVenta { get; set; }
    public decimal Existencia { get; set; }
    public decimal StockMinimo { get; set; }
    public bool Activo { get; set; }
    public bool RequiereReponer { get; set; }
    public decimal ValorInventario => Existencia * PrecioCompra;
    public ICollection<MovimientoInventario>? Movimientos { get; set; }
}

public class ProductoForm
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = "";

    [MaxLength(40)]
    public string SKU { get; set; } = "";

    [MaxLength(40)]
    public string CodigoBarras { get; set; } = "";

    [Required, MaxLength(120)]
    public string Nombre { get; set; } = "";

    [MaxLength(300)]
    public string Descripcion { get; set; } = "";

    [Required]
    public int CategoriaId { get; set; }

    public int? MarcaId { get; set; }

    public int? ProveedorId { get; set; }

    public decimal PrecioCompra { get; set; }

    public decimal PrecioVenta { get; set; }

    public decimal StockMinimo { get; set; }

    public decimal StockMaximo { get; set; }

    [Required]
    public int UnidadMedidaId { get; set; }

    [MaxLength(250)]
    public string Foto { get; set; } = "";
}