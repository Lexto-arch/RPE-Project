using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Permiso o ausencia registrado para un empleado.</summary>
public class PermisoEmpleado
{
    public int Id { get; set; }

    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public TipoPermisoEmpleado Tipo { get; set; } = TipoPermisoEmpleado.Personal;

    public DateTime Fecha { get; set; }

    public TimeSpan? Hora { get; set; }

    [MaxLength(300)]
    public string Motivo { get; set; } = string.Empty;

    /// <summary>Ruta del documento adjunto (opcional).</summary>
    [MaxLength(250)]
    public string DocumentoAdjunto { get; set; } = string.Empty;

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