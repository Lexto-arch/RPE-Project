using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>
/// Caja: controla apertura, fondo inicial, ventas, movimientos y cierre.
/// Una vez cerrada no puede modificarse (regla de negocio).
/// </summary>
public class Caja
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public int? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    public DateTime FechaApertura { get; set; }

    public string HoraApertura { get; set; } = string.Empty;

    public decimal FondoInicial { get; set; }

    public decimal TotalVentas { get; set; }

    public decimal TotalEntradas { get; set; }

    public decimal TotalSalidas { get; set; }

    public decimal TotalDevoluciones { get; set; }

    public decimal EfectivoEsperado { get; set; }

    public decimal EfectivoContado { get; set; }

    public decimal Diferencia { get; set; }

    public DateTime? FechaCierre { get; set; }

    public string HoraCierre { get; set; } = string.Empty;

    public EstadoCaja Estado { get; set; } = EstadoCaja.Abierta;

    [MaxLength(300)]
    public string Observaciones { get; set; } = string.Empty;

    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    public ICollection<MovimientoCaja> Movimientos { get; set; } = new List<MovimientoCaja>();
}

/// <summary>Movimiento de entrada o salida de dinero de una caja.</summary>
public class MovimientoCaja
{
    public int Id { get; set; }

    public int CajaId { get; set; }
    public Caja Caja { get; set; } = null!;

    public TipoMovimientoCaja Tipo { get; set; }

    [Required, MaxLength(120)]
    public string Concepto { get; set; } = string.Empty;

    public decimal Monto { get; set; }

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public DateTime Fecha { get; set; } = DateTime.Now;

    [MaxLength(30)]
    public string Referencia { get; set; } = string.Empty;
}