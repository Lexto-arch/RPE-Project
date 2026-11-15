namespace RPE.Web.Modelos.Vista;

/// <summary>Página de error amigable (sin detalles técnicos).</summary>
public class ErrorViewModel
{
    public int? StatusCode { get; set; }
    public string Mensaje { get; set; } = "Ocurrió un error inesperado.";
}

/// <summary>Resultado paginado para reducir la carga de registros.</summary>
public interface IPaginaResultado
{
    int Pagina { get; }
    int TamanoPagina { get; }
    int TotalRegistros { get; }
    int TotalPaginas { get; }
    string Busqueda { get; }
}

public class PaginaResultado<T> : IPaginaResultado where T : class
{
    public List<T> Lista { get; set; } = new();
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = 50;
    public int TotalRegistros { get; set; }
    public int TotalPaginas => TamanoPagina > 0 ? (int)Math.Ceiling(TotalRegistros / (double)TamanoPagina) : 0;
    public string Busqueda { get; set; } = string.Empty;
    public bool TieneAnterior => Pagina > 1;
    public bool TieneSiguiente => Pagina < TotalPaginas;
}