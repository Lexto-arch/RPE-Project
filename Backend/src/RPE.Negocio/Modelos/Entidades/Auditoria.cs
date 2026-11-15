using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Registro de auditoría de operaciones críticas.</summary>
public class Auditoria
{
    public int Id { get; set; }

    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    [MaxLength(60)]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Accion { get; set; } = string.Empty;

    [MaxLength(60)]
    public string Modulo { get; set; } = string.Empty;

    [MaxLength(60)]
    public string Entidad { get; set; } = string.Empty;

    public int? RegistroId { get; set; }

    /// <summary>Detalle legible de la operación, ej. "ELIMINÓ PRODUCTO: Mouse Logitech".</summary>
    public string Detalle { get; set; } = string.Empty;

    /// <summary>Valor anterior del registro (JSON opcional).</summary>
    public string ValorAnterior { get; set; } = string.Empty;

    /// <summary>Valor nuevo del registro (JSON opcional).</summary>
    public string ValorNuevo { get; set; } = string.Empty;

    [MaxLength(45)]
    public string IP { get; set; } = string.Empty;

    public DateTime Fecha { get; set; } = DateTime.Now;
}

/// <summary>Registro interno de errores técnicos (nunca se muestran al usuario).</summary>
public class LogError
{
    public int Id { get; set; }

    public string Mensaje { get; set; } = string.Empty;

    public string Excepcion { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Origen { get; set; } = string.Empty;

    public string Traza { get; set; } = string.Empty;

    public int? UsuarioId { get; set; }

    [MaxLength(45)]
    public string IP { get; set; } = string.Empty;

    public DateTime Fecha { get; set; } = DateTime.Now;
}