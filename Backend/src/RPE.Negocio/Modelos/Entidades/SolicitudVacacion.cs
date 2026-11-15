using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Solicitud de vacaciones de un empleado.</summary>
public class SolicitudVacacion
{
    public int Id { get; set; }

    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public DateTime FechaInicio { get; set; }

    public DateTime FechaFin { get; set; }

    public decimal DiasSolicitados { get; set; }

    /// <summary>Días disponibles del empleado al momento de la solicitud.</summary>
    public decimal DiasDisponibles { get; set; }

    [MaxLength(300)]
    public string Motivo { get; set; } = string.Empty;

    public EstadoSolicitud Estado { get; set; } = EstadoSolicitud.Pendiente;

    public int? UsuarioApruebaId { get; set; }
    public Usuario? UsuarioAprueba { get; set; }

    public DateTime? FechaAprobacion { get; set; }

    [MaxLength(200)]
    public string Observaciones { get; set; } = string.Empty;

    public int CreadaPorId { get; set; }
    public Usuario CreadaPor { get; set; } = null!;

    public DateTime FechaCreacion { get; set; } = DateTime.Now;
}