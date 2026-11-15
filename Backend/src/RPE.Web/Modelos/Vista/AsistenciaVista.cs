namespace RPE.Web.Modelos.Vista;

public class AsistenciaVista
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string Empleado { get; set; } = "";
    public string Departamento { get; set; } = "";
    public DateTime? Entrada { get; set; }
    public DateTime? Salida { get; set; }
    public DateTime? EntradaAlmuerzo { get; set; }
    public DateTime? SalidaAlmuerzo { get; set; }
    public decimal HorasTrabajadas { get; set; }
    public decimal HorasExtras { get; set; }
    public int MinutosRetraso { get; set; }
    public string Metodo { get; set; } = "";
}

public class ResumenAsistencia
{
    public string Empleado { get; set; } = "";
    public decimal Horas { get; set; }
    public decimal Extras { get; set; }
    public int Dias { get; set; }
    public int RetrasosTotalMin { get; set; }
}