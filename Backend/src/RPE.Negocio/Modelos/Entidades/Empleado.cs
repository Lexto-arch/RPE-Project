using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Empleado de la organización.</summary>
public class Empleado
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [MaxLength(12)]
    public string Dui { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string Nombres { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string Apellidos { get; set; } = string.Empty;

    public DateTime FechaNacimiento { get; set; }

    [MaxLength(20)]
    public string Genero { get; set; } = string.Empty;

    [MaxLength(20)]
    public string EstadoCivil { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Foto { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Telefono { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Correo { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Direccion { get; set; } = string.Empty;

    [MaxLength(80)]
    public string ContactoEmergenciaNombre { get; set; } = string.Empty;

    [MaxLength(20)]
    public string ContactoEmergenciaTelefono { get; set; } = string.Empty;

    public int DepartamentoId { get; set; }
    public Departamento Departamento { get; set; } = null!;

    public int PuestoId { get; set; }
    public Puesto Puesto { get; set; } = null!;

    public DateTime FechaContratacion { get; set; }

    public TipoContrato TipoContrato { get; set; } = TipoContrato.TiempoIndefinido;

    public TipoJornada Jornada { get; set; } = TipoJornada.TiempoCompleto;

    public decimal SalarioBase { get; set; }

    /// <summary>Supervisor directo (otro empleado).</summary>
    public int? SupervisorId { get; set; }
    public Empleado? Supervisor { get; set; }

    public EstadoEmpleado Estado { get; set; } = EstadoEmpleado.Activo;

    /// <summary>Usuario del sistema vinculado (opcional).</summary>
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    /// <summary>Horario asignado.</summary>
    public int? HorarioId { get; set; }
    public Horario? Horario { get; set; }

    public EstadoRegistro EstadoRegistro { get; set; } = EstadoRegistro.Activo;

    public ICollection<Asistencia> Asistencias { get; set; } = new List<Asistencia>();
    public ICollection<SolicitudVacacion> Vacaciones { get; set; } = new List<SolicitudVacacion>();
    public ICollection<PermisoEmpleado> Permisos { get; set; } = new List<PermisoEmpleado>();
    public ICollection<ExpedienteEmpleado> Expediente { get; set; } = new List<ExpedienteEmpleado>();
    public ICollection<CambioSalarial> CambiosSalariales { get; set; } = new List<CambioSalarial>();
    public ICollection<CambioPuesto> CambiosPuesto { get; set; } = new List<CambioPuesto>();
}