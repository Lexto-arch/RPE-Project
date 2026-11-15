using System.ComponentModel.DataAnnotations;

namespace RPE.Web.Modelos.Entidades;

/// <summary>
/// Configuración general del sistema en pares clave/valor.
/// Ej.: vacaciones.dias_por_anio, seguridad.intentos_maximos, sesion.minutos_inactividad.
/// </summary>
public class Configuracion
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Clave { get; set; } = string.Empty;

    public string Valor { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Grupo { get; set; } = string.Empty;
}