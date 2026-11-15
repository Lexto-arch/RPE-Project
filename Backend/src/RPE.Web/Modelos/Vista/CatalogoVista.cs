using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Vista;

public class CatalogoVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int CantidadProductos { get; set; }
    public bool Activo { get; set; }
}

public class CatalogoForm
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = "";

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = "";

    [MaxLength(250)]
    public string Descripcion { get; set; } = "";
}