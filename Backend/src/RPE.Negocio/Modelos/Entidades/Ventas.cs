using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Cliente de la organización.</summary>
public class Cliente
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(20)]
    public string DuiNit { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Telefono { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Correo { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Direccion { get; set; } = string.Empty;

    [MaxLength(40)]
    public string TipoCliente { get; set; } = "Consumidor Final";

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
}

/// <summary>Venta realizada; una venta completada reduce el inventario.</summary>
public class Venta
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Cliente; nulo = consumidor final.</summary>
    public int? ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    public EstadoDocumento Estado { get; set; } = EstadoDocumento.Completada;

    public decimal Subtotal { get; set; }

    public decimal Descuento { get; set; }

    public decimal Impuesto { get; set; }

    public decimal Total { get; set; }

    public decimal EfectivoRecibido { get; set; }

    public decimal Cambio { get; set; }

    public MetodoPago MetodoPago { get; set; } = MetodoPago.Efectivo;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    /// <summary>Caja en la que se registró la venta.</summary>
    public int? CajaId { get; set; }
    public Caja? Caja { get; set; }

    public int? AnuladaPorId { get; set; }
    public Usuario? AnuladaPor { get; set; }

    [MaxLength(300)]
    public string MotivoAnulacion { get; set; } = string.Empty;

    public DateTime? FechaAnulacion { get; set; }

    public int? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    [MaxLength(300)]
    public string Observaciones { get; set; } = string.Empty;

    public ICollection<DetalleVenta> Detalles { get; set; } = new List<DetalleVenta>();
}

/// <summary>Detalle de una venta.</summary>
public class DetalleVenta
{
    public int Id { get; set; }

    public int VentaId { get; set; }
    public Venta Venta { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public decimal Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal Descuento { get; set; }

    public decimal Subtotal { get; set; }

    public decimal Impuesto { get; set; }

    public decimal TotalLinea { get; set; }
}