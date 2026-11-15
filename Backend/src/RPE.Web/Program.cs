using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Datos.Semilla;
using RPE.Web.Seguridad;
using RPE.Web.Servicios;

namespace RPE.Web;

public static class Program
{
    private const string ProveedorSqlite = "Sqlite";

    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // ------------------------------------------------------------------
        // Base de datos (relacional). SQLite por defecto; SqlServer configurable.
        // ------------------------------------------------------------------
        var proveedor = builder.Configuration["BaseDeDatos:Proveedor"] ?? ProveedorSqlite;
        var conexion = proveedor == ProveedorSqlite
            ? builder.Configuration.GetConnectionString("RpeSqlite")
            : builder.Configuration.GetConnectionString("RpeSqlServer");

        builder.Services.AddDbContext<RpeContext>(opciones =>
        {
            if (proveedor == ProveedorSqlite)
            {
                opciones.UseSqlite(conexion);
            }
            else
            {
                opciones.UseSqlServer(conexion);
            }
        });

        // ------------------------------------------------------------------
        // Servicios de aplicación
        // ------------------------------------------------------------------
        builder.Services.AddMemoryCache();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<IHttpContextAccessor>(_ => new HttpContextAccessor());
        builder.Services.AddScoped<IServicioContextoUsuario, ServicioContextoUsuario>();
        builder.Services.AddScoped<IPermisoServicio, PermisoServicio>();
        builder.Services.AddScoped<IAutenticacionServicio, AutenticacionServicio>();
        builder.Services.AddScoped<IAuditoriaServicio, AuditoriaServicio>();
        builder.Services.AddScoped<IRegistroErrores, RegistroErrores>();
        builder.Services.AddScoped<IServicioEmpresa, ServicioEmpresa>();
        builder.Services.AddScoped<IServicioNotificaciones, ServicioNotificaciones>();

        // ------------------------------------------------------------------
        // Autenticación por cookies con expiración
        // ------------------------------------------------------------------
        builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(opciones =>
            {
                opciones.LoginPath = "/Cuenta/IniciarSesion";
                opciones.AccessDeniedPath = "/Cuenta/SinPermiso";
                opciones.Cookie.Name = "RPE.Sesion";
                opciones.Cookie.HttpOnly = true;
                opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                opciones.SlidingExpiration = true;
                opciones.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            });

        builder.Services.AddAuthorization();
        builder.Services.AddControllersWithViews()
            .AddJsonOptions(opciones => opciones.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);
        builder.Services.AddRazorPages();

        var app = builder.Build();

        // ------------------------------------------------------------------
        // Aplicar migraciones y sembrar datos iniciales
        // ------------------------------------------------------------------
        using (var ambito = app.Services.CreateScope())
        {
            var db = ambito.ServiceProvider.GetRequiredService<RpeContext>();
            await db.Database.MigrateAsync();
            await SemillaDatos.EjecutarAsync(db);
        }

        // ------------------------------------------------------------------
        // Pipeline HTTP
        // ------------------------------------------------------------------
        app.UseMiddleware<MiddlewareErrores>();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.UseCookiePolicy();
        app.UseAuthentication();
        app.UseAuthorization();

        // Headers de seguridad básicos.
        app.Use(async (contexto, siguiente) =>
        {
            contexto.Response.Headers["X-Content-Type-Options"] = "nosniff";
            contexto.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
            contexto.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            await siguiente();
        });

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Cuenta}/{action=IniciarSesion}/{id?}");

        app.Run();
    }
}

/// <summary>
/// Manejo global de errores: nunca se muestran errores técnicos al usuario.
/// En la API devuelve JSON amigable; en vistas redirige a una página de error.
/// El error técnico siempre se registra internamente.
/// </summary>
public class MiddlewareErrores
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<MiddlewareErrores> _registrador;

    public MiddlewareErrores(RequestDelegate siguiente, ILogger<MiddlewareErrores> registrador)
    {
        _siguiente = siguiente;
        _registrador = registrador;
    }

    public async Task InvokeAsync(HttpContext contexto, IRegistroErrores registroErrores)
    {
        try
        {
            await _siguiente(contexto);
        }
        catch (Exception ex)
        {
            await registroErrores.RegistrarAsync(ex, $"{contexto.Request.Method} {contexto.Request.Path}");
            _registrador.LogError(ex, "Error no controlado en {Metodo} {Ruta}", contexto.Request.Method, contexto.Request.Path);

            if (contexto.Response.HasStarted)
            {
                throw;
            }

            if (contexto.Request.Path.StartsWithSegments("/api"))
            {
                contexto.Response.StatusCode = StatusCodes.Status500InternalServerError;
                contexto.Response.ContentType = "application/json";
                await contexto.Response.WriteAsJsonAsync(new
                {
                    mensaje = "No fue posible procesar la solicitud. Verifique los datos e inténtelo nuevamente."
                });
            }
            else
            {
                contexto.Response.StatusCode = StatusCodes.Status500InternalServerError;
                contexto.Response.Redirect("/Cuenta/Error");
            }
        }
    }
}