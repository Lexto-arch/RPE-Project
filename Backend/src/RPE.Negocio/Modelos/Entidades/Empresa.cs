using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Datos de la empresa (configuración empresarial principal).</summary>
public class Empresa
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Logo { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Direccion { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Telefono { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Correo { get; set; } = string.Empty;

    [MaxLength(30)]
    public string NIT { get; set; } = string.Empty;

    /// <summary>Símbolo de moneda, por defecto USD.</summary>
    [MaxLength(10)]
    public string Moneda { get; set; } = "USD";

    [MaxLength(3)]
    public string SimboloMoneda { get; set; } = "$";

    /// <summary>Impuesto porcentual aplicado por defecto (IVA).</summary>
    public decimal ImpuestoPorcentaje { get; set; } = 13m;

    /// <summary>Formato de documento de venta, ej. "FACTURA" o "TICKET".</summary>
    [MaxLength(30)]
    public string FormatoDocumento { get; set; } = "FACTURA";

    [MaxLength(10)]
    public string PrefijoFactura { get; set; } = "FAC";

    public int CorrelativoFactura { get; set; } = 1;

    [MaxLength(10)]
    public string PrefijoTicket { get; set; } = "TKT";

    public int CorrelativoTicket { get; set; } = 1;

    [MaxLength(10)]
    public string PrefijoCompra { get; set; } = "COM";

    public int CorrelativoCompra { get; set; } = 1;

    [MaxLength(2)]
    public string Pais { get; set; } = "SV";

    public bool Activo { get; set; } = true;
}