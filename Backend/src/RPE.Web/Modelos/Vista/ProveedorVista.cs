using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Vista;

public class ProveedorVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Empresa { get; set; } = "";
    public string Contacto { get; set; } = "";
    public string NIT { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Correo { get; set; } = "";
    public int CantidadProductos { get; set; }
    public bool Activo { get; set; }
}

public class ProveedorForm
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = "";

    [Required, MaxLength(120)]
    public string Empresa { get; set; } = "";

    [MaxLength(80)]
    public string Contacto { get; set; } = "";

    [MaxLength(20)]
    public string NIT { get; set; } = "";

    [MaxLength(20)]
    public string Telefono { get; set; } = "";

    [EmailAddress, MaxLength(120)]
    public string Correo { get; set; } = "";

    [MaxLength(250)]
    public string Direccion { get; set; } = "";

    [MaxLength(120)]
    public string CondicionesPago { get; set; } = "";
}