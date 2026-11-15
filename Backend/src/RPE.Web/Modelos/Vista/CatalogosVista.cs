namespace RPE.Web.Modelos.Vista;

public class BaseCatalogoForm
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
}

public class DepartamentoVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int CantidadEmpleados { get; set; }
    public int CantidadPuestos { get; set; }
    public bool Activo { get; set; }
}

public class DepartamentoForm : BaseCatalogoForm { }

public class PuestoVista
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Departamento { get; set; } = "";
    public decimal SalarioMinimo { get; set; }
    public decimal SalarioMaximo { get; set; }
    public int CantidadEmpleados { get; set; }
    public bool Activo { get; set; }
}

public class PuestoForm
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int DepartamentoId { get; set; }
    public decimal SalarioMinimo { get; set; }
    public decimal SalarioMaximo { get; set; }
}

public class HorarioVista
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int EmpleadosAsignados { get; set; }
    public bool Activo { get; set; }
}

public class HorarioForm
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";

    public TimeSpan? LunesEntrada { get; set; } public TimeSpan? LunesSalida { get; set; }
    public TimeSpan? MartesEntrada { get; set; } public TimeSpan? MartesSalida { get; set; }
    public TimeSpan? MiercolesEntrada { get; set; } public TimeSpan? MiercolesSalida { get; set; }
    public TimeSpan? JuevesEntrada { get; set; } public TimeSpan? JuevesSalida { get; set; }
    public TimeSpan? ViernesEntrada { get; set; } public TimeSpan? ViernesSalida { get; set; }
    public TimeSpan? SabadoEntrada { get; set; } public TimeSpan? SabadoSalida { get; set; }
    public TimeSpan? DomingoEntrada { get; set; } public TimeSpan? DomingoSalida { get; set; }
}