using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Documento del expediente digital del empleado.</summary>
public class ExpedienteEmpleado
{
    public int Id { get; set; }

    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public TipoExpediente Tipo { get; set; } = TipoExpediente.Documento;

    [Required, MaxLength(120)]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Ruta del archivo almacenado.</summary>
    [MaxLength(250)]
    public string Archivo { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Observaciones { get; set; } = string.Empty;

    public int UsuarioRegistraId { get; set; }
    public Usuario UsuarioRegistra { get; set; } = null!;

    public DateTime FechaRegistro { get; set; } = DateTime.Now;
}

/// <summary>Registro de cambio salarial de un empleado (historial).</summary>
public class CambioSalarial
{
    public int Id { get; set; }

    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public decimal SalarioAnterior { get; set; }

    public decimal SalarioNuevo { get; set; }

    public DateTime Fecha { get; set; }

    [MaxLength(250)]
    public string Motivo { get; set; } = string.Empty;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
}

/// <summary>Registro de cambio de puesto del empleado (historial laboral).</summary>
public class CambioPuesto
{
    public int Id { get; set; }

    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public int? PuestoAnteriorId { get; set; }
    public Puesto? PuestoAnterior { get; set; }

    public int? PuestoNuevoId { get; set; }
    public Puesto? PuestoNuevo { get; set; }

    public int? DepartamentoAnteriorId { get; set; }
    public Departamento? DepartamentoAnterior { get; set; }

    public int? DepartamentoNuevoId { get; set; }
    public Departamento? DepartamentoNuevo { get; set; }

    public DateTime Fecha { get; set; }

    [MaxLength(250)]
    public string Motivo { get; set; } = string.Empty;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
}