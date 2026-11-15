using System.Security.Claims;

namespace RPE.Web.Seguridad;

/// <summary>
/// Expone la información del usuario actual (claims) de la solicitud en curso.
/// </summary>
public interface IServicioContextoUsuario
{
    int UsuarioId { get; }
    bool Autenticado { get; }
    string NombreCompleto { get; }
    string NombreUsuario { get; }
    int? RolId { get; }
    string RolNombre { get; }
    int? SucursalId { get; }
    string IP { get; }
}

public class ServicioContextoUsuario : IServicioContextoUsuario
{
    private readonly IHttpContextAccessor _accesor;

    public ServicioContextoUsuario(IHttpContextAccessor accesor)
    {
        _accesor = accesor;
    }

    private ClaimsPrincipal? Principal => _accesor.HttpContext?.User;

    public int UsuarioId
    {
        get
        {
            var valor = Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(valor, out var id) ? id : 0;
        }
    }

    public bool Autenticado => Principal?.Identity?.IsAuthenticated == true;

    public string NombreCompleto => Principal?.FindFirstValue("NombreCompleto") ?? string.Empty;

    public string NombreUsuario => Principal?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    public int? RolId
    {
        get
        {
            var valor = Principal?.FindFirstValue("RolId");
            return int.TryParse(valor, out var id) ? id : null;
        }
    }

    public string RolNombre => Principal?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    public int? SucursalId
    {
        get
        {
            var valor = Principal?.FindFirstValue("SucursalId");
            return int.TryParse(valor, out var id) ? id : null;
        }
    }

    public string IP => _accesor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
}