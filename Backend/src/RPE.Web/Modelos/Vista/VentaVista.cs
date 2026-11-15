using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Vista;

public class VentaVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Cliente { get; set; } = "Consumidor Final";
    public string Fecha { get; set; } = "";
    public EstadoDocumento Estado { get; set; }
    public decimal Total { get; set; }
    public MetodoPago MetodoPago { get; set; }
    public string Usuario { get; set; } = "";
}

public class DetalleVentaForm
{
    public int ProductoId { get; set; }
    [Range(0.01, 9999999)]
    public decimal Cantidad { get; set; } = 1;
    [Range(0, 9999999)]
    public decimal PrecioUnitario { get; set; }
}

public class VentaForm
{
    public int? ClienteId { get; set; }
    public EstadoDocumento Estado { get; set; } = EstadoDocumento.Completada;
    public decimal Descuento { get; set; }
    public MetodoPago MetodoPago { get; set; } = MetodoPago.Efectivo;
    public decimal EfectivoRecibido { get; set; }
    [MaxLength(300)]
    public string Observaciones { get; set; } = "";
    public List<DetalleVentaForm> Detalles { get; set; } = new();
}

public class VentaConsultaForm
{
    public int Id { get; set; }
    public decimal Total { get; set; }
    public decimal Cambio { get; set; }
}

public class ResumenMetodoPagoVista
{
    public MetodoPago MetodoPago { get; set; }
    public int Cantidad { get; set; }
    public decimal Monto { get; set; }
}