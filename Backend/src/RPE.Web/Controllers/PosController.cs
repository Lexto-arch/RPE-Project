using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("pos.ver")]
public class PosController : ControladorBase
{
    private readonly RpeContext _db;

    public PosController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int categoriaId = 0, int pagina = 1)
    {
        var consulta = _db.Productos.Where(p => p.Estado == EstadoRegistro.Activo);
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(p => p.Codigo.Contains(busqueda.Trim()) || p.Nombre.Contains(busqueda.Trim()) || p.CodigoBarras.Contains(busqueda.Trim()));
        if (categoriaId > 0) consulta = consulta.Where(p => p.CategoriaId == categoriaId);

        var resultado = await PaginarAsync(consulta.OrderBy(p => p.Nombre).Select(p => new
        {
            p.Id, p.Codigo, p.Nombre, p.PrecioVenta, p.Existencia, p.StockMinimo, p.CodigoBarras, Unidad = p.UnidadMedida.Simbolo
        }), pagina);
        ViewBag.Busqueda = busqueda ?? "";
        ViewBag.CategoriaFiltro = categoriaId;
        ViewBag.Categorias = await _db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.Clientes = await _db.Clientes.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.ConfigImpuesto = (await _db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == "ventas.impuesto_porcentaje"))?.Valor ?? "15";
        return View(resultado);
    }

    [HttpPost]
    public async Task<IActionResult> CrearVenta([FromBody] PosVentaRequest req)
    {
        req.Items ??= new();
        var items = req.Items.Where(i => i.ProductoId > 0 && i.Cantidad > 0).ToList();
        if (items.Count == 0) return BadRequest(new { mensaje = "Agregue al menos un producto." });
        if (req.MetodoPago == MetodoPago.Efectivo && req.EfectivoRecibido < req.Total)
            return BadRequest(new { mensaje = "El efectivo recibido es menor al total." });

        var permitirSinExistencia = (await _db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == "inventario.permitir_venta_sin_existencia"))?.Valor == "true";

        var venta = new Venta
        {
            Codigo = await GenerarCodigoAsync(), ClienteId = req.ClienteId, Fecha = DateTime.Now,
            Estado = EstadoDocumento.Completada, MetodoPago = req.MetodoPago,
            EfectivoRecibido = req.EfectivoRecibido, UsuarioId = UsuarioId
        };
        var cajaAbierta = await _db.Cajas.FirstOrDefaultAsync(c => c.UsuarioId == UsuarioId && c.Estado == EstadoCaja.Abierta);
        if (cajaAbierta != null) venta.CajaId = cajaAbierta.Id;

        decimal sub = 0;
        foreach (var it in items)
        {
            var p = await _db.Productos.FindAsync(it.ProductoId);
            if (p == null) continue;
            if (!permitirSinExistencia && it.Cantidad > p.Existencia)
                return BadRequest(new { mensaje = $"No hay existencia suficiente de '{p.Nombre}' (disponible: {p.Existencia:N0})." });
            var st = it.Cantidad * it.PrecioUnitario;
            sub += st;
            venta.Detalles.Add(new DetalleVenta
            {
                ProductoId = p.Id, Cantidad = it.Cantidad, PrecioUnitario = it.PrecioUnitario,
                Subtotal = st, TotalLinea = st
            });
            p.Existencia -= it.Cantidad;
            _db.MovimientosInventario.Add(new MovimientoInventario
            {
                ProductoId = p.Id, Tipo = TipoMovimientoInventario.Salida, Cantidad = it.Cantidad,
                ExistenciaAnterior = p.Existencia + it.Cantidad, ExistenciaPosterior = p.Existencia,
                Motivo = "Venta POS", DocumentoRelacionado = venta.Codigo, UsuarioId = UsuarioId
            });
        }
        venta.Subtotal = sub;
        venta.Descuento = req.Descuento;
        venta.Impuesto = sub * 0.15m;
        venta.Total = sub - req.Descuento + venta.Impuesto;
        venta.Cambio = Math.Max(0, req.EfectivoRecibido - venta.Total);
        _db.Ventas.Add(venta);
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Ventas", "Venta", venta.Id,
            $"Venta POS '{venta.Codigo}' por {venta.Total:N2} ({req.MetodoPago}).");
        return Ok(new { ok = true, ventaId = venta.Id, codigo = venta.Codigo });
    }

    [NonAction]
    private async Task<string> GenerarCodigoAsync()
    {
        var ultimo = await _db.Ventas.OrderByDescending(v => v.Id).Select(v => v.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo)) int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        return $"VEN-{num:D3}";
    }
}

public class PosVentaRequest
{
    public int? ClienteId { get; set; }
    public MetodoPago MetodoPago { get; set; } = MetodoPago.Efectivo;
    public decimal Descuento { get; set; }
    public decimal EfectivoRecibido { get; set; }
    public decimal Total { get; set; }
    public List<PosItemRequest> Items { get; set; } = new();
}

public class PosItemRequest
{
    public int ProductoId { get; set; }
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}