using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("caja.ver")]
public class CajasController : ControladorBase
{
    private readonly RpeContext _db;

    public CajasController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int pagina = 1)
    {
        var cajas = _db.Cajas.Include(c => c.Usuario).AsNoTracking();
        var resultado = await PaginarAsync(cajas.OrderByDescending(c => c.FechaApertura).Select(c => new CajaVista
        {
            Id = c.Id, Codigo = c.Codigo, Usuario = c.Usuario.NombreUsuario,
            FechaApertura = c.FechaApertura.ToString("dd/MM/yyyy HH:mm"), FondoInicial = c.FondoInicial,
            TotalVentas = c.TotalVentas, EfectivoEsperado = c.EfectivoEsperado, Estado = c.Estado
        }), pagina);
        return View(resultado);
    }

    [PermisoRequerido("caja.apertura")]
    public async Task<IActionResult> Abrir()
    {
        var abierta = await _db.Cajas.AnyAsync(c => c.UsuarioId == UsuarioId && c.Estado == EstadoCaja.Abierta);
        if (abierta)
        {
            TempData["Error"] = "Usted ya tiene una caja abierta.";
            return RedirectToAction("Index");
        }
        ViewBag.Sucursales = await _db.Sucursales.Where(s => s.Estado == EstadoRegistro.Activo).OrderBy(s => s.Nombre).ToListAsync();
        var ultimo = await _db.Cajas.OrderByDescending(c => c.Id).Select(c => c.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo)) int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        return View(new AbrirCajaForm { Codigo = $"CAJA-{num:D3}" });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("caja.apertura")]
    public async Task<IActionResult> Abrir(AbrirCajaForm modelo)
    {
        if (await _db.Cajas.AnyAsync(c => c.UsuarioId == UsuarioId && c.Estado == EstadoCaja.Abierta))
            ModelState.AddModelError(string.Empty, "Usted ya tiene una caja abierta.");
        if (ModelState.IsValid)
        {
            var ahora = DateTime.Now;
            var caja = new Caja
            {
                Codigo = modelo.Codigo.Trim().ToUpper(), UsuarioId = UsuarioId, SucursalId = modelo.SucursalId,
                FechaApertura = ahora, HoraApertura = ahora.ToString("HH:mm"), FondoInicial = modelo.FondoInicial,
                EfectivoEsperado = modelo.FondoInicial, Observaciones = modelo.Observaciones ?? "", Estado = EstadoCaja.Abierta
            };
            caja.Movimientos.Add(new MovimientoCaja
            {
                Tipo = TipoMovimientoCaja.Entrada, Concepto = "Apertura de caja (fondo inicial)", Monto = modelo.FondoInicial,
                UsuarioId = UsuarioId, Fecha = ahora, Referencia = caja.Codigo
            });
            _db.Cajas.Add(caja);
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Caja", "Caja", caja.Id, $"Caja '{caja.Codigo}' abierta con fondo {caja.FondoInicial:N2}.");
            TempData["Exito"] = "Caja abierta.";
            return RedirectToAction("Detalle", new { id = caja.Id });
        }
        ViewBag.Sucursales = await _db.Sucursales.Where(s => s.Estado == EstadoRegistro.Activo).OrderBy(s => s.Nombre).ToListAsync();
        return View(modelo);
    }

    public async Task<IActionResult> Detalle(int id)
    {
        var caja = await _db.Cajas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (caja == null) return NotFound();
        await RecalcularCajaAsync(caja);
        ViewBag.Movimientos = await _db.MovimientosCaja.Where(m => m.CajaId == id).OrderByDescending(m => m.Fecha).ToListAsync();
        ViewBag.Ventas = await _db.Ventas.Where(v => v.CajaId == id && v.Estado != EstadoDocumento.Anulada).OrderByDescending(v => v.Fecha).ToListAsync();
        return View(caja);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("caja.movimientos")]
    public async Task<IActionResult> RegistrarMovimiento(int id, MovimientoCajaForm modelo)
    {
        var caja = await _db.Cajas.FindAsync(id);
        if (caja == null) return NotFound();
        if (caja.Estado != EstadoCaja.Abierta)
        {
            TempData["Error"] = "La caja está cerrada; no puede registrar movimientos.";
            return RedirectToAction("Detalle", new { id });
        }
        if (ModelState.IsValid)
        {
            caja.Movimientos.Add(new MovimientoCaja
            {
                Tipo = modelo.Tipo, Concepto = modelo.Concepto.Trim(), Monto = modelo.Monto,
                UsuarioId = UsuarioId, Fecha = DateTime.Now, Referencia = modelo.Referencia?.Trim() ?? ""
            });
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Caja", "Caja", caja.Id,
                $"Movimiento {modelo.Tipo} de {modelo.Monto:N2}: {modelo.Concepto}.");
            TempData["Exito"] = "Movimiento registrado.";
        }
        return RedirectToAction("Detalle", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("caja.cierre")]
    public async Task<IActionResult> Cerrar(int id, decimal efectivoContado, string? observacionesCierre)
    {
        var caja = await _db.Cajas.Include(c => c.Ventas).Include(c => c.Movimientos).FirstOrDefaultAsync(c => c.Id == id);
        if (caja == null) return NotFound();
        if (caja.Estado != EstadoCaja.Abierta)
        {
            TempData["Error"] = "La caja ya está cerrada.";
            return RedirectToAction("Detalle", new { id });
        }
        var ahora = DateTime.Now;
        var ventas = caja.Ventas.Where(v => v.Estado != EstadoDocumento.Anulada);
        var totalVentas = ventas.Sum(v => v.Total);
        var efectivoVentas = ventas.Where(v => v.MetodoPago == MetodoPago.Efectivo).Sum(v => v.Total);
        var entradas = caja.Movimientos.Where(m => m.Tipo == TipoMovimientoCaja.Entrada).Sum(m => m.Monto);
        var salidas = caja.Movimientos.Where(m => m.Tipo == TipoMovimientoCaja.Salida).Sum(m => m.Monto);

        caja.TotalVentas = totalVentas;
        caja.TotalEntradas = entradas;
        caja.TotalSalidas = salidas;
        caja.EfectivoEsperado = caja.FondoInicial + efectivoVentas + entradas - salidas;
        caja.EfectivoContado = efectivoContado;
        caja.Diferencia = caja.EfectivoContado - caja.EfectivoEsperado;
        caja.FechaCierre = ahora;
        caja.HoraCierre = ahora.ToString("HH:mm");
        caja.Estado = EstadoCaja.Cerrada;
        if (!string.IsNullOrWhiteSpace(observacionesCierre)) caja.Observaciones = observacionesCierre;
        await _db.SaveChangesAsync();
        await Auditoria.RegistrarAsync("Acciones", "Caja", "Caja", caja.Id,
            $"Caja '{caja.Codigo}' cerrada. Efectivo esperado {caja.EfectivoEsperado:N2}, contado {caja.EfectivoContado:N2}, diferencia {caja.Diferencia:N2}.");
        TempData["Exito"] = "Caja cerrada.";
        return RedirectToAction("Detalle", new { id });
    }

    [NonAction]
    private async Task RecalcularCajaAsync(Caja caja)
    {
        var ventas = await _db.Ventas.Where(v => v.CajaId == caja.Id && v.Estado != EstadoDocumento.Anulada).ToListAsync();
        var movs = await _db.MovimientosCaja.Where(m => m.CajaId == caja.Id).ToListAsync();
        caja.TotalVentas = ventas.Sum(v => v.Total);
        caja.TotalEntradas = movs.Where(m => m.Tipo == TipoMovimientoCaja.Entrada).Sum(m => m.Monto);
        caja.TotalSalidas = movs.Where(m => m.Tipo == TipoMovimientoCaja.Salida).Sum(m => m.Monto);
        var efectivoVentas = ventas.Where(v => v.MetodoPago == MetodoPago.Efectivo).Sum(v => v.Total);
        caja.EfectivoEsperado = caja.FondoInicial + efectivoVentas + caja.TotalEntradas - caja.TotalSalidas;
    }
}