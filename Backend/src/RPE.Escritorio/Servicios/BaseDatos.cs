using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;

namespace RPE.Escritorio.Servicios;

public static class BaseDatos
{
    public static string RutaDirectorio
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RPE");

    public static string RutaArchivo => ResolverRuta();

    private static string ResolverRuta()
    {
        var ruta = Environment.GetEnvironmentVariable("RPE_RUTA_BD");
        if (!string.IsNullOrWhiteSpace(ruta) && Path.IsPathRooted(ruta))
        {
            return ruta;
        }

        var directorio = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && directorio != null; i++)
        {
            var candidato = Path.Combine(directorio, "Backend", "src", "RPE.Web", "rpe.db");
            if (File.Exists(candidato))
            {
                return candidato;
            }

            directorio = Path.GetDirectoryName(directorio);
        }

        return Path.Combine(RutaDirectorio, "rpe.db");
    }

    public static DbContextOptions<RpeContext> CrearOpciones()
    {
        var opciones = new DbContextOptionsBuilder<RpeContext>();
        opciones.UseSqlite($"Data Source={RutaArchivo}");
        return opciones.Options;
    }

    public static RpeContext Crear() => new(CrearOpciones());
}