using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Modelos.Vista;
using RPE.Web.Seguridad;

namespace RPE.Web.Controllers;

[PermisoRequerido("clientes.ver")]
public class ClientesController : ControladorBase
{
    private readonly RpeContext _db;

    public ClientesController(RpeContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? busqueda, int pagina = 1)
    {
        var consulta = _db.Clientes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(c => c.Nombre.Contains(busqueda.Trim())
                || c.DuiNit.Contains(busqueda.Trim()) || c.Codigo.Contains(busqueda.Trim()));

        var resultado = await PaginarAsync(consulta.OrderBy(c => c.Nombre).Select(c => new ClienteVista
        {
            Id = c.Id, Codigo = c.Codigo, Nombre = c.Nombre, DuiNit = c.DuiNit, Telefono = c.Telefono,
            Correo = c.Correo, TipoCliente = c.TipoCliente, CantidadVentas = c.Ventas.Count,
            TotalCompras = c.Ventas.Where(v => v.Estado != EstadoDocumento.Anulada).Sum(v => v.Total),
            Activo = c.Estado == EstadoRegistro.Activo
        }), pagina, busqueda: busqueda ?? "");
        return View(resultado);
    }

    [PermisoRequerido("clientes.gestionar")]
    public async Task<IActionResult> Crear()
    {
        var ultimo = await _db.Clientes.OrderByDescending(c => c.Id).Select(c => c.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo)) int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        return View("Form", new ClienteForm { Codigo = $"CLI-{num:D3}" });
    }

    [PermisoRequerido("clientes.gestionar")]
    public async Task<IActionResult> Editar(int id)
    {
        var c = await _db.Clientes.FindAsync(id);
        if (c == null) return NotFound();
        return View("Form", new ClienteForm
        {
            Id = c.Id, Codigo = c.Codigo, Nombre = c.Nombre, DuiNit = c.DuiNit, Telefono = c.Telefono,
            Correo = c.Correo, Direccion = c.Direccion, TipoCliente = c.TipoCliente
        });
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("clientes.gestionar")]
    public async Task<IActionResult> Crear(ClienteForm modelo)
    {
        if (await _db.Clientes.AnyAsync(c => c.Nombre == modelo.Nombre.Trim()))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un cliente con ese nombre.");
        if (await _db.Clientes.AnyAsync(c => c.DuiNit == modelo.DuiNit.Trim() && !string.IsNullOrWhiteSpace(modelo.DuiNit)))
            ModelState.AddModelError(nameof(modelo.DuiNit), "Ya existe un cliente con ese DUI/NIT.");
        if (ModelState.IsValid)
        {
            _db.Clientes.Add(new Cliente
            {
                Codigo = modelo.Codigo.Trim().ToUpper(), Nombre = modelo.Nombre.Trim(), DuiNit = modelo.DuiNit?.Trim() ?? "",
                Telefono = modelo.Telefono?.Trim() ?? "", Correo = modelo.Correo?.Trim() ?? "",
                Direccion = modelo.Direccion ?? "", TipoCliente = modelo.TipoCliente ?? "Consumidor Final"
            });
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Ventas", "Cliente", modelo.Id, $"Cliente '{modelo.Nombre}' creado.");
            TempData["Exito"] = "Cliente creado.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("clientes.gestionar")]
    public async Task<IActionResult> Editar(ClienteForm modelo)
    {
        var c = await _db.Clientes.FindAsync(modelo.Id);
        if (c == null) return NotFound();
        if (await _db.Clientes.AnyAsync(x => x.Nombre == modelo.Nombre.Trim() && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un cliente con ese nombre.");
        if (await _db.Clientes.AnyAsync(x => x.DuiNit == modelo.DuiNit.Trim() && !string.IsNullOrWhiteSpace(modelo.DuiNit) && x.Id != modelo.Id))
            ModelState.AddModelError(nameof(modelo.DuiNit), "Ya existe un cliente con ese DUI/NIT.");
        if (ModelState.IsValid)
        {
            c.Codigo = modelo.Codigo.Trim().ToUpper(); c.Nombre = modelo.Nombre.Trim(); c.DuiNit = modelo.DuiNit?.Trim() ?? "";
            c.Telefono = modelo.Telefono?.Trim() ?? ""; c.Correo = modelo.Correo?.Trim() ?? "";
            c.Direccion = modelo.Direccion ?? ""; c.TipoCliente = modelo.TipoCliente ?? "Consumidor Final";
            await _db.SaveChangesAsync();
            await Auditoria.RegistrarAsync("Acciones", "Ventas", "Cliente", c.Id, $"Cliente '{c.Nombre}' actualizado.");
            TempData["Exito"] = "Cliente actualizado.";
            return RedirectToAction("Index");
        }
        return View("Form", modelo);
    }

    [HttpPost, ValidateAntiForgeryToken, PermisoRequerido("clientes.gestionar")]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        var c = await _db.Clientes.FindAsync(id);
        if (c == null) return NotFound();
        c.Estado = activo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await _db.SaveChangesAsync();
        TempData["Exito"] = "Estado actualizado.";
        return RedirectToAction("Index");
    }
}