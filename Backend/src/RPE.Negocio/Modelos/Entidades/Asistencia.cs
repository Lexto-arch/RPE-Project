using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Entidades;

/// <summary>
/// Registro de asistencia diaria de un empleado:
/// entrada, salida, entrada/regreso de almuerzo, horas trabajadas, extras y retrasos.
/// </summary>
public class Asistencia
{
    public int Id { get; set; }

    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public DateOnly Fecha { get; set; }

    public DateTime? Entrada { get; set; }

    public DateTime? Salida { get; set; }

    public DateTime? EntradaAlmuerzo { get; set; }

    public DateTime? SalidaAlmuerzo { get; set; }

    /// <summary>Horas trabajadas calculadas.</summary>
    public decimal HorasTrabajadas { get; set; }

    public decimal HorasExtras { get; set; }

    /// <summary>Minutos de llegada tardía.</summary>
    public int MinutosRetraso { get; set; }

    /// <summary>Método con el que se marcó: PIN, QR, Usuario.</summary>
    [MaxLength(20)]
    public string Metodo { get; set; } = "Usuario";

    /// <summary>Usuario que registró el marcaje (para marcaje manual).</summary>
    public int? MarcadoPorId { get; set; }
    public Usuario? MarcadoPor { get; set; }

    public bool EsPlanificado { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.Now;
}

/// <summary>Código PIN de marcaje rápido asignado a un empleado para asistencia.</summary>
public class PinEmpleado
{
    public int Id { get; set; }

    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    /// <summary>PIN cifrado; en esta versión se guarda con hash.</summary>
    public string Pin { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    public DateTime CreadoEl { get; set; } = DateTime.Now;
}