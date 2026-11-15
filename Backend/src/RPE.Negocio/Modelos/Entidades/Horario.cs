using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>
/// Horario laboral semanal asignado a empleados.
/// Las horas nulas indican descanso ese día.
/// </summary>
public class Horario
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    public TimeSpan? LunesEntrada { get; set; }
    public TimeSpan? LunesSalida { get; set; }
    public TimeSpan? MartesEntrada { get; set; }
    public TimeSpan? MartesSalida { get; set; }
    public TimeSpan? MiercolesEntrada { get; set; }
    public TimeSpan? MiercolesSalida { get; set; }
    public TimeSpan? JuevesEntrada { get; set; }
    public TimeSpan? JuevesSalida { get; set; }
    public TimeSpan? ViernesEntrada { get; set; }
    public TimeSpan? ViernesSalida { get; set; }
    public TimeSpan? SabadoEntrada { get; set; }
    public TimeSpan? SabadoSalida { get; set; }
    public TimeSpan? DomingoEntrada { get; set; }
    public TimeSpan? DomingoSalida { get; set; }

    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    public ICollection<Empleado> Empleados { get; set; } = new List<Empleado>();
}