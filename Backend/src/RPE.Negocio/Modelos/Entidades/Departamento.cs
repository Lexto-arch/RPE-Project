using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Departamento o área de la organización.</summary>
public class Departamento
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Responsable del departamento (empleado).</summary>
    public int? ResponsableId { get; set; }
    public Empleado? Responsable { get; set; }

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<Empleado> Empleados { get; set; } = new List<Empleado>();
    public ICollection<Puesto> Puestos { get; set; } = new List<Puesto>();
}