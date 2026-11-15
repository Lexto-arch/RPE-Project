using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Puesto de trabajo dentro de un departamento.</summary>
public class Puesto
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    public int DepartamentoId { get; set; }
    public Departamento Departamento { get; set; } = null!;

    public decimal SalarioMinimo { get; set; }

    public decimal SalarioMaximo { get; set; }

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<Empleado> Empleados { get; set; } = new List<Empleado>();
}