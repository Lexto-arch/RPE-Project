# 💻 RPE — Guía de Código para la Expo
### *Cómo está hecho por dentro, archivo por archivo, sin morir en el intento*

> 🎯 Esta es la compañera de `GUIA_ESTUDIO_RPE.md`. Esa te enseña **qué hace** el sistema. Esta te enseña **cómo está programado** para que puedas defender el código en vivo.
> **Regla de oro:** no memorices todo. Memoriza 5 archivos + 3 flujos. El resto es "lo he visto y sé dónde está".

---

## 📑 Índice

1. [Cómo leer C# en 5 minutos](#1--cómo-leer-c-en-5-minutos-si- vienes-de-otro-lenguaje)
2. [El orden en que nace el programa](#2--el-orden-en-que-nace-el-programa-sigue-esta-flecha)
3. [Los 5 archivos que sí debes dominar](#3--los-5-archivos-que-sí-debes-dominar)
4. [Login explicado línea por línea](#4--login-explicado-línea-por-línea-el-flujo-1)
5. [Vender explicado línea por línea](#5--vender-explicado-línea-por-línea-el-flujo-2)
6. [Caja explicado línea por línea](#6--caja-explicado-línea-por-línea-el-flujo-3)
7. [Entidades: las tablas hechas clase](#7--entidades-las-tablas-hechas-clase)
8. [Web vs Escritorio: ¿duplicado? No](#8--web-vs-escritorio-duplicado-no)
9. [Trucos para exponer código en vivo](#9--trucos-para-exponer-código-en-vivo)
10. [Chuleta final de 1 página](#10--chuleta-final-de-1-página-recorta-y-lleva)

---

## 1. 🧒 Cómo leer C# en 5 minutos (si vienes de otro lenguaje)

| Si ves esto | Significa | Ejemplo en RPE |
|---|---|---|
| `public class Venta { }` | Molde / tabla. Cada `Venta` es una fila | `Modelos/Entidades/Ventas.cs:38` |
| `public int Id { get; set; }` | Propiedad = columna. `{get;set;}` = puedo leer y escribir | `Usuario.cs:9` → columna Id |
| `public int? ClienteId` | `?` = puede ser nulo (cliente opcional) | `Ventas.cs:46` — venta a "consumidor final" |
| `= new List<Venta>()` | Evita nulos: la lista nace vacía | `Ventas.cs:88` |
| `using var db = BaseDatos.Crear();` | Abre conexión y la cierra sola al salir | `Autenticacion.cs:25` |
| `await db.SaveChangesAsync();` | "Guarda todo en la BD ahora" | En todos los controladores |
| `[PermisoRequerido("ventas.ver")]` | Etiqueta = filtro de seguridad antes de entrar | `VentasController.cs:11` |
| `IQueryable<T>` | Consulta que aún no se ejecuta (se ejecuta con `ToListAsync()`) | `ControladorBase.cs:47 PaginarAsync` |
| `enum EstadoCaja { Abierta, Cerrada }` | Lista cerrada de valores permitidos | `Enumeraciones.cs:88` |

> 💡 **De dónde salió `async/await`:** C# lo inventó para no congelar la pantalla mientras la BD responde. Si ves `async Task`, lee: *"esto espera sin bloquear"*.

---

## 2. 🚀 El orden en que nace el programa (sigue esta flecha)

### Escritorio (doble clic al .exe)

```
Program.cs:11 Main()
  → BaseDatos.RutaArchivo          → busca rpe.db (variable RPE_RUTA_BD o Backend/src/RPE.Web/rpe.db o %LOCALAPPDATA%\RPE)
  → db.Database.Migrate()         → crea tablas si no existen
  → SemillaDatos.EjecutarAsync()  → crea admin, roles, catálogos
  → Application.Run(new FormLogin()) → abre ventana login
```

Archivo: `Backend/src/RPE.Escritorio/Program.cs:10-27`. Son solo 28 líneas. **Memorízalo, es tu arranque.**

### Web (dotnet run)

```
Program.cs:13 Main()
  → lee appsettings.json: Proveedor=Sqlite, connection string
  → AddDbContext<RpeContext>      → "EF Core, usa SQLite con esta cadena"
  → AddAuthentication().AddCookie → cookie RPE.Sesion 30 min
  → AddScoped<IAuditoriaServicio...>() → inyección de dependencias
  → await db.Database.MigrateAsync() + Semilla
  → UseMiddleware<MiddlewareErrores> → atrapa errores
  → MapControllerRoute("{controller}/{action}") → /Ventas/Nueva
  → app.Run()
```

Archivo: `Backend/src/RPE.Web/Program.cs:13-116`.

> 🗣️ **Qué decir:** *"Ambos arranques hacen lo mismo: migrar + sembrar + abrir. Por eso escritorio y web siempre están sincronizados si apuntan al mismo .db. La inyección de dependencias (`AddScoped`) significa que los servicios se crean por petición y se destruyen solos."*

---

## 3. ⭐ Los 5 archivos que sí debes dominar

Si solo estudias 5, que sean estos:

| # | Archivo | Por qué | Qué decir en 1 frase |
|---|---|---|---|
| 1 | `RPE.Negocio/Datos/RpeContext.cs` | Es la BD en código: 30 `DbSet` + relaciones | *"Aquí defino tablas, claves únicas, relaciones y que los decimales sean 18,2"* |
| 2 | `RPE.Negocio/Seguridad/HashContrasena.cs` (44 líneas) | Cómo se guardan claves sin texto plano | *"PBKDF2-SHA256, 100k iteraciones, salt aleatorio, comparación en tiempo fijo"* |
| 3 | `RPE.Escritorio/Servicios/Autenticacion.cs` + `RPE.Web/Seguridad/AutenticacionServicio.cs` | El login completo | *"Busco usuario, verifico hash, controlo bloqueo, audito y cargo permisos"* |
| 4 | `RPE.Web/Controllers/VentasController.cs` (164 líneas) | El flujo estrella: vender + anular | *"Valido stock, descuento existencia, creo Kardex SALIDA, al anular devuelvo con DEVOLUCIÓN"* |
| 5 | `RPE.Web/Controllers/CajasController.cs` + `InicioController.cs` | Dinero + dashboard | *"Cierre = fondo + efectivo + entradas - salidas; dashboard = 6 consultas en vivo"* |

Todo lo demás (`FormX.cs`, `XController.cs`) repite el mismo patrón: **listar con paginación → crear/editar con validación → auditar.**

---

## 4. 🔑 Login explicado línea por línea (el flujo 1)

Sigue estos 3 archivos en orden:

### A) La ventana — `RPE.Escritorio/FormLogin.cs:103-143`

```csharp
private async Task IngresarAsync()              // se llama al dar clic Ingresar
{
    var resultado = await Autenticacion.IniciarSesionAsync(_txtUsuario.Text, _txtContrasena.Text);
    if (!resultado.Exitoso)                     // si falla...
    {
        _lblMensaje.Text = resultado.Mensaje;   // ...muestra mensaje amable en rojo
        return;
    }
    if (resultado.DebeCambiarContrasena)        // admin nuevo debe cambiar clave
        new FormCambiarContrasena().ShowDialog();

    Hide();                                     // esconde login
    new FormPrincipal().ShowDialog();           // abre menú principal (MDI)
    await Autenticacion.RegistrarSesionCerradaAsync(); // al cerrar, audita salida
    Close();
}
```

**Detalles que te preguntan:**
- `AcceptButton = _btnIngresar` (`FormLogin.cs:21`) → Enter = ingresar. `UseSystemPasswordChar=true` (`:62`) → puntitos en clave.
- `_txtUsuario.Text = "admin"` (`:99`) → ya viene lleno para la demo.

### B) La lógica — `RPE.Escritorio/Servicios/Autenticacion.cs:21-80`

```csharp
identificador = identificador.Trim();           // quita espacios
using var db = BaseDatos.Crear();               // abre BD (se cierra sola)
var usuario = await db.Usuarios.Include(u => u.Rol)
    .FirstOrDefaultAsync(u => u.NombreUsuario == identificador || u.Correo == identificador);
// ↑ busca por usuario O correo. Include trae el rol en la misma consulta.

if (usuario == null) return CredencialesInvalidas();  // no revela si existe
if (usuario.EstadoRegistro == Inactivo) return "desactivada...";
if (usuario.Bloqueado || BloqueoHasta > ahora) return "bloqueada...";

if (!HashContrasena.Verificar(contrasena, usuario.HashContrasena, usuario.SaltContrasena))
{
    await RegistrarIntentoFallidoAsync(db, usuario);  // suma intento, a los 5 bloquea 15 min
    return CredencialesInvalidas();
}
// ↑ ¿De dónde salió? HashContrasena.cs:32-43 recalcula el hash con el salt y compara en tiempo fijo.

usuario.UltimoAcceso = DateTime.Now; IntentosFallidos = 0; // resetea
db.Auditorias.Add(new Auditoria { Accion="INICIÓ SESIÓN", IP=Origen, ... });
await db.SaveChangesAsync();

Sesion.Usuario = usuario;                        // guarda en memoria
Sesion.Permisos.AddRange(PermisosDe(db, usuario.Id)); // rol + extras
return Exitoso;
```

`PermisosDe` (`Autenticacion.cs:150-174`): junta `RolesPermisos` + `UsuariosPermisos` en un `HashSet` (sin duplicados, ignora mayúsculas).

### C) La memoria — `Servicios/Sesion.cs:1-36`

```csharp
public static Usuario? Usuario { get; set; }     // el logueado (static = global)
public static List<string> Permisos { get; } = new();
public static bool TieneAlgunPermiso(params string[] claves)
{
    if (EsSuperadministrador) return true;       // Dios pasa siempre
    return Permisos.Intersect(claves, ...).Any();// ¿tengo al menos 1?
}
```

En web es igual pero con **cookies + Claims** (`AutenticacionServicio.cs:108-162`): guarda Id, nombre, rol, sucursal en la cookie cifrada `RPE.Sesion`.

### D) El candado en cada puerta

```csharp
// Escritorio: el menú se apaga
itemVentas.Enabled = Sesion.TieneAlgunPermiso("ventas.ver");  // FormPrincipal.cs:47

// Web: el controlador te expulsa
[PermisoRequerido("ventas.ver")]                               // VentasController.cs:11
public class VentasController : ControladorBase { ... }
```

`PermisoRequerido` (`Seguridad/Permisos.cs:15-59`): si no logueado → login; si no permiso → 403 JSON (si es `/api`) o página `SinPermiso`.

> 🗣️ **Frase:** *"El login es igual en ambas apps, solo cambia dónde guardo la sesión: en escritorio en la clase estática Sesion, en web en cookie con Claims. La verificación del hash es idéntica."*

---

## 5. 💰 Vender explicado línea por línea (el flujo 2)

Archivo: `Backend/src/RPE.Web/Controllers/VentasController.cs:43-112`. Léelo así:

```csharp
[HttpPost, ValidateAntiForgeryToken, PermisoRequerido("ventas.crear")]
// ↑ POST = viene de formulario. AntiForgery = token anti-falsificación. Permiso = candado.
public async Task<IActionResult> Nueva(VentaForm modelo)
{
    modelo.Detalles = modelo.Detalles?.Where(d => d.ProductoId > 0 && d.Cantidad > 0).ToList();
    // ↑ limpia líneas vacías del formulario

    var permitirSinExistencia = (await _db.Configuraciones... "inventario.permitir_venta_sin_existencia") == "true";
    if (!permitirSinExistencia)
        foreach (var d in modelo.Detalles)
        {
            var p = await _db.Productos.FindAsync(d.ProductoId);
            if (p != null && d.Cantidad > p.Existencia)
                ModelState.AddModelError("", $"No hay existencia suficiente de '{p.Nombre}' (disponible: {p.Existencia}).");
        }
    // ↑ REGLA DE NEGOCIO 1: no vender lo que no hay (se puede activar en Configuración).

    var venta = new Venta { Codigo = await GenerarCodigoAsync(), ... Estado = Completada, UsuarioId = UsuarioId };
    var cajaAbierta = await _db.Cajas.FirstOrDefaultAsync(c => c.UsuarioId == UsuarioId && c.Estado == Abierta);
    if (cajaAbierta != null) venta.CajaId = cajaAbierta.Id;
    // ↑ si tienes caja abierta, la venta se amarra a ella.

    foreach (var d in modelo.Detalles)
    {
        venta.Detalles.Add(new DetalleVenta { ProductoId=..., Cantidad=..., PrecioUnitario=..., Subtotal = cantidad*precio ... });
        producto.Existencia -= d.Cantidad;   // ← AQUÍ baja el stock
        _db.MovimientosInventario.Add(new MovimientoInventario {
            Tipo = Salida, Cantidad = d.Cantidad,
            ExistenciaAnterior = producto.Existencia + d.Cantidad,  // guarda el antes
            ExistenciaPosterior = producto.Existencia,              // y el después
            Motivo = "Venta", DocumentoRelacionado = codigo, UsuarioId = UsuarioId
        });
    }
    // ↑ REGLA 3: vender = restar + Kardex. Nunca solo una cosa.

    venta.Subtotal = sub; venta.Impuesto = sub * 0.15m; venta.Total = sub - descuento + impuesto;
    venta.Cambio = Math.Max(0, efectivo - total);
    _db.Ventas.Add(venta); await _db.SaveChangesAsync();
    await Auditoria.RegistrarAsync(... $"Venta '{codigo}' registrada por {total}...");
    return RedirectToAction("Detalle", new { id = venta.Id });
}
```

**Anular** (`VentasController.cs:123-154`): verifica que esté `Completada`, por cada línea `Existencia += cantidad` + movimiento `Devolucion`, marca `Anulada` + motivo + quién + cuándo, audita. **Nunca `Remove()`.**

**POS escritorio** (`Modulos/FormPos.cs`): misma lógica pero con carrito en memoria (`ItemCarrito`: ProductoId, Cantidad, Precio, `TotalLinea => Cantidad*Precio`), búsqueda por código de barras (`TxtBuscar_KeyDown` + Enter), botones `_btnFinalizarVenta`, `_btnPagarExacto`, cálculo de cambio en vivo.

> 🗣️ **Si te piden mostrar código:** abre `VentasController.cs:77-95` y señala con el dedo: *"aquí resto, aquí creo el Kardex con antes/después, aquí audito. Todo en un solo SaveChanges: o se guarda todo o nada."*

---

## 6. 💵 Caja explicado línea por línea (el flujo 3)

Archivo: `Backend/src/RPE.Web/Controllers/CajasController.cs`.

```csharp
// Abrir (CajasController.cs:49-76): solo 1 abierta por usuario
if (await _db.Cajas.AnyAsync(c => c.UsuarioId == UsuarioId && c.Estado == Abierta))
    ModelState.AddModelError("", "Usted ya tiene una caja abierta.");
var caja = new Caja { Codigo="CAJA-001", FondoInicial=..., EfectivoEsperado=fondo, Estado=Abierta };
caja.Movimientos.Add(new MovimientoCaja { Tipo=Entrada, Concepto="Apertura (fondo)", Monto=fondo ... });

// Cerrar (CajasController.cs:113-145): LA FÓRMULA QUE DEBES MEMORIZAR
var ventas = caja.Ventas.Where(v => v.Estado != Anulada);   // anuladas no cuentan
var efectivoVentas = ventas.Where(v => v.MetodoPago == Efectivo).Sum(v => v.Total);
// ↑ solo efectivo: tarjeta/transferencia no están en el cajón
caja.EfectivoEsperado = caja.FondoInicial + efectivoVentas + entradas - salidas;
caja.Diferencia = caja.EfectivoContado - caja.EfectivoEsperado;  // + sobra, - falta
caja.Estado = Cerrada;  // cerrada no acepta movimientos (línea 93-97 lo bloquea)
```

Ejemplo: `100 + 850 + 50 - 20 = 980 esperado. Cuentas 975 → diferencia -5.` Queda auditado.

---

## 7. 🧱 Entidades: las tablas hechas clase

Patrón que se repite en `RPE.Negocio/Modelos/Entidades/`:

```csharp
public class Producto                          // Inventario.cs:7
{
    public int Id { get; set; }                // PK por convención (se llama Id)
    [Required, MaxLength(20)]
    public string Codigo { get; set; } = "";   // [Required]=obligatorio, MaxLength=tamaño SQL
    public decimal Existencia { get; set; }    // decimal = dinero/cantidad exacta
    public int CategoriaId { get; set; }       // FK...
    public Categoria Categoria { get; set; } = null!;  // ...+ navegación (EF los une)
    // ↑ "!" = "confía, EF lo llenará, no será null". Se llama null-forgiving.
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo; // baja lógica
    public ICollection<MovimientoInventario> Movimientos { get; set; } = new List<...>();
    // ↑ "un producto tiene muchos movimientos" (1 a N)
}
```

**Cómo EF entiende las relaciones** (`RpeContext.cs:258-269`):
```csharp
modelo.Entity<Producto>(e => {
    e.ToTable("Productos");
    e.HasIndex(x => x.Codigo).IsUnique();      // no repetir código
    e.HasOne(x => x.Categoria).WithMany(c => c.Productos)
      .HasForeignKey(x => x.CategoriaId).OnDelete(Restrict); // no borrar categoría con productos
});
```

| Código | Significado | Ejemplo |
|---|---|---|
| `HasOne...WithMany` | uno a muchos | Un Cliente → muchas Ventas (`RpeContext.cs:333`) |
| `HasKey(x => new{x.RolId,x.PermisoId})` | clave compuesta (tabla puente) | `RolPermiso` (`RpeContext.cs:79`) |
| `OnDelete(Cascade)` | si borro padre, borra hijos | Borrar Venta → borra sus Detalles (`RpeContext.cs:343`) |
| `OnDelete(Restrict)` | prohíbe borrar si tiene hijos | No borrar Producto con ventas (`RpeContext.cs:344`) |
| `OnDelete(SetNull)` | al borrar, deja null | Borrar sucursal → usuario queda sin sucursal (`RpeContext.cs:92`) |

**Auditoría** (`AuditoriaServicio.cs:27-46` y `Escritorio/Servicios/Auditor.cs:8-24`): inserta `UsuarioId, Nombre, Acción, Módulo, Entidad, RegistroId, Detalle, Anterior/Nuevo, IP, Fecha`. Llamada típica: `await Auditoria.RegistrarAsync("Acciones","Ventas","Venta",id,"Venta VEN-001...")`.

---

## 8. 🌐 Web vs 🖥️ Escritorio: ¿duplicado? No

| Tema | Web (`RPE.Web`) | Escritorio (`RPE.Escritorio`) | Compartido (`RPE.Negocio`) |
|---|---|---|---|
| Listar | `ControladorBase.PaginarAsync(fuente, pagina)` — `Skip/Take` de 50 (`ControladorBase.cs:47`) | `DataGridView` + filtro `TextBox` | Entidades + `RpeContext` |
| Seguridad | `[Authorize]` + `[PermisoRequerido]` + cookie | `Sesion.TieneAlgunPermiso()` → `Enabled=true/false` (`FormPrincipal.cs:36`) | `HashContrasena`, entidades `Usuario/Rol/Permiso` |
| Auditoría | `IAuditoriaServicio` inyectado | `Auditor.RegistrarAsync()` estático | Tabla `Auditoria` |
| Errores | `MiddlewareErrores` → JSON o redirect + `LogErrores` (`Program.cs:124`) | `try/catch` + `MessageBox` amable | Entidad `LogError` |
| Vistas | `.cshtml` con Bootstrap + `ViewBag` | `Form` con controles creados en código (`new TextBox()`, `new Button()`) | — |

> 💡 **Por qué los Forms se crean en código y no con diseñador:** todo `FormLogin.cs`, `FormPrincipal.cs`, `FormPos.cs` construyen controles con `new Label(){...}`. ¿De dónde salió? WinForms permite ambas; aquí se hizo a código para tener control total y evitar archivos `.Designer.cs` gigantes. Si te preguntan, di: *"UI programática: cada control se instancia, configura y agrega a Controls."*

**MDI** (`FormPrincipal.cs:18` `IsMdiContainer=true`): ventana madre que abre hijas dentro (`AbrirModulo`: si ya está abierto lo activa, si no lo crea — líneas 226-239). Por eso el menú no abre 10 ventanas iguales.

---

## 9. 🎤 Trucos para exponer código en vivo

1. **Ten abiertos solo 4 archivos:** `Program.cs` (Web), `HashContrasena.cs`, `VentasController.cs`, `RpeContext.cs`. Todo lo demás es "miren, mismo patrón".
2. **Señala números, no leas:** *"línea 88: resto existencia; línea 89-94: creo Kardex con antes/después"*.
3. **Explica el `using`:** *"esto abre y cierra la BD solo, no dejo conexiones colgadas"*.
4. **Explica `await`:** *"espero a la BD sin congelar la pantalla"*.
5. **Si te pierdes, vuelve a la regla de negocio:** *"vender resta, comprar suma, anular devuelve, cerrar cuadra, todo se audita"*. Eso siempre es correcto.
6. **Frase salvavidas:** *"Ese detalle está en [archivo:línea], lo verificamos juntos si quieren"* — demuestra que sabes navegar el proyecto.

---

## 10. ✂️ Chuleta final de 1 página (recorta y lleva)

```
ARRANQUE: Migrate() + SemillaDatos (admin/roles/catálogos) → Login
LOGIN: busca usuario/correo → Verificar(hash+salt PBKDF2) → bloqueo 5×15min → Sesion.Permisos / Claims cookie
PERMISO: [PermisoRequerido("modulo.accion")] (web) | Enabled=TieneAlgunPermiso (escritorio) | Superadmin pasa
VENTA: valida stock → Existencia-=cant + Kardex SALIDA(antes/después) → Total=sub-desc+imp → audita
ANULAR: solo Completada → Existencia+=cant + Kardex DEVOLUCION → estado Anulada+motivo → audita
COMPRA: Existencia+=cant + Kardex ENTRADA
CAJA: esperado=fondo+efectivo+entradas-salidas | diferencia=contado-esperado | cerrada no se toca
BD: 30 tablas | baja lógica (Activo) | decimales 18,2 | enums como texto | únicas: Codigo/Usuario/Correo/Clave
ERRORES: nunca SQL en pantalla → LogErrores + mensaje amable
DEMO: admin/Admin123* → Dashboard → POS → Inventario(Kardex) → Anular → Caja → Auditoría
```

---

*📌 Referencias exactas: `Escritorio/Program.cs:10-27`, `Web/Program.cs:13-167`, `RpeContext.cs:7-391`, `HashContrasena.cs:1-44`, `SemillaDatos.cs:16-127`, `Autenticacion.cs:21-174`, `Sesion.cs:1-36`, `Permisos.cs:15-159`, `ControladorBase.cs:17-61`, `VentasController.cs:11-164`, `CajasController.cs:11-158`, `InicioController.cs:21-122`, `Entidades/Usuario.cs`, `Entidades/Ventas.cs:38-113`, `Entidades/Inventario.cs:7-139`, `FormLogin.cs:103-143`, `FormPrincipal.cs:13-239`, `FormPos.cs`, `Auditor.cs`, `AuditoriaServicio.cs`, `appsettings.json:1-17`. ¡Tú puedes! 🍀*
