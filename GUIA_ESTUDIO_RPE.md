# 🏢 RPE — Guía Única de Estudio para tu Expo
### *Sistema Integral de Gestión Empresarial — Grupo Nova Empresarial, S.A. de C.V.*
**Desarrollador:** Jostyn Alexander Henríquez Martínez | **Versión:** 1.0 Enterprise

> 🎯 **Cómo usar esta guía:** está hecha para leer de corrido en 30-40 min. Cada sección tiene: *qué es → de dónde salió → cómo funciona en tu proyecto → qué decir en la expo*. Si solo tienes 5 minutos antes de exponer, lee únicamente las partes marcadas con ⭐.

---

## 📑 Índice rápido

1. [⭐ Pitch de 30 segundos](#1--pitch-de-30-segundos-memoriza-esto)
2. [¿Qué problema resuelve?](#2--qué-problema-resuelve-rpe)
3. [Mapa del proyecto en 1 imagen](#3--mapa-del-proyecto-en-1-imagen)
4. [Tecnologías: de dónde salieron y por qué](#4--tecnologías-de-dónde-salió-cada-cosa)
5. [Las 3 piezas del sistema](#5--las-3-piezas-del-sistema-rpeescritorio--rpeweb--rpenegocio)
6. [Base de datos explicada sin miedo](#6--base-de-datos-explicada-sin-miedo)
7. [Cómo nace el sistema: migraciones + semilla](#7--cómo-nace-el-sistema-migraciones--semilla)
8. [Seguridad: login, hash y permisos](#8--seguridad-login-hash-y-permisos)
9. [Los 10 módulos (qué decir de cada uno)](#9--los-10-módulos-qué-decir-de-cada-uno)
10. [⭐ Los 3 flujos que te van a preguntar](#10--los-3-flujos-que-te-van-a-preguntar)
11. [Dashboard: el cerebro visible](#11--dashboard-el-cerebro-visible)
12. [Cómo compilar y hacer la demo](#12--cómo-compilar-y-hacer-la-demo-sin-morir-en-el-intento)
13. [Preguntas trampa + respuestas](#13--preguntas-trampa-del-jurado--respuestas-cortas)
14. [Glosario + guion de cierre](#14--glosario-exprés--guion-de-cierre)

---

## 1. ⭐ Pitch de 30 segundos (memoriza esto)

> *"RPE es un ERP —un sistema de planificación de recursos empresariales— hecho en C# con .NET 10 para la empresa ficticia Grupo Nova. Antes llevaban todo en Excel y papeles, con información duplicada y sin control. RPE centraliza en una sola base de datos: empleados y asistencia, inventario, compras, ventas con punto de venta POS, cajas, reportes, usuarios con permisos y auditoría. Tiene dos caras: app de escritorio Windows Forms y app web MVC, que comparten la misma lógica y la misma base SQLite. Usuario demo: `admin` / `Admin123*`."*

**Si te piden 2 minutos, agrega:**
> *"Usa Entity Framework Core para hablar con la base, migraciones automáticas, siembra inicial de roles y catálogos, contraseñas con PBKDF2 + salt, permisos granulares tipo `ventas.crear`, y reglas de negocio como: vender descuenta stock, anular devuelve stock, y nada se borra de verdad —es baja lógica."*

---

## 2. 🎭 ¿Qué problema resuelve RPE?

Grupo Nova hacía todo con hojas de cálculo y sistemas sueltos. Eso causaba (esto sale de tu `requeriments.txt:22-34`):

| 😩 Antes | ✅ Con RPE |
|---|---|
| Información duplicada | Una sola base de datos relacional |
| Errores humanos | Validaciones (ej: "no hay suficiente inventario") |
| No sabían el estado real | Dashboard con KPIs y gráficas |
| Sin control de empleados | RRHH + asistencia + vacaciones + expediente |
| Inventario descontrolado | Kardex + stock mínimo + conteo físico |
| Sin historial | Auditoría: quién, cuándo, qué, valor anterior/nuevo, IP |
| Sin reportes | Centro de reportes + exportar a Excel/CSV/PDF |

**Frase para la expo:** *"No es un programita de ventas, es un ERP modular, seguro y escalable. Prioridad: seguridad → estabilidad → facilidad de uso → rendimiento → escalabilidad → diseño."*

---

## 3. 🗺️ Mapa del proyecto en 1 imagen

```
📁 RPE/
│
├── 📁 Backend/src/
│   ├── 🧠 RPE.Negocio/      ← EL CEREBRO (entidades + DbContext + semilla + hash)
│   ├── 🖥️ RPE.Escritorio/    ← App Windows Forms (la que se instala con .exe)
│   └── 🌐 RPE.Web/           ← App Web MVC (la que se abre en el navegador)
│
├── 📁 Database/Respaldo/    ← Copias .db
├── 📁 Documentation/        ← 5 manuales (.md)
├── 📁 Tests/               ← Pruebas unitarias
├── 📁 Reports/ + 📁 Reportes/
├── 📁 Pos/                 ← Proyecto POS viejo / alternativo (no es el principal)
├── 📁 build/publish/       ← Aquí cae el .exe compilado
├── 🔧 CompilarEjecutable.bat
├── 📄 README.md + 📄 requeriments.txt (el contrato del cliente)
└── 📄 dotnet-tools.json
```

> 💡 **Dato curioso para la expo:** la carpeta `Pos/` es un proyecto anterior/alternativo (`PosSystem.sln`). El sistema real que debes defender es `Backend/`. Si te preguntan, di: *"Se evaluó un POS separado, pero la versión final integra el POS dentro de RPE para compartir inventario, caja y auditoría."*

---

## 4. 🧪 Tecnologías: de dónde salió cada cosa

Aquí está lo que más te van a preguntar: *"¿por qué usaste esto?"*. Todo tiene una razón.

### 4.1 El lenguaje y el esqueleto

| Tecnología | ¿Qué es? (explicado simple) | ¿De dónde salió? | ¿Por qué está en RPE? | ¿Dónde la ves? |
|---|---|---|---|---|
| **C#** | Lenguaje de Microsoft, tipo Java pero del ecosistema .NET | Creado por Microsoft (Anders Hejlsberg, 2000) | Potente, tipado, ideal para empresas | Todo el `Backend/src` |
| **.NET 10** | Plataforma gratuita para compilar y correr C# en Windows/Linux/Mac | Microsoft, open-source desde 2016 | Es lo moderno: rápido, soporta WinForms + Web a la vez | `RPE.Negocio.csproj:4`, `RPE.Escritorio.csproj:14`, `RPE.Web.csproj:4` |
| **NuGet** | La "tienda de librerías" de .NET (`dotnet restore` las descarga) | Microsoft | No reinventar la rueda | Los `<PackageReference>` de los `.csproj` |

### 4.2 Para hablar con la base de datos

| Tecnología | Explicación simple | Origen | Uso en RPE |
|---|---|---|---|
| **Entity Framework Core (EF Core)** | Traductor: tú escribes `db.Ventas.Where(...)` en C# y él genera el SQL | Microsoft, ORM open-source | Todo el acceso a datos. Ver `Backend/src/RPE.Negocio/Datos/RpeContext.cs:7` |
| **SQLite** | Base de datos en **un solo archivo** (`rpe.db`), sin instalar servidor | Proyecto open-source (D. Richard Hipp, 2000) | Base por defecto. Ideal para expo: copias el `.db` y listo. Ver `appsettings.json:6` → `Data Source=rpe.db` |
| **SQL Server** | Base de datos grande de Microsoft | Microsoft | Alternativa configurable para crecer. Ver `RPE.Web.csproj:16` y `Program.cs:21-35` |
| **Migraciones** | Historial versionado de cambios a tablas (como "control de versiones de la BD") | Función de EF Core | `Backend/src/RPE.Negocio/Migrations/20260923202342_Inicial.cs` — al arrancar se aplica solo con `db.Database.MigrateAsync()` (`RPE.Web/Program.cs:79`) |

### 4.3 Las dos caras visibles

| Cara | Tecnología | Origen | Detalle |
|---|---|---|---|
| 🖥️ **Escritorio** | **Windows Forms (WinForms)** | Microsoft, 2002, clásico para apps de escritorio rápidas | Formularios como `FormPos.cs`, `FormVentas.cs`, `FormDashboard.cs` en `RPE.Escritorio/Modulos/` |
| 🌐 **Web** | **ASP.NET Core MVC** | Microsoft. Patrón **Modelo-Vista-Controlador**: el Controlador pide datos, la Vista los muestra | Controladores en `RPE.Web/Controllers/` (ej: `VentasController.cs`), Vistas en `RPE.Web/Views/` (`.cshtml` = HTML + C#) |

**MVC en 10 segundos:**
```
Usuario clic → Controlador (VentasController.cs:21 Index)
             → pide datos al DbContext
             → devuelve Vista (Views/Ventas/Index.cshtml)
```

### 4.4 Librerías que te ahorraron meses

| Librería | ¿De dónde salió? | ¿Para qué en RPE? |
|---|---|---|
| **ClosedXML 0.105.1** | Open-source para crear Excel sin tener Excel instalado | Exportar reportes a `.xlsx` (`RPE.Escritorio.csproj:8`) |
| **PDFsharp 6.2.4** | Open-source para crear PDFs | Tickets, comprobantes, cierres de caja |
| **Bootstrap 5 + Bootstrap Icons** | Framework CSS creado por **Twitter** (2011) | Que la web se vea profesional y responsive sin diseñar desde cero (`wwwroot/lib/bootstrap/`) |
| **jQuery + Validation** | Librería JS legendaria (2006) | Validar formularios en el navegador |
| **Chart.js** | Librería JS de gráficas | Gráfica de "ventas últimos 7 días" del dashboard (`wwwroot/lib/chartjs/`) |
| **Cookie Authentication** | Sistema de autenticación incluido en ASP.NET Core | Sesión con cookie `RPE.Sesion` de 30 min (`RPE.Web/Program.cs:54-64`) |

> 🗣️ **Qué decir si te preguntan "¿todo lo hiciste tú?":** *"No, y eso es buena ingeniería: usé librerías open-source probadas para Excel, PDF y diseño, y me concentré en la lógica de negocio, seguridad y reglas del ERP."*

---

## 5. 🧩 Las 3 piezas del sistema (RPE.Escritorio + RPE.Web + RPE.Negocio)

Esta es **la arquitectura**. Dibújala así en la pizarra:

```
        🖥️ RPE.Escritorio (WinForms)      🌐 RPE.Web (MVC)
              \                              /
               \                            /
                ───→  🧠 RPE.Negocio  ←───
                       │  • Entidades (tablas)
                       │  • RpeContext (DbContext)
                       │  • SemillaDatos
                       │  • HashContrasena (PBKDF2)
                       ↓
                    🗄️ SQLite (rpe.db)
```

- **RPE.Negocio** (`Backend/src/RPE.Negocio/`): no tiene pantallas. Solo reglas, tablas y seguridad. Es compartido: si cambias una regla aquí, cambia en escritorio Y web. Esto se llama **no duplicar código** (el cliente lo exigió en `requeriments.txt:1807-1816`).
- **RPE.Escritorio** (`Backend/src/RPE.Escritorio/`): `Program.cs:11` crea carpeta BD, aplica migración, siembra datos y abre `FormLogin`. Servicios clave en `Servicios/`: `BaseDatos.cs` (localiza el .db), `Autenticacion.cs`, `Auditor.cs`, `Sesion.cs`, `ServicioPdf.cs`, `ThermalPrintService.cs` (impresora térmica del POS).
- **RPE.Web** (`Backend/src/RPE.Web/`): `Program.cs:13` configura todo: elige proveedor SQLite/SQLServer, registra servicios (`AddDbContext`, `AddAuthentication`), aplica migraciones, activa middleware de errores y mapea rutas `{controller}/{action}`.

> 💡 **De dónde salió esta idea:** del requisito #48 (`requeriments.txt:1312`): separar UI / Controllers / Services / Models / Database / Security / Reports. Es una arquitectura en capas clásica.

---

## 6. 🗄️ Base de datos explicada sin miedo

### 6.1 ¿Qué es?
Relacional = tablas conectadas por claves. EF Core las define como clases C# en `RPE.Negocio/Modelos/Entidades/` y las configura en `RpeContext.cs:57-391`.

**Tienes ~30 tablas.** Agrúpalas así para no memorizar una por una:

| Grupo | Tablas | Para qué |
|---|---|---|
| 🔐 Seguridad | `Usuarios, Roles, Permisos, RolesPermisos, UsuariosPermisos` | Quién puede hacer qué |
| 🏢 Empresa | `Empresa, Configuraciones, Sucursales, Notificaciones` | Datos, impuestos, sucursales |
| 👥 RRHH | `Departamentos, Puestos, Empleados, Horarios, Asistencias, PinesEmpleados, SolicitudesVacaciones, PermisosEmpleados, ExpedienteEmpleados, CambiosSalariales, CambiosPuesto` | Personal completo |
| 📦 Inventario | `Categorias, Marcas, UnidadesMedida, Proveedores, Productos, MovimientosInventario, InventariosFisicos, DetallesInventarioFisico` | Qué hay y cómo se movió (Kardex) |
| 🛒 Compras | `Compras, DetallesCompra` | Entradas que **suman** stock |
| 💰 Ventas | `Clientes, Ventas, DetallesVenta` | Salidas que **restan** stock |
| 💵 Caja | `Cajas, MovimientosCaja` | Dinero físico por turno |
| 📋 Control | `Auditoria, LogErrores` | Trazabilidad + errores internos |

### 6.2 Las 3 relaciones que sí debes saber dibujar

**1. Empleado:**
```
Empleados → Departamento / Puesto / Usuario / Horario / Supervisor
```
Ver `RpeContext.cs:144-159`.

**2. Venta (la más importante):**
```
Ventas → Cliente + Usuario + Caja + Sucursal
   └── DetallesVenta → Producto
```
Ver `RpeContext.cs:327-345`. Cada venta tiene muchas líneas (detalle).

**3. Kardex:**
```
Producto → MovimientosInventario (con Usuario + Sucursal)
```
Cada movimiento guarda `ExistenciaAnterior` y `ExistenciaPosterior`. Ejemplo: `50 +20 = 70`. Ver `RpeContext.cs:271-278`.

### 6.3 Detalles técnicos que impresionan (y son fáciles)

- **Decimales dinero:** todo `decimal` se fuerza a `18,2` en `RpeContext.cs:384-390`. ¿De dónde salió? De SQL: 18 dígitos totales, 2 decimales. Así `$1,234.56` nunca pierde centavos.
- **Enums guardados como texto:** `Estado`, `MetodoPago`, etc. se guardan como `"Activa"`, `"Efectivo"` y no como números (`HasConversion<string>()`). ¿Por qué? Porque si abres el .db con un visor, se lee en humano. Ver `RpeContext.cs:73`, `Enumeraciones.cs:1-126`.
- **Baja lógica:** no se borra nada importante. Se marca `Activo=1/0` (`EstadoRegistro`). Ver requisito #44 (`requeriments.txt:1241`). Así se conserva historial.
- **Índices únicos:** `Codigo`, `NombreUsuario`, `Correo`, `Clave` de permiso no se pueden repetir (`HasIndex(...).IsUnique()`).

---

## 7. 🌱 Cómo nace el sistema: migraciones + semilla

Cuando ejecutas por primera vez, pasan 2 magias en orden (ver `RPE.Web/Program.cs:76-81` y `RPE.Escritorio/Program.cs:19-23`):

```
1️⃣ Migrate()  → crea todas las tablas si no existen
2️⃣ SemillaDatos.EjecutarAsync() → llena lo mínimo para usar el sistema
```

**¿Qué siembra?** (`RPE.Negocio/Datos/Semilla/SemillaDatos.cs`):

| Qué | Ejemplo |
|---|---|
| 60+ permisos | `ventas.crear`, `inventario.ajustar`, `caja.cerrar`... (`SemillaDatos.cs:131-196`) |
| 7 roles | Superadmin (todo), Administrador, RRHH, Supervisor, Vendedor, Inventario, Consulta (`SemillaDatos.cs:217-337`) |
| Usuario `admin` | `admin@gruponova.com` / `Admin123!` cifrada con hash+salt (`SemillaDatos.cs:348-369`) ⚠️ En README aparece como `Admin123*` — prueba ambas; la semilla manda |
| Empresa | Grupo Nova, USD $, impuesto 13% (IVA El Salvador), correlativos FAC/TKT |
| Catálogos | 8 departamentos, 6 puestos, 6 categorías, 5 marcas, 5 unidades, Sucursal Central |
| Config | Días vacaciones=15, intentos login=5, bloqueo=15min, `permitir_venta_sin_existencia=false` |

> 🗣️ **Frase de expo:** *"El sistema es autocontenido: al primer arranque crea la base y se siembra solo. No necesitas un DBA."*

---

## 8. 🔒 Seguridad: login, hash y permisos

### 8.1 Contraseñas: HASH + SALT (PBKDF2)

Nunca se guardan contraseñas. Ver `RPE.Negocio/Seguridad/HashContrasena.cs:1-44`.

```
Al registrar:
  contraseña "Admin123!" + salt aleatorio (16 bytes)
     → PBKDF2-SHA256 × 100,000 iteraciones
     → hash (32 bytes). Se guardan HASH + SALT.

Al entrar:
  escribes contraseña → se recalcula con el SALT guardado
     → se compara en tiempo fijo (anti timing-attack)
```

**¿De dónde salió?** PBKDF2 es un estándar (RFC 2898, de RSA Labs/NIST). 100k iteraciones = a propósito lento para que un hacker no pueda probar millones por segundo. `SHA256` es la función hash de la NSA, pública y auditada.

### 8.2 Login con cookies

Ver `RPE.Web/Seguridad/AutenticacionServicio.cs:46-87` + `RPE.Web/Program.cs:54-64`:

```
1. Busca por usuario O correo
2. ¿Desactivado/bloqueado? → mensaje amable (no técnico)
3. ¿Hash coincide? No → suma intento fallido. A los 5 → bloquea 15 min
4. Sí → crea Claims (ID, nombre, rol, sucursal) + cookie RPE.Sesion (30 min, HttpOnly)
5. Registra "INICIÓ SESIÓN" en auditoría con IP
```

**Truco:** los mensajes no revelan si el usuario existe ("Credenciales inválidas") para no ayudar a atacantes. Los errores técnicos jamás se muestran: `MiddlewareErrores` (`Program.cs:124-167`) los guarda en `LogErrores` y muestra *"No fue posible procesar..."*.

### 8.3 Permisos granulares (no solo roles)

En vez de roles rígidos, hay **claves** tipo `modulo.accion`:
```
ventas.ver, ventas.crear, ventas.anular, ventas.imprimir
inventario.ver, inventario.ajustar, inventario.eliminar ...
```
Se protegen con un atributo en cada controlador/acción:
```csharp
[PermisoRequerido("ventas.ver")]      // VentasController.cs:11
[PermisoRequerido("ventas.anular")]   // VentasController.cs:123
```
El `PermisoServicio` (`Seguridad/Permisos.cs:71-159`) junta permisos del **rol + permisos extra del usuario**, los cachea 1 minuto (`IMemoryCache`) y el Superadmin pasa siempre. Si no tienes permiso → 403 o página `SinPermiso`.

> 🗣️ **Demo:** entra como Vendedor e intenta abrir Usuarios → te redirige a SinPermiso. Eso vale oro en la expo.

---

## 9. 📦 Los 10 módulos (qué decir de cada uno)

| # | Módulo | Pantallas clave | Regla de negocio (lo que impresiona) |
|---|---|---|---|
| 1 | 🏠 **Dashboard** | `FormDashboard.cs` / `InicioController.cs:Panel` | KPIs: ventas/compras hoy, stock bajo/crítico, solicitudes pendientes, cajas abiertas, ausentes. Gráfica 7 días (Chart.js) |
| 2 | 👥 **RRHH** | `FormEmpleados.cs`, `FormAsistencia.cs`, `FormVacacionesPermisos.cs`, `FormExpediente.cs` | Flujo vacación: Empleado→Supervisor→RRHH→Aprobada/Rechazada. Asistencia calcula tardanzas vs horario. Expediente = historial salarial + puestos + documentos |
| 3 | 📦 **Inventario** | `FormProductos.cs`, `FormInventario.cs`, `FormMovimientos.cs`, `FormInventarioFisico.cs` | Kardex total. Alertas: Normal/Bajo/Crítico/Sin existencia. Conteo físico: sistema vs físico → diferencia → autorizar ajuste |
| 4 | 🛒 **Compras** | `FormCompras.cs` / `ComprasController.cs` | Al recibir compra → **suma** stock + movimiento ENTRADA automático |
| 5 | 💰 **Ventas + POS** | `FormPos.cs`, `FormVentas.cs` / `PosController.cs` | POS con atajos F2/F4/F6/F8/F10, lector código de barras, calcula cambio, imprime ticket térmico |
| 6 | 💵 **Cajas** | `FormCajas.cs` / `CajasController.cs` | Apertura (fondo) → movimientos → cierre: `esperado = fondo+ventas+entradas-salidas`, `diferencia = contado-esperado`. Cerrada no se edita |
| 7 | 📊 **Reportes** | `FormReportes.cs` / `ReportesController.cs` | Ventas/inventario/RRHH/cajas. Exporta Excel (ClosedXML), PDF (PDFsharp), CSV |
| 8 | 👤 **Seguridad** | `FormUsuarios.cs`, `FormRolesPermisos.cs` | Matriz rol×permiso + permisos extra por usuario, reseteo con `DebeCambiarContrasena` |
| 9 | ⚙️ **Configuración** | `FormConfiguracionEmpresa.cs`, `FormSucursales.cs`, `FormRespaldos.cs` | Empresa, impuesto 13%, sucursales, backups del .db |
| 10 | 📋 **Auditoría** | `FormAuditoria.cs` / `AuditoriaController.cs` | Todo lo crítico: usuario, acción, módulo, entidad, ID, detalle, valores anterior/nuevo, IP, fecha |

---

## 10. ⭐ Los 3 flujos que te van a preguntar

### A) 💰 Vender (el flujo estrella) — `VentasController.cs:43-112`

```
1. Eliges cliente + productos (solo Activos)
2. Valida: si config "permitir_venta_sin_existencia=false"
   y pides 5 pero hay 2 → ❌ "No hay existencia suficiente..."
3. Genera código VEN-001, toma caja abierta del usuario
4. Por cada línea:
     DetalleVenta + producto.Existencia -= cantidad
     + MovimientoInventario SALIDA (anterior/posterior, motivo "Venta")
5. Total = subtotal - descuento + impuesto (15% en código / 13% configurable)
   Cambio = efectivo - total
6. Guarda + auditoría "Venta VEN-XXX registrada por $..."
```

**Anular** (`VentasController.cs:123-154`): no borra. Marca `Anulada`, pide motivo + usuario autorizado, devuelve stock con movimiento DEVOLUCIÓN y audita. **Eso es regla #5 del negocio.**

### B) 📦 Comprar — suma stock

```
Proveedor + productos + precios + descuentos + impuestos
   → estado Recibida → por cada línea: Existencia += cantidad
   + movimiento ENTRADA. Auditoría.
```

### C) 💵 Caja — cuadra dinero

```
Apertura: Caja #01, Juan, fondo $100, 08:00
   ... ventas del turno ...
Cierre: 100 + 850 + 50 - 20 = 980 esperado
        contado 975 → diferencia -5 (queda registrada)
```

---

## 11. 📊 Dashboard: el cerebro visible

Código: `InicioController.cs:21-122`. Hace 6 consultas y arma el `PanelResumen`:

- Ventas/compras **hoy** (solo Completadas/Recibidas)
- Ventas 7 días (rellena días vacíos con 0 para que la gráfica no se rompa)
- Stock bajo (`0 < existencia ≤ mínimo`) vs crítico (`≤ 0`)
- Solicitudes pendientes, cajas abiertas, ausentes (empleados activos sin asistencia hoy)
- Top 5 más vendidos + ventas por método de pago

> 🗣️ Di: *"El dashboard no es adorno: cada número es una consulta en vivo con filtros por estado y fecha, y cada alerta tiene enlace a su módulo."*

---

## 12. 🛠️ Cómo compilar y hacer la demo (sin morir en el intento)

### Requisito
.NET 10 SDK instalado (`dotnet --version`).

### Opción 1 — Web (para exponer en navegador)
```bash
dotnet build Backend/RPE.slnx
dotnet run --project Backend/src/RPE.Web/RPE.Web.csproj
# abre https://localhost:xxxx  → admin / Admin123*
```

### Opción 2 — Escritorio (doble clic)
```bash
dotnet run --project Backend/src/RPE.Escritorio/RPE.Escritorio.csproj
# o doble clic: CompilarEjecutable.bat → deja RPE.exe en el Escritorio
# BD queda en %LOCALAPPDATA%\RPE\rpe.db (o Backend/src/RPE.Web/rpe.db en dev)
```
El `.bat` hace: `clean → restore → publish win-x64 single-file self-contained → copia al Escritorio`. Ver `CompilarEjecutable.bat:22-54`.

### Opción 3 — Pruebas
```bash
dotnet test Tests/RPE.Tests/RPE.Tests.csproj
```
⚠️ `UnitTest1.cs` está vacío (solo `Test1(){}`) — di con honestidad: *"Hay andamiaje de tests; la validación fuerte hoy es por integración manual y auditoría."*

### 🎬 Guion demo de 3 minutos
1. Login `admin` (muestra cookie/sesión) → Dashboard (señala KPIs + alertas)
2. POS: escanea/agrega 2 productos → cobra en efectivo → muestra cambio + ticket
3. Inventario: muestra que bajó el stock + movimiento SALIDA en Kardex
4. Anula la venta (con motivo) → stock se restaura + movimiento DEVOLUCIÓN
5. Caja: muestra apertura/cierre y diferencia
6. Auditoría: busca tu venta anulada (quién/cuándo/IP)

---

## 13. ❓ Preguntas trampa del jurado + respuestas cortas

| Pregunta | Respuesta (memoriza la idea) |
|---|---|
| ¿Por qué SQLite y no SQL Server? | SQLite = cero instalación, 1 archivo, perfecto para demo/pyme. El código ya soporta SQL Server cambiando `Proveedor` en `appsettings.json` (`Program.cs:20-35`). Es escalable sin reescribir. |
| ¿Qué es un ORM? | Mapeador objeto-relacional: escribo C#, él genera SQL. Aquí es EF Core (`RpeContext.cs`). Evita SQL desorganizado. |
| ¿Cómo evitan contraseñas en texto plano? | PBKDF2-SHA256 + salt, 100k iteraciones (`HashContrasena.cs`). Ni el admin puede verlas. |
| ¿Roles o permisos? | Ambos: roles con matriz + permisos extra por usuario, cache 1 min, Superadmin bypass (`Permisos.cs`). |
| ¿Qué pasa si vendo sin stock? | Se bloquea por config `permitir_venta_sin_existencia=false` con mensaje amable (`VentasController.cs:50-62`). |
| ¿Se puede borrar una venta? | No. Solo anular con motivo y devuelve stock (`VentasController.cs:123`). Baja lógica, no delete físico. |
| ¿Dónde se guardan errores? | `MiddlewareErrores` los registra en `LogErrores` y al usuario le muestra mensaje genérico (`Program.cs:124`). |
| ¿Responsive? | Web con Bootstrap sí (PC/tablet/teléfono). POS optimizado para PC con atajos F2-F10. |
| ¿Multi-sucursal? | Sí: `Sucursales` + `SucursalId` en usuarios, productos, ventas, cajas. Traslados como movimientos TRASLADO. |
| ¿Qué falta a futuro? | RPE 2.0: app móvil, biométrico, facturación electrónica, portal empleado (ver `requeriments.txt:1820`). |

---

## 14. 📖 Glosario exprés + guion de cierre

**ERP** = sistema que integra todo (recursos, personal, empresa). **SKU** = código único de producto. **Kardex** = historial de movimientos. **PBKDF2** = algoritmo para hacer hashes lentos y seguros. **Salt** = número aleatorio que hace único cada hash. **Migración** = script versionado que crea/actualiza tablas. **Semilla (seed)** = datos iniciales. **Baja lógica** = desactivar en vez de borrar. **Claims/Cookie** = credencial guardada en navegador. **Middleware** = filtro que intercepta cada petición. **Impuesto 13%** = IVA de El Salvador.

### 🎤 Cierre de 20 segundos
> *"RPE demuestra que con C#, .NET 10 y EF Core se puede construir un ERP real: dos interfaces, una sola lógica, base relacional con auditoría total y seguridad por permisos. Está listo para crecer a multi-sucursal, facturación electrónica y app móvil. Gracias — ¿qué módulo quieren que les demuestre en vivo?"*

---

*📌 Generado para estudio a partir de: `README.md`, `requeriments.txt`, `RpeContext.cs`, `SemillaDatos.cs`, `HashContrasena.cs`, `Program.cs` (Web/Escritorio), `Permisos.cs`, `AutenticacionServicio.cs`, `VentasController.cs`, `InicioController.cs`, `appsettings.json`, `*.csproj`, `CompilarEjecutable.bat`. Si algo falla en vivo, recuerda: el error real está en `LogErrores`, nunca en pantalla. ¡Mucha suerte en tu expo! 🍀*
