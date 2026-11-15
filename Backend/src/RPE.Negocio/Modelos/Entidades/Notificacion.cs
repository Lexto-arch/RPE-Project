using System.ComponentModel.DataAnnotations;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Web.Modelos.Entidades;

/// <summary>Notificación del sistema dirigida a un usuario o global.</summary>
public class Notificacion
{
    public int Id { get; set; }

    /// <summary>Destinatario; si es nulo, es una notificación global.</summary>
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    [Required, MaxLength(150)]
    public string Titulo { get; set; } = string.Empty;

    [MaxLength(400)]
    public string Mensaje { get; set; } = string.Empty;

    public TipoNotificacion Tipo { get; set; } = TipoNotificacion.Informacion;

    /// <summary>Ruta interna relacionada, ej. "/Inventario/Productos".</summary>
    public string Enlace { get; set; } = string.Empty;

    public bool Leida { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.Now;
}