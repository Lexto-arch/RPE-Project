using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Datos;
using RPE.Web.Datos.Semilla;

namespace RPE.Escritorio;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var directorioDb = Path.GetDirectoryName(BaseDatos.RutaArchivo);
        if (!string.IsNullOrEmpty(directorioDb))
        {
            Directory.CreateDirectory(directorioDb);
        }

        using (var db = new RpeContext(BaseDatos.CrearOpciones()))
        {
            db.Database.Migrate();
            SemillaDatos.EjecutarAsync(db).GetAwaiter().GetResult();
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new FormLogin());
    }
}