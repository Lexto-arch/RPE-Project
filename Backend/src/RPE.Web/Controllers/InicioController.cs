using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

/// <summary>Página principal (dashboard) con indicadores y alertas.</summary>
public class InicioController : ControladorBase
{
    private readonly RpeContext _db;

    public InicioController(RpeContext db)
    {
        _db = db;
    }

    [PermisoRequerido("dashboard.ver")]
    public async Task<IActionResult> Panel()
    {
        var hoy = DateTime.Today;
        var desde = hoy.AddDays(-6);

        var ventasHoy = await _db.Ventas
            .Where(v => v.Fecha.Date == hoy && v.Estado == EstadoDocumento.Completada)
            .ToListAsync();

        var comprasHoy = await _db.Compras
            .Where(c => c.Fecha.Date == hoy && c.Estado == EstadoDocumento.Recibida)
            .ToListAsync();

        var ventas7Dias = await _db.Ventas
            .Where(v => v.Fecha.Date >= desde && v.Fecha.Date <= hoy && v.Estado == EstadoDocumento.Completada)
            .ToListAsync();

        var grafico = ventas7Dias
            .GroupBy(v => v.Fecha.Date)
            .Select(g => new VentaDiaria { Fecha = g.Key, Total = g.Sum(x => x.Total), Cantidad = g.Count() })
            .ToList();

        // Llena los días faltantes con ceros.
        var dias = Enumerable.Range(0, 7).Select(i => desde.AddDays(i)).ToList();
        var ventasGrafico = dias.Select(d => new VentaDiaria
        {
            Fecha = d,
            Total = grafico.FirstOrDefault(g => g.Fecha == d)?.Total ?? 0,
            Cantidad = grafico.FirstOrDefault(g => g.Fecha == d)?.Cantidad ?? 0
        }).ToList();

        var productos = await _db.Productos
            .Where(p => p.Estado == EstadoRegistro.Activo)
            .ToListAsync();

        var empleadosActivos = await _db.Empleados.CountAsync(e => e.Estado == EstadoEmpleado.Activo);

        var alertas = new List<Alerta>();

        var stockBajo = productos.Where(p => p.StockMinimo > 0 && p.Existencia > 0 && p.Existencia <= p.StockMinimo).ToList();
        var stockCritico = productos.Where(p => p.StockMinimo > 0 && p.Existencia <= 0).ToList();
        var sinExistencia = productos.Where(p => p.Existencia <= 0 && p.StockMinimo == 0).ToList();

        foreach (var p in stockCritico.Take(5))
        {
            alertas.Add(new Alerta { Tipo = "critico", Mensaje = $"Producto sin existencia: {p.Nombre} ({p.Codigo})", Enlace = "/Productos" });
        }
        foreach (var p in stockBajo.Take(5))
        {
            alertas.Add(new Alerta { Tipo = "bajo", Mensaje = $"Stock bajo en: {p.Nombre} — quedan {p.Existencia}", Enlace = "/Inventario" });
        }

        var solicitudesPendientes = await _db.SolicitudesVacaciones.CountAsync(s => s.Estado == EstadoSolicitud.Pendiente)
            + await _db.PermisosEmpleados.CountAsync(s => s.Estado == EstadoSolicitud.Pendiente);
        if (solicitudesPendientes > 0)
        {
            alertas.Add(new Alerta { Tipo = "pendiente", Mensaje = $"{solicitudesPendientes} solicitudes pendientes de aprobación", Enlace = "/Vacaciones" });
        }

        var cajasAbiertas = await _db.Cajas.CountAsync(c => c.Estado == EstadoCaja.Abierta);
        if (cajasAbiertas > 0)
        {
            alertas.Add(new Alerta { Tipo = "caja", Mensaje = $"{cajasAbiertas} caja(s) pendiente(s) de cierre", Enlace = "/Cajas" });
        }

        var ausentesHoy = await _db.Empleados
            .Where(e => e.Estado == EstadoEmpleado.Activo &&
                        !_db.Asistencias.Any(a => a.EmpleadoId == e.Id && a.Fecha == DateOnly.FromDateTime(hoy)))
            .CountAsync();
        if (ausentesHoy > 0)
        {
            alertas.Add(new Alerta { Tipo = "ausencia", Mensaje = $"{ausentesHoy} empleados sin registro hoy", Enlace = "/Asistencia" });
        }

        ViewBag.Empresa = ServicioEmpresa.Obtener();
        ViewBag.Simbolo = ServicioEmpresa.SimboloMoneda;

        return View(new PanelResumen
        {
            VentasHoy = ventasHoy.Sum(v => v.Total),
            ComprasHoy = comprasHoy.Sum(c => c.Total),
            CantidadVentasHoy = ventasHoy.Count,
            Productos = productos.Count,
            StockBajo = stockBajo.Count + stockCritico.Count,
            EmpleadosActivos = empleadosActivos,
            Clientes = await _db.Clientes.CountAsync(c => c.Estado == EstadoRegistro.Activo),
            Ventas7Dias = ventasGrafico,
            Alertas = alertas,
            VentasPorMetodoPago = ventas7Dias
                .GroupBy(v => v.MetodoPago)
                .Select(g => new MetodoResumen { Metodo = g.Key.ToString(), Total = g.Sum(x => x.Total) })
                .ToList(),
            ProductosMasVendidos = await _db.DetallesVenta
                .Include(d => d.Producto)
                .Where(d => d.Venta.Fecha.Date >= desde && d.Venta.Fecha.Date <= hoy && d.Venta.Estado == EstadoDocumento.Completada)
                .GroupBy(d => d.Producto.Nombre)
                .OrderByDescending(g => g.Sum(x => x.Cantidad))
                .Take(5)
                .Select(g => new ProductoPopular { Nombre = g.Key, Cantidad = g.Sum(x => x.Cantidad) })
                .ToListAsync()
        });
    }
}

public class PanelResumen
{
    public decimal VentasHoy { get; set; }
    public int CantidadVentasHoy { get; set; }
    public decimal ComprasHoy { get; set; }
    public int Productos { get; set; }
    public int StockBajo { get; set; }
    public int EmpleadosActivos { get; set; }
    public int Clientes { get; set; }
    public List<VentaDiaria> Ventas7Dias { get; set; } = new();
    public List<Alerta> Alertas { get; set; } = new();
    public List<MetodoResumen> VentasPorMetodoPago { get; set; } = new();
    public List<ProductoPopular> ProductosMasVendidos { get; set; } = new();
}

public class VentaDiaria
{
    public DateTime Fecha { get; set; }
    public decimal Total { get; set; }
    public int Cantidad { get; set; }
}

public class Alerta
{
    public string Tipo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string Enlace { get; set; } = string.Empty;
}

public class MetodoResumen
{
    public string Metodo { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

public class ProductoPopular
{
    public string Nombre { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
}