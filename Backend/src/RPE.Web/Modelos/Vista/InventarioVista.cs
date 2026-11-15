using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Vista;

public class ExistenciasVista
{
    public int ProductoId { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Categoria { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public decimal Existencia { get; set; }
    public decimal StockMinimo { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal ValorInventario => Existencia * CostoUnitario;
    public bool RequiereReponer => Existencia <= StockMinimo;
}

public class MovimientoVista
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public string Producto { get; set; } = "";
    public TipoMovimientoInventario Tipo { get; set; }
    public decimal Cantidad { get; set; }
    public string Posterior { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Motivo { get; set; } = "";
    public string DocumentoRelacionado { get; set; } = "";
    public string Usuario { get; set; } = "";
}

public class AjusteStockForm
{
    public int ProductoId { get; set; }

    public TipoMovimientoInventario Tipo { get; set; } = TipoMovimientoInventario.Ajuste;

    [Range(0.01, 9999999)]
    public decimal Cantidad { get; set; } = 1;

    [MaxLength(300)]
    public string Motivo { get; set; } = "";

    public string? ProductoNombre { get; set; }
    public decimal ExistenciaActual { get; set; }
}

public class InventarioFisicoVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public DateTime Fecha { get; set; }
    public EstadoDocumento Estado { get; set; }
    public string Usuario { get; set; } = "";
    public string AutorizadoPor { get; set; } = "";
    public DateTime? FechaAutorizacion { get; set; }
    public int Detalles { get; set; }
}

public class InventarioFisicoForm
{
    [Required, MaxLength(20)]
    public string Codigo { get; set; } = "";

    public int CategoriaId { get; set; }

    [MaxLength(300)]
    public string Observaciones { get; set; } = "";
}

public class DetalleConteoVista
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Unidad { get; set; } = "";
    public decimal CantidadSistema { get; set; }
    public decimal CantidadFisica { get; set; }
}