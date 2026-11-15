using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Vista;

public class SolicitudVacacionVista
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string Empleado { get; set; } = "";
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public decimal DiasSolicitados { get; set; }
    public decimal DiasDisponibles { get; set; }
    public string Motivo { get; set; } = "";
    public EstadoSolicitud Estado { get; set; }
    public string CreadaPor { get; set; } = "";
    public DateTime FechaCreacion { get; set; }
}

public class SolicitudVacacionForm
{
    [Required]
    public int EmpleadoId { get; set; }
    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public DateTime FechaFin { get; set; } = DateTime.Today;
    [MaxLength(300)]
    public string Motivo { get; set; } = "";
}

public class PermisoEmpleadoVista
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string Empleado { get; set; } = "";
    public TipoPermisoEmpleado Tipo { get; set; }
    public DateTime Fecha { get; set; }
    public TimeSpan? Hora { get; set; }
    public string Motivo { get; set; } = "";
    public EstadoSolicitud Estado { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class PermisoEmpleadoForm
{
    [Required]
    public int EmpleadoId { get; set; }

    public TipoPermisoEmpleado Tipo { get; set; } = TipoPermisoEmpleado.Personal;

    public DateTime Fecha { get; set; } = DateTime.Today;

    public TimeSpan? Hora { get; set; }

    [MaxLength(300)]
    public string Motivo { get; set; } = "";
}