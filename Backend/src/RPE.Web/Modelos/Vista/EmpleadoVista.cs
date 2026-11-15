using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Vista;

public class EmpleadoVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string NombreCompleto { get; set; } = "";
    public string Dui { get; set; } = "";
    public string Departamento { get; set; } = "";
    public string Puesto { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Correo { get; set; } = "";
    public DateTime FechaContratacion { get; set; }
    public decimal SalarioBase { get; set; }
    public string? Supervisor { get; set; }
    public EstadoEmpleado Estado { get; set; }
}

public class EmpleadoForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El código es obligatorio")]
    [MaxLength(20)]
    public string Codigo { get; set; } = "";

    [MaxLength(12)]
    public string? Dui { get; set; }

    [Required(ErrorMessage = "Los nombres son obligatorios")]
    [MaxLength(60)]
    public string Nombres { get; set; } = "";

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    [MaxLength(60)]
    public string Apellidos { get; set; } = "";

    public DateTime FechaNacimiento { get; set; } = new DateTime(1990, 1, 1);

    [MaxLength(20)]
    public string? Genero { get; set; }

    [MaxLength(20)]
    public string? EstadoCivil { get; set; }

    [MaxLength(20)]
    public string? Telefono { get; set; }

    [MaxLength(120)]
    [EmailAddress(ErrorMessage = "Correo inválido")]
    public string? Correo { get; set; }

    [MaxLength(250)]
    public string? Direccion { get; set; }

    [MaxLength(80)]
    public string? ContactoEmergenciaNombre { get; set; }

    [MaxLength(20)]
    public string? ContactoEmergenciaTelefono { get; set; }

    [Required]
    public int DepartamentoId { get; set; }

    [Required]
    public int PuestoId { get; set; }

    public DateTime FechaContratacion { get; set; } = DateTime.Today;

    public TipoContrato TipoContrato { get; set; } = TipoContrato.TiempoIndefinido;

    public TipoJornada Jornada { get; set; } = TipoJornada.TiempoCompleto;

    [Range(0, double.MaxValue, ErrorMessage = "Salario inválido")]
    public decimal SalarioBase { get; set; }

    public int? SupervisorId { get; set; }
    public int? UsuarioId { get; set; }
    public int? HorarioId { get; set; }

    public EstadoEmpleado Estado { get; set; } = EstadoEmpleado.Activo;

    public string? MotivoCambioSalarial { get; set; }
}

public class CambioPuestoForm
{
    public int EmpleadoId { get; set; }
    public int PuestoNuevoId { get; set; }
    public int DepartamentoNuevoId { get; set; }
    public string Motivo { get; set; } = "";
}