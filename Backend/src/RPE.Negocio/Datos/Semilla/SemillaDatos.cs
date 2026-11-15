using Microsoft.EntityFrameworkCore;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Seguridad;

namespace RPE.Web.Datos.Semilla;

/// <summary>
/// Datos iniciales del sistema: permisos, roles, usuario administrador,
/// catálogos base y configuración empresarial.
/// </summary>
public static class SemillaDatos
{
    /// <summary>Ejecuta la siembra inicial si la base de datos está vacía.</summary>
    public static async Task EjecutarAsync(RpeContext db)
    {
        if (!await db.Permisos.AnyAsync())
        {
            await SembrarPermisos(db);
            await SembrarRolesYPermisos(db);
        }

        if (!await db.Usuarios.AnyAsync())
        {
            await SembrarUsuarioAdministrador(db);
        }
        else
        {
            var admin = await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == "admin");
            if (admin != null)
            {
                admin.Estado = EstadoUsuario.Activo;
                admin.EstadoRegistro = EstadoRegistro.Activo;
                admin.IntentosFallidos = 0;
                admin.BloqueoHasta = null;
                await db.SaveChangesAsync();
            }
        }

        if (!await db.Empresa.AnyAsync())
        {
            await SembrarEmpresa(db);
        }

        if (!await db.Configuraciones.AnyAsync())
        {
            await SembrarConfiguracion(db);
        }

        if (!await db.Sucursales.AnyAsync())
        {
            db.Sucursales.Add(new Sucursal
            {
                Codigo = "SUC-001",
                Nombre = "Sucursal Central",
                Direccion = "San Salvador, El Salvador",
                Responsable = "Administración",
                EsPrincipal = true
            });
        }

        if (!await db.Categorias.AnyAsync())
        {
            db.Categorias.AddRange(
                new Categoria { Codigo = "CAT-001", Nombre = "Electrónica" },
                new Categoria { Codigo = "CAT-002", Nombre = "Computación" },
                new Categoria { Codigo = "CAT-003", Nombre = "Accesorios" },
                new Categoria { Codigo = "CAT-004", Nombre = "Oficina" },
                new Categoria { Codigo = "CAT-005", Nombre = "Hogar" },
                new Categoria { Codigo = "CAT-006", Nombre = "Limpieza" });
        }

        if (!await db.Marcas.AnyAsync())
        {
            db.Marcas.AddRange(
                new Marca { Codigo = "MAR-001", Nombre = "Genérica" },
                new Marca { Codigo = "MAR-002", Nombre = "Logitech" },
                new Marca { Codigo = "MAR-003", Nombre = "HP" },
                new Marca { Codigo = "MAR-004", Nombre = "Lenovo" },
                new Marca { Codigo = "MAR-005", Nombre = "Samsung" });
        }

        if (!await db.UnidadesMedida.AnyAsync())
        {
            db.UnidadesMedida.AddRange(
                new UnidadMedida { Codigo = "UNI-001", Nombre = "Unidad", Simbolo = "u" },
                new UnidadMedida { Codigo = "UNI-002", Nombre = "Caja", Simbolo = "cj" },
                new UnidadMedida { Codigo = "UNI-003", Nombre = "Kilogramo", Simbolo = "kg" },
                new UnidadMedida { Codigo = "UNI-004", Nombre = "Litro", Simbolo = "lt" },
                new UnidadMedida { Codigo = "UNI-005", Nombre = "Metro", Simbolo = "m" });
        }

        if (!await db.Departamentos.AnyAsync())
        {
            db.Departamentos.AddRange(
                new Departamento { Codigo = "DEP-001", Nombre = "Administración" },
                new Departamento { Codigo = "DEP-002", Nombre = "Ventas" },
                new Departamento { Codigo = "DEP-003", Nombre = "Informática" },
                new Departamento { Codigo = "DEP-004", Nombre = "Recursos Humanos" },
                new Departamento { Codigo = "DEP-005", Nombre = "Contabilidad" },
                new Departamento { Codigo = "DEP-006", Nombre = "Inventario" },
                new Departamento { Codigo = "DEP-007", Nombre = "Marketing" },
                new Departamento { Codigo = "DEP-008", Nombre = "Gerencia" });

            await db.SaveChangesAsync();
        }

        if (!await db.Puestos.AnyAsync())
        {
            var informatica = await db.Departamentos.FirstAsync(d => d.Nombre == "Informática");
            var ventas = await db.Departamentos.FirstAsync(d => d.Nombre == "Ventas");
            var gerencia = await db.Departamentos.FirstAsync(d => d.Nombre == "Gerencia");
            var rrhh = await db.Departamentos.FirstAsync(d => d.Nombre == "Recursos Humanos");
            var inventario = await db.Departamentos.FirstAsync(d => d.Nombre == "Inventario");

            db.Puestos.AddRange(
                new Puesto { Codigo = "PUE-001", Nombre = "Gerente General", DepartamentoId = gerencia.Id, SalarioMinimo = 1500, SalarioMaximo = 3000 },
                new Puesto { Codigo = "PUE-002", Nombre = "Desarrollador Junior", Descripcion = "Desarrollo y mantenimiento de sistemas.", DepartamentoId = informatica.Id, SalarioMinimo = 700, SalarioMaximo = 1000 },
                new Puesto { Codigo = "PUE-003", Nombre = "Desarrollador Senior", DepartamentoId = informatica.Id, SalarioMinimo = 1100, SalarioMaximo = 1800 },
                new Puesto { Codigo = "PUE-004", Nombre = "Vendedor", DepartamentoId = ventas.Id, SalarioMinimo = 365, SalarioMaximo = 600 },
                new Puesto { Codigo = "PUE-005", Nombre = "Encargado de Recursos Humanos", DepartamentoId = rrhh.Id, SalarioMinimo = 700, SalarioMaximo = 1000 },
                new Puesto { Codigo = "PUE-006", Nombre = "Encargado de Inventario", DepartamentoId = inventario.Id, SalarioMinimo = 400, SalarioMaximo = 700 });
        }

        await db.SaveChangesAsync();
    }

    private static async Task SembrarPermisos(RpeContext db)
    {
        var permisos = new (string Clave, string Modulo, string Nombre, string Descripcion)[]
        {
            ("dashboard.ver", "Dashboard", "Ver dashboard", "Ver el resumen e indicadores del sistema"),
            ("empleados.ver", "Empleados", "Ver empleados", "Consultar la lista y detalle de empleados"),
            ("empleados.crear", "Empleados", "Crear empleado", "Registrar nuevos empleados"),
            ("empleados.editar", "Empleados", "Editar empleado", "Modificar datos de empleados"),
            ("empleados.eliminar", "Empleados", "Eliminar empleado", "Desactivar empleados"),
            ("expediente.ver", "Empleados", "Ver expediente", "Consultar el expediente del empleado"),
            ("expediente.gestionar", "Empleados", "Gestionar expediente", "Agregar documentos y cambios al expediente"),
            ("departamentos.ver", "Departamentos", "Ver departamentos", "Consultar departamentos"),
            ("departamentos.gestionar", "Departamentos", "Gestionar departamentos", "Crear, editar y desactivar departamentos"),
            ("puestos.ver", "Puestos", "Ver puestos", "Consultar puestos de trabajo"),
            ("puestos.gestionar", "Puestos", "Gestionar puestos", "Crear, editar y desactivar puestos"),
            ("horarios.ver", "Horarios", "Ver horarios", "Consultar horarios laborales"),
            ("horarios.gestionar", "Horarios", "Gestionar horarios", "Crear y editar horarios"),
            ("asistencia.ver", "Asistencia", "Ver asistencia", "Consultar registros de asistencia"),
            ("asistencia.registrar", "Asistencia", "Registrar asistencia", "Registrar entradas y salidas"),
            ("vacaciones.ver", "Vacaciones", "Ver vacaciones", "Consultar solicitudes de vacaciones"),
            ("vacaciones.crear", "Vacaciones", "Crear vacaciones", "Registrar solicitudes de vacaciones"),
            ("vacaciones.aprobar", "Vacaciones", "Aprobar vacaciones", "Aprobar o rechazar solicitudes"),
            ("permisos.ver", "Permisos y ausencias", "Ver permisos", "Consultar permisos y ausencias"),
            ("permisos.crear", "Permisos y ausencias", "Crear permiso", "Registrar permisos y ausencias"),
            ("permisos.aprobar", "Permisos y ausencias", "Aprobar permisos", "Aprobar o rechazar permisos"),
            ("clientes.ver", "Clientes", "Ver clientes", "Consultar clientes"),
            ("clientes.gestionar", "Clientes", "Gestionar clientes", "Crear, editar y desactivar clientes"),
            ("proveedores.ver", "Proveedores", "Ver proveedores", "Consultar proveedores"),
            ("proveedores.gestionar", "Proveedores", "Gestionar proveedores", "Crear, editar y desactivar proveedores"),
            ("productos.ver", "Productos", "Ver productos", "Consultar productos"),
            ("productos.gestionar", "Productos", "Gestionar productos", "Crear, editar y desactivar productos"),
            ("categorias.gestionar", "Productos", "Gestionar categorías", "Crear, editar y desactivar categorías"),
            ("marcas.gestionar", "Productos", "Gestionar marcas", "Crear, editar y desactivar marcas"),
            ("unidades.gestionar", "Productos", "Gestionar unidades", "Crear, editar y desactivar unidades de medida"),
            ("inventario.ver", "Inventario", "Ver inventario", "Consultar existencias y movimientos"),
            ("inventario.movimientos", "Inventario", "Registrar movimientos", "Registrar entradas, salidas y ajustes"),
            ("inventario.ajustar", "Inventario", "Ajustar inventario", "Aplicar ajustes de inventario"),
            ("inventario.eliminar", "Inventario", "Eliminar movimiento", "Eliminar movimientos de inventario"),
            ("inventariofisico.ver", "Inventario", "Ver inventario físico", "Consultar conteos físicos"),
            ("inventariofisico.crear", "Inventario", "Crear inventario físico", "Crear y registrar conteos físicos"),
            ("inventariofisico.autorizar", "Inventario", "Autorizar ajustes", "Autorizar ajustes derivados del conteo"),
            ("compras.ver", "Compras", "Ver compras", "Consultar compras"),
            ("compras.crear", "Compras", "Crear compra", "Registrar compras"),
            ("compras.anular", "Compras", "Anular compra", "Anular compras"),
            ("ventas.ver", "Ventas", "Ver ventas", "Consultar ventas"),
            ("ventas.crear", "Ventas", "Crear venta", "Registrar ventas"),
            ("ventas.anular", "Ventas", "Anular venta", "Anular ventas"),
            ("ventas.imprimir", "Ventas", "Imprimir venta", "Imprimir comprobantes"),
            ("pos.ver", "Punto de venta", "Usar POS", "Acceder al punto de venta"),
            ("caja.ver", "Caja", "Ver caja", "Consultar cajas"),
            ("caja.abrir", "Caja", "Abrir caja", "Abrir cajas"),
            ("caja.movimientos", "Caja", "Movimientos de caja", "Registrar entradas y salidas de caja"),
            ("caja.cerrar", "Caja", "Cerrar caja", "Cerrar cajas"),
            ("reportes.ver", "Reportes", "Ver reportes", "Consultar reportes"),
            ("reportes.exportar", "Reportes", "Exportar reportes", "Exportar reportes a PDF, Excel y CSV"),
            ("usuarios.ver", "Usuarios", "Ver usuarios", "Consultar usuarios"),
            ("usuarios.gestionar", "Usuarios", "Gestionar usuarios", "Crear, editar y desactivar usuarios"),
            ("roles.ver", "Usuarios", "Ver roles", "Consultar roles"),
            ("roles.gestionar", "Usuarios", "Gestionar roles", "Crear, editar y asignar permisos a roles"),
            ("configuracion.ver", "Configuración", "Ver configuración", "Consultar configuración del sistema"),
            ("configuracion.editar", "Configuración", "Editar configuración", "Modificar configuración del sistema"),
            ("auditoria.ver", "Auditoría", "Ver auditoría", "Consultar registros de auditoría"),
            ("auditoria.exportar", "Auditoría", "Exportar auditoría", "Exportar registros de auditoría"),
            ("notificaciones.ver", "Notificaciones", "Ver notificaciones", "Consultar notificaciones"),
            ("respaldos.ver", "Respaldos", "Ver respaldos", "Consultar respaldos"),
            ("respaldos.crear", "Respaldos", "Crear respaldo", "Generar respaldos"),
            ("sucursales.gestionar", "Configuración", "Gestionar sucursales", "Crear, editar y desactivar sucursales")
        };

        foreach (var (clave, modulo, nombre, descripcion) in permisos)
        {
            db.Permisos.Add(new Permiso
            {
                Clave = clave,
                Modulo = modulo,
                Nombre = nombre,
                Descripcion = descripcion,
                EsSistema = true
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task SembrarRolesYPermisos(RpeContext db)
    {
        var permisos = await db.Permisos.ToDictionaryAsync(p => p.Clave, p => p.Id);

        db.Roles.AddRange(
            new Rol { Nombre = "Superadministrador", Descripcion = "Acceso total al sistema.", EsSistema = true },
            new Rol
            {
                Nombre = "Administrador",
                Descripcion = "Gestiona operaciones: empleados, clientes, proveedores, productos, inventario, compras y ventas.",
                EsSistema = true,
                Permisos = RolesDe(permisos, new[]
                {
                    "dashboard.ver",
                    "empleados.ver", "empleados.crear", "empleados.editar",
                    "expediente.ver", "expediente.gestionar",
                    "departamentos.ver", "departamentos.gestionar",
                    "puestos.ver", "puestos.gestionar",
                    "horarios.ver", "horarios.gestionar",
                    "asistencia.ver",
                    "vacaciones.ver",
                    "permisos.ver",
                    "clientes.ver", "clientes.gestionar",
                    "proveedores.ver", "proveedores.gestionar",
                    "productos.ver", "productos.gestionar",
                    "categorias.gestionar", "marcas.gestionar", "unidades.gestionar",
                    "inventario.ver", "inventario.movimientos", "inventario.ajustar",
                    "inventariofisico.ver", "inventariofisico.crear",
                    "compras.ver", "compras.crear",
                    "ventas.ver", "ventas.crear", "ventas.imprimir",
                    "pos.ver",
                    "caja.ver",
                    "reportes.ver", "reportes.exportar",
                    "notificaciones.ver"
                }.Distinct())
            },
            new Rol
            {
                Nombre = "Recursos Humanos",
                Descripcion = "Gestiona personal: empleados, departamentos, puestos, asistencia, vacaciones y permisos.",
                EsSistema = true,
                Permisos = RolesDe(permisos, new[]
                {
                    "dashboard.ver",
                    "empleados.ver", "empleados.crear", "empleados.editar",
                    "expediente.ver", "expediente.gestionar",
                    "departamentos.ver", "departamentos.gestionar",
                    "puestos.ver", "puestos.gestionar",
                    "horarios.ver", "horarios.gestionar",
                    "asistencia.ver", "asistencia.registrar",
                    "vacaciones.ver", "vacaciones.crear", "vacaciones.aprobar",
                    "permisos.ver", "permisos.crear", "permisos.aprobar",
                    "reportes.ver",
                    "notificaciones.ver"
                }.Distinct())
            },
            new Rol
            {
                Nombre = "Supervisor",
                Descripcion = "Consulta empleados, registra asistencia y autoriza solicitudes de su área.",
                EsSistema = true,
                Permisos = RolesDe(permisos, new[]
                {
                    "dashboard.ver",
                    "empleados.ver",
                    "asistencia.ver", "asistencia.registrar",
                    "vacaciones.ver", "vacaciones.aprobar",
                    "permisos.ver", "permisos.aprobar",
                    "inventario.ver",
                    "productos.ver",
                    "reportes.ver",
                    "notificaciones.ver"
                }.Distinct())
            },
            new Rol
            {
                Nombre = "Vendedor",
                Descripcion = "Crea ventas en el POS, consulta clientes, productos y existencias.",
                EsSistema = true,
                Permisos = RolesDe(permisos, new[]
                {
                    "dashboard.ver",
                    "pos.ver",
                    "ventas.ver", "ventas.crear", "ventas.imprimir",
                    "clientes.ver",
                    "productos.ver",
                    "inventario.ver",
                    "caja.ver",
                    "notificaciones.ver"
                }.Distinct())
            },
            new Rol
            {
                Nombre = "Encargado de Inventario",
                Descripcion = "Registra entradas, salidas, ajustes e inventarios físicos.",
                EsSistema = true,
                Permisos = RolesDe(permisos, new[]
                {
                    "dashboard.ver",
                    "productos.ver", "productos.gestionar",
                    "inventario.ver", "inventario.movimientos", "inventario.ajustar",
                    "inventariofisico.ver", "inventariofisico.crear", "inventariofisico.autorizar",
                    "compras.ver",
                    "proveedores.ver",
                    "reportes.ver",
                    "notificaciones.ver"
                }.Distinct())
            },
            new Rol
            {
                Nombre = "Usuario de Consulta",
                Descripcion = "Solo visualiza información autorizada; no modifica datos.",
                EsSistema = true,
                Permisos = RolesDe(permisos, new[]
                {
                    "dashboard.ver",
                    "empleados.ver",
                    "inventario.ver",
                    "productos.ver",
                    "clientes.ver",
                    "ventas.ver",
                    "reportes.ver",
                    "notificaciones.ver"
                }.Distinct())
            });

        await db.SaveChangesAsync();
    }

    private static List<RolPermiso> RolesDe(Dictionary<string, int> permisos, IEnumerable<string> claves)
        => claves
            .Where(permisos.ContainsKey)
            .Select(clave => new RolPermiso { PermisoId = permisos[clave] })
            .ToList();

    private static async Task SembrarUsuarioAdministrador(RpeContext db)
    {
        var rol = await db.Roles.SingleAsync(r => r.Nombre == "Superadministrador");

        var (hash, salt) = HashContrasena.Cifrar("Admin123!");

        db.Usuarios.Add(new Usuario
        {
            Nombres = "Jostyn Alexander",
            Apellidos = "Henríquez Martínez",
            NombreUsuario = "admin",
            Correo = "admin@gruponova.com",
            HashContrasena = hash,
            SaltContrasena = salt,
            RolId = rol.Id,
            EsSuperadministrador = true,
            DebeCambiarContrasena = true,
            FechaCreacion = DateTime.Now
        });

        await db.SaveChangesAsync();
    }

    private static async Task SembrarEmpresa(RpeContext db)
    {
        db.Empresa.Add(new Empresa
        {
            Nombre = "Grupo Nova Empresarial, S.A. de C.V.",
            Direccion = "San Salvador, El Salvador",
            Telefono = "2222-2222",
            Correo = "info@gruponova.com",
            NIT = "0614-010101-101-1",
            Moneda = "USD",
            SimboloMoneda = "$",
            ImpuestoPorcentaje = 13m,
            FormatoDocumento = "FACTURA",
            PrefijoFactura = "FAC",
            CorrelativoFactura = 1,
            PrefijoTicket = "TKT",
            CorrelativoTicket = 1,
            Pais = "SV"
        });

        await db.SaveChangesAsync();
    }

    private static async Task SembrarConfiguracion(RpeContext db)
    {
        var configuraciones = new[]
        {
            ("vacaciones.dias_por_anio", "15", "Vacaciones", "Días de vacaciones por año"),
            ("vacaciones.antiguedad_minima_anios", "1", "Vacaciones", "Años de antigüedad mínima para vacaciones"),
            ("seguridad.intentos_maximos", "5", "Seguridad", "Intentos de inicio de sesión antes de bloquear"),
            ("seguridad.bloqueo_minutos", "15", "Seguridad", "Minutos de bloqueo tras exceder intentos"),
            ("seguridad.expiracion_dias", "90", "Seguridad", "Días de vigencia de la contraseña"),
            ("sesion.minutos_inactividad", "30", "Sesión", "Minutos de inactividad antes de cerrar sesión"),
            ("sesion.sesion_unica", "true", "Sesión", "Permitir una única sesión activa por usuario"),
            ("inventario.permitir_venta_sin_existencia", "false", "Inventario", "Permitir vender sin existencias suficientes"),
            ("empresa.impuesto_default", "13", "Empresa", "Impuesto porcentual por defecto"),
            ("reportes.fila_maxima", "5000", "Reportes", "Máximo de filas en exportaciones")
        };

        foreach (var (clave, valor, grupo, descripcion) in configuraciones)
        {
            db.Configuraciones.Add(new Configuracion
            {
                Clave = clave,
                Valor = valor,
                Grupo = grupo,
                Descripcion = descripcion
            });
        }

        await db.SaveChangesAsync();
    }
}