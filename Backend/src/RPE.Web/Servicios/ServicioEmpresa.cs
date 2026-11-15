using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;

namespace RPE.Web.Servicios;

/// <summary>
/// Acceso a la configuración empresarial y a las claves de configuración general.
/// La empresa y los correlativos se gestionan aquí de forma centralizada.
/// </summary>
public interface IServicioEmpresa
{
    Empresa Obtener();
    string SimboloMoneda { get; }
    decimal ImpuestoPorcentaje { get; }
    string ObtenerConfiguracion(string clave, string porDefecto = "");
    int ObtenerConfiguracionEntero(string clave, int porDefecto = 0);
    bool ObtenerConfiguracionBooleana(string clave, bool porDefecto = false);
    string ObtenerDirectorioRespaldo();
    Task<Empresa> GuardarAsync(Empresa empresa);
    Task GuardarConfiguracionesAsync(Dictionary<string, string> valores);
    Task<string> SiguienteCorrelativoAsync(string tipo);
    void LimpiarCache();
}

public class ServicioEmpresa : IServicioEmpresa
{
    private readonly RpeContext _db;
    private readonly IMemoryCache _cache;
    private static readonly TimeSpan DuracionCache = TimeSpan.FromMinutes(5);

    public ServicioEmpresa(RpeContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public Empresa Obtener()
    {
        var empresa = _cache.GetOrCreate("empresa:actual", entrada =>
        {
            entrada.SetAbsoluteExpiration(DuracionCache);
            return _db.Empresa.AsNoTracking().FirstOrDefault() ?? new Empresa();
        })!;

        return Copy(empresa);
    }

    private static Empresa Copy(Empresa origen) => new()
    {
        Id = origen.Id,
        Nombre = origen.Nombre,
        Logo = origen.Logo,
        Direccion = origen.Direccion,
        Telefono = origen.Telefono,
        Correo = origen.Correo,
        NIT = origen.NIT,
        Moneda = origen.Moneda,
        SimboloMoneda = origen.SimboloMoneda,
        ImpuestoPorcentaje = origen.ImpuestoPorcentaje,
        FormatoDocumento = origen.FormatoDocumento,
        PrefijoFactura = origen.PrefijoFactura,
        CorrelativoFactura = origen.CorrelativoFactura,
        PrefijoTicket = origen.PrefijoTicket,
        CorrelativoTicket = origen.CorrelativoTicket,
        PrefijoCompra = origen.PrefijoCompra,
        CorrelativoCompra = origen.CorrelativoCompra,
        Pais = origen.Pais,
        Activo = origen.Activo
    };

    public string SimboloMoneda => Obtener().SimboloMoneda;

    public decimal ImpuestoPorcentaje => Obtener().ImpuestoPorcentaje;

    public string ObtenerConfiguracion(string clave, string porDefecto = "")
        => _cache.GetOrCreate($"config:{clave}", entrada =>
        {
            entrada.SetAbsoluteExpiration(DuracionCache);
            return _db.Configuraciones.AsNoTracking().FirstOrDefault(c => c.Clave == clave)?.Valor ?? porDefecto;
        });

    public int ObtenerConfiguracionEntero(string clave, int porDefecto = 0)
        => int.TryParse(ObtenerConfiguracion(clave, porDefecto.ToString()), out var valor) ? valor : porDefecto;

    public bool ObtenerConfiguracionBooleana(string clave, bool porDefecto = false)
        => bool.TryParse(ObtenerConfiguracion(clave, porDefecto.ToString()), out var valor) ? valor : porDefecto;

    public string ObtenerDirectorioRespaldo()
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "Respaldos");
        Directory.CreateDirectory(ruta);
        return ruta;
    }

    public async Task<Empresa> GuardarAsync(Empresa empresa)
    {
        var original = await _db.Empresa.FirstOrDefaultAsync();
        if (original == null)
        {
            empresa.Id = 0;
            _db.Empresa.Add(empresa);
        }
        else
        {
            original.Nombre = empresa.Nombre;
            original.Logo = empresa.Logo;
            original.Direccion = empresa.Direccion;
            original.Telefono = empresa.Telefono;
            original.Correo = empresa.Correo;
            original.NIT = empresa.NIT;
            original.Moneda = empresa.Moneda;
            original.SimboloMoneda = empresa.SimboloMoneda;
            original.ImpuestoPorcentaje = empresa.ImpuestoPorcentaje;
            original.FormatoDocumento = empresa.FormatoDocumento;
            original.PrefijoFactura = empresa.PrefijoFactura;
            original.PrefijoTicket = empresa.PrefijoTicket;
            original.PrefijoCompra = empresa.PrefijoCompra;
            original.Pais = empresa.Pais;
        }

        await _db.SaveChangesAsync();
        _cache.Remove("empresa:actual");
        return Copy(empresa);
    }

    public async Task GuardarConfiguracionesAsync(Dictionary<string, string> valores)
    {
        foreach (var (clave, valor) in valores)
        {
            var config = await _db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == clave);
            if (config == null)
            {
                _db.Configuraciones.Add(new Configuracion { Clave = clave, Valor = valor, Grupo = "General" });
            }
            else
            {
                config.Valor = valor;
            }

            _cache.Remove($"config:{clave}");
        }

        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// Genera y consume el siguiente correlativo de documento:
    /// PRE (factura), TKT (ticket), COM (compra).
    /// </summary>
    public async Task<string> SiguienteCorrelativoAsync(string tipo)
    {
        var empresa = await _db.Empresa.FirstOrDefaultAsync();
        if (empresa == null)
        {
            return string.Empty;
        }

        string prefijo;
        switch (tipo.ToUpperInvariant())
        {
            case "FACTURA":
                prefijo = empresa.PrefijoFactura;
                empresa.CorrelativoFactura++;
                break;
            case "TICKET":
                prefijo = empresa.PrefijoTicket;
                empresa.CorrelativoTicket++;
                break;
            default:
                prefijo = empresa.PrefijoCompra;
                empresa.CorrelativoCompra++;
                break;
        }

        int numero = tipo.ToUpperInvariant() switch
        {
            "FACTURA" => empresa.CorrelativoFactura,
            "TICKET" => empresa.CorrelativoTicket,
            _ => empresa.CorrelativoCompra
        };

        await _db.SaveChangesAsync();
        _cache.Remove("empresa:actual");

        return $"{prefijo}-{numero:D6}";
    }

    public void LimpiarCache()
    {
        _cache.Remove("empresa:actual");
    }
}