using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Compra a un proveedor; al recibirse aumenta las existencias.</summary>
public class Compra
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    public int ProveedorId { get; set; }
    public Proveedor Proveedor { get; set; } = null!;

    public DateTime Fecha { get; set; } = DateTime.Now;

    public EstadoDocumento Estado { get; set; } = EstadoDocumento.Pendiente;

    public decimal Subtotal { get; set; }

    public decimal Descuento { get; set; }

    public decimal Impuesto { get; set; }

    public decimal Total { get; set; }

    public MetodoPago MetodoPago { get; set; } = MetodoPago.Efectivo;

    [MaxLength(30)]
    public string NumeroFactura { get; set; } = string.Empty;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public int? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    [MaxLength(300)]
    public string Observaciones { get; set; } = string.Empty;

    public int? AnuladaPorId { get; set; }
    public Usuario? AnuladaPor { get; set; }

    [MaxLength(300)]
    public string MotivoAnulacion { get; set; } = string.Empty;

    public DateTime? FechaAnulacion { get; set; }

    public ICollection<DetalleCompra> Detalles { get; set; } = new List<DetalleCompra>();
}

/// <summary>Detalle de una compra.</summary>
public class DetalleCompra
{
    public int Id { get; set; }

    public int CompraId { get; set; }
    public Compra Compra { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public decimal Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal CostoTotal => Cantidad * PrecioUnitario;
}