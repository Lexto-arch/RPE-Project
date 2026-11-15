using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Vista;

public class ClienteVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string DuiNit { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Correo { get; set; } = "";
    public string TipoCliente { get; set; } = "";
    public int CantidadVentas { get; set; }
    public decimal TotalCompras { get; set; }
    public bool Activo { get; set; }
}

public class ClienteForm
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = "";

    [Required, MaxLength(120)]
    public string Nombre { get; set; } = "";

    [MaxLength(20)]
    public string DuiNit { get; set; } = "";

    [MaxLength(20)]
    public string Telefono { get; set; } = "";

    [EmailAddress, MaxLength(120)]
    public string Correo { get; set; } = "";

    [MaxLength(250)]
    public string Direccion { get; set; } = "";

    [MaxLength(40)]
    public string TipoCliente { get; set; } = "Consumidor Final";
}