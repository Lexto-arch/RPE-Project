namespace RPE.Web.Modelos.Vista;

public class AuditoriaVista
{
    public int Id { get; set; }
    public string Fecha { get; set; } = "";
    public string Usuario { get; set; } = "";
    public string Accion { get; set; } = "";
    public string Modulo { get; set; } = "";
    public string Entidad { get; set; } = "";
    public int? RegistroId { get; set; }
    public string Detalle { get; set; } = "";
    public string IP { get; set; } = "";
}