using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Vista;

public class CajaVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Usuario { get; set; } = "";
    public string FechaApertura { get; set; } = "";
    public decimal FondoInicial { get; set; }
    public decimal TotalVentas { get; set; }
    public decimal EfectivoEsperado { get; set; }
    public EstadoCaja Estado { get; set; }
}

public class AbrirCajaForm
{
    [Required, MaxLength(20)]
    public string Codigo { get; set; } = "";

    public int SucursalId { get; set; }

    [Range(0, 9999999)]
    public decimal FondoInicial { get; set; }

    [MaxLength(300)]
    public string Observaciones { get; set; } = "";
}

public class MovimientoCajaForm
{
    public TipoMovimientoCaja Tipo { get; set; } = TipoMovimientoCaja.Entrada;

    [Required, MaxLength(120)]
    public string Concepto { get; set; } = "";

    [Range(0.01, 9999999)]
    public decimal Monto { get; set; }

    [MaxLength(30)]
    public string Referencia { get; set; } = "";
}

public class CerrarCajaForm
{
    public int CajaId { get; set; }

    [Range(0, 9999999)]
    public decimal EfectivoContado { get; set; }

    [MaxLength(300)]
    public string ObservacionesCierre { get; set; } = "";
}