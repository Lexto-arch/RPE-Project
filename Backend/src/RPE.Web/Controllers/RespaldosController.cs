using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("respaldos.ver")]
public class RespaldosController : ControladorBase
{
    private readonly RpeContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;

    public RespaldosController(RpeContext db, IWebHostEnvironment env, IConfiguration config)
    {
        _db = db;
        _env = env;
        _config = config;
    }

    private string CarpetaRespaldos()
    {
        var carpeta = Path.Combine(_env.ContentRootPath, "Respaldo");
        Directory.CreateDirectory(carpeta);
        return carpeta;
    }

    public IActionResult Index()
    {
        var archivos = new DirectoryInfo(CarpetaRespaldos())
            .GetFiles("*.db")
            .OrderByDescending(f => f.LastWriteTime)
            .Select(f => new RespaldoVista
            {
                Nombre = f.Name, Fecha = f.LastWriteTime, Tamano = f.Length
            }).ToList();
        ViewBag.Proveedor = _config["BaseDeDatos:Proveedor"] ?? "Sqlite";
        return View(archivos);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("respaldos.crear")]
    public async Task<IActionResult> Crear()
    {
        var proveedor = _config["BaseDeDatos:Proveedor"] ?? "Sqlite";
        string destino;
        if (proveedor == "SqlServer")
        {
            var dbname = _config["ConnectionStrings:RpeSqlServer"]?.Split(';').First(s => s.Contains("Database=")).Split('=')[1] ?? "RPE";
            destino = Path.Combine(CarpetaRespaldos(), $"RPE_{DateTime.Now:yyyyMMdd_HHmmss}_{dbname}.bak");
            await _db.Database.ExecuteSqlRawAsync($"BACKUP DATABASE [{dbname}] TO DISK = {{0}}", destino);
            await Auditoria.RegistrarAsync("Acciones", "Seguridad", "Respaldo", null, $"Respaldo SQL Server creado: {Path.GetFileName(destino)}.");
            TempData["Exito"] = "Respaldo creado.";
            return RedirectToAction("Index");
        }

        var origen = _db.Database.GetDbConnection().ConnectionString
            .Split(';').First(s => s.TrimStart().StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
            .Split('=')[1].Trim();
        if (!Path.IsPathRooted(origen)) origen = Path.Combine(_env.ContentRootPath, origen);
        if (!System.IO.File.Exists(origen))
        {
            TempData["Error"] = "No se encontró el archivo de base de datos.";
            return RedirectToAction("Index");
        }
        destino = Path.Combine(CarpetaRespaldos(), $"RPE_{DateTime.Now:yyyyMMdd_HHmmss}.db");
        System.IO.File.Copy(origen, destino, true);
        await Auditoria.RegistrarAsync("Acciones", "Seguridad", "Respaldo", null, $"Respaldo creado: {Path.GetFileName(destino)}.");
        TempData["Exito"] = "Respaldo creado.";
        return RedirectToAction("Index");
    }

    [PermisoRequerido("respaldos.ver")]
    public IActionResult Descargar(string nombre)
    {
        var ruta = Path.Combine(CarpetaRespaldos(), Path.GetFileName(nombre));
        if (!System.IO.File.Exists(ruta)) return NotFound();
        return PhysicalFile(ruta, "application/octet-stream", nombre);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("respaldos.ver")]
    public async Task<IActionResult> Eliminar(string nombre)
    {
        var ruta = Path.Combine(CarpetaRespaldos(), Path.GetFileName(nombre));
        if (System.IO.File.Exists(ruta))
        {
            System.IO.File.Delete(ruta);
            await Auditoria.RegistrarAsync("Acciones", "Seguridad", "Respaldo", null, $"Respaldo eliminado: {nombre}.");
            TempData["Exito"] = "Respaldo eliminado.";
        }
        return RedirectToAction("Index");
    }
}