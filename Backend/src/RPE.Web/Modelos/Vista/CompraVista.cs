using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Vista;

public class CompraVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Proveedor { get; set; } = "";
    public string Fecha { get; set; } = "";
    public EstadoDocumento Estado { get; set; }
    public decimal Total { get; set; }
    public MetodoPago MetodoPago { get; set; }
    public string NumeroFactura { get; set; } = "";
    public string Usuario { get; set; } = "";
}

public class DetalleCompraForm
{
    public int ProductoId { get; set; }
    public string Producto { get; set; } = "";

    [Range(0.01, 9999999)]
    public decimal Cantidad { get; set; } = 1;

    [Range(0, 9999999)]
    public decimal PrecioUnitario { get; set; }
}

public class CompraForm
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = "";

    [Required]
    public int ProveedorId { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Now;

    public EstadoDocumento Estado { get; set; } = EstadoDocumento.Pendiente;

    public decimal Descuento { get; set; }

    public decimal Impuesto { get; set; }

    public MetodoPago MetodoPago { get; set; } = MetodoPago.Efectivo;

    [MaxLength(30)]
    public string NumeroFactura { get; set; } = "";

    [MaxLength(300)]
    public string Observaciones { get; set; } = "";

    public List<DetalleCompraForm> Detalles { get; set; } = new();
}