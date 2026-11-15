using RPE.Escritorio.Modulos;
using RPE.Escritorio.Servicios;

namespace RPE.Escritorio;

public sealed class FormPrincipal : Form
{
    private readonly ToolStripStatusLabel _lblUsuario = new();
    private readonly ToolStripStatusLabel _lblRol = new();
    private readonly ToolStripStatusLabel _lblFecha = new();
    private readonly ToolStripStatusLabel _lblBd = new();

    public FormPrincipal()
    {
        Text = $"RPE — Sistema Integral de Gestión Empresarial | Usuario: {Sesion.NombreCompleto}";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        IsMdiContainer = true;
        Font = new Font("Segoe UI", 9.5F);

        var menu = new MenuStrip { Font = new Font("Segoe UI", 9.5F) };

        // 1. Dashboard
        var itemDashboard = new ToolStripMenuItem("🏠 Tablero", null, (_, _) => AbrirModulo<FormDashboard>());
        menu.Items.Add(itemDashboard);

        // 2. Recursos Humanos
        menu.Items.Add(CrearMenuRRHH());

        // 3. Inventario
        menu.Items.Add(CrearMenuInventario());

        // 4. Compras
        var menuCompras = new ToolStripMenuItem("🛒 Compras");
        var itemCompras = new ToolStripMenuItem("Compras", null, (_, _) => AbrirModulo<FormCompras>());
        itemCompras.Enabled = Sesion.TieneAlgunPermiso("compras.ver");
        menuCompras.DropDownItems.Add(itemCompras);
        menu.Items.Add(menuCompras);

        // 5. Ventas
        var menuVentas = new ToolStripMenuItem("💰 Ventas");
        var itemPos = new ToolStripMenuItem("Punto de venta (POS)", null, (_, _) => AbrirModulo<FormPos>());
        itemPos.Enabled = Sesion.TieneAlgunPermiso("pos.ver");
        menuVentas.DropDownItems.Add(itemPos);

        var itemVentas = new ToolStripMenuItem("Historial de Ventas", null, (_, _) => AbrirModulo<FormVentas>());
        itemVentas.Enabled = Sesion.TieneAlgunPermiso("ventas.ver");
        menuVentas.DropDownItems.Add(itemVentas);

        var itemCuentasAbiertas = new ToolStripMenuItem("Cuentas Abiertas / Apartados", null, (_, _) => AbrirModulo<FormCuentasAbiertas>());
        itemCuentasAbiertas.Enabled = Sesion.TieneAlgunPermiso("ventas.ver");
        menuVentas.DropDownItems.Add(itemCuentasAbiertas);

        var itemClientes = new ToolStripMenuItem("Clientes", null, (_, _) => AbrirModulo<FormClientes>());
        itemClientes.Enabled = Sesion.TieneAlgunPermiso("clientes.ver");
        menuVentas.DropDownItems.Add(itemClientes);
        menu.Items.Add(menuVentas);

        // 6. Cajas
        var menuCajas = new ToolStripMenuItem("💵 Cajas");
        var itemCajas = new ToolStripMenuItem("Control de Cajas", null, (_, _) => AbrirModulo<FormCajas>());
        itemCajas.Enabled = Sesion.TieneAlgunPermiso("caja.ver");
        menuCajas.DropDownItems.Add(itemCajas);
        menu.Items.Add(menuCajas);

        // 7. Reportes
        var menuReportes = new ToolStripMenuItem("📊 Reportes");
        var itemReportes = new ToolStripMenuItem("Centro de Reportes", null, (_, _) => AbrirModulo<FormReportes>());
        itemReportes.Enabled = Sesion.TieneAlgunPermiso("reportes.ver");
        menuReportes.DropDownItems.Add(itemReportes);
        menu.Items.Add(menuReportes);

        // 8. Usuarios y Seguridad
        var menuSeguridad = new ToolStripMenuItem("👤 Seguridad");
        var itemUsuarios = new ToolStripMenuItem("Usuarios del Sistema", null, (_, _) => AbrirModulo<FormUsuarios>());
        itemUsuarios.Enabled = Sesion.TieneAlgunPermiso("usuarios.ver");
        menuSeguridad.DropDownItems.Add(itemUsuarios);

        var itemRoles = new ToolStripMenuItem("Roles y Permisos Granulares", null, (_, _) => AbrirModulo<FormRolesPermisos>());
        itemRoles.Enabled = Sesion.TieneAlgunPermiso("roles.ver", "usuarios.ver");
        menuSeguridad.DropDownItems.Add(itemRoles);
        menu.Items.Add(menuSeguridad);

        // 9. Configuración
        var menuConfig = new ToolStripMenuItem("⚙️ Configuración");
        var itemEmpresa = new ToolStripMenuItem("Datos de la Empresa", null, (_, _) => AbrirModulo<FormConfiguracionEmpresa>());
        itemEmpresa.Enabled = Sesion.TieneAlgunPermiso("configuracion.ver");
        menuConfig.DropDownItems.Add(itemEmpresa);

        var itemSucursales = new ToolStripMenuItem("Sucursales", null, (_, _) => AbrirModulo<FormSucursales>());
        itemSucursales.Enabled = Sesion.TieneAlgunPermiso("configuracion.ver");
        menuConfig.DropDownItems.Add(itemSucursales);

        var itemRespaldos = new ToolStripMenuItem("Copias de Seguridad (Backup)", null, (_, _) => AbrirModulo<FormRespaldos>());
        itemRespaldos.Enabled = Sesion.TieneAlgunPermiso("configuracion.ver");
        menuConfig.DropDownItems.Add(itemRespaldos);
        menu.Items.Add(menuConfig);

        // 10. Auditoría
        var menuAuditoria = new ToolStripMenuItem("📋 Auditoría");
        var itemAuditoria = new ToolStripMenuItem("Bitácora de Auditoría", null, (_, _) => AbrirModulo<FormAuditoria>());
        itemAuditoria.Enabled = Sesion.TieneAlgunPermiso("auditoria.ver");
        menuAuditoria.DropDownItems.Add(itemAuditoria);
        menu.Items.Add(menuAuditoria);

        // 11. Cuenta
        var menuCuenta = new ToolStripMenuItem("🔑 Cuenta");
        menuCuenta.DropDownItems.Add(new ToolStripMenuItem("Cambiar contraseña", null, (_, _) => AbrirCambiarContrasena()));
        menuCuenta.DropDownItems.Add(new ToolStripMenuItem("Cerrar sesión", null, (_, _) => Close()));
        menu.Items.Add(menuCuenta);

        MainMenuStrip = menu;
        Controls.Add(menu);

        // Barra de estado
        var estado = new StatusStrip();
        _lblUsuario.Text = $"👤 Usuario: {Sesion.NombreCompleto} ({Sesion.NombreUsuario})";
        _lblUsuario.BorderSides = ToolStripStatusLabelBorderSides.Right;

        _lblRol.Text = Sesion.EsSuperadministrador ? "⭐ Rol: Superadministrador" : "🛡️ Acceso: Estándar";
        _lblRol.BorderSides = ToolStripStatusLabelBorderSides.Right;

        _lblFecha.Text = $"📅 {DateTime.Today:dd/MM/yyyy}";
        _lblFecha.BorderSides = ToolStripStatusLabelBorderSides.Right;

        _lblBd.Text = "🟢 Base de Datos: Conectada (SQLite)";
        _lblBd.Spring = true;
        _lblBd.TextAlign = ContentAlignment.MiddleRight;

        estado.Items.AddRange(new ToolStripItem[] { _lblUsuario, _lblRol, _lblFecha, _lblBd });
        Controls.Add(estado);

        Shown += (_, _) =>
        {
            // Abrir Dashboard automáticamente al iniciar
            AbrirModulo<FormDashboard>();
        };
    }

    private ToolStripMenuItem CrearMenuRRHH()
    {
        var menu = new ToolStripMenuItem("👥 RRHH");

        var itemEmpleados = new ToolStripMenuItem("Empleados", null, (_, _) => AbrirModulo<FormEmpleados>());
        itemEmpleados.Enabled = Sesion.TieneAlgunPermiso("empleados.ver");
        menu.DropDownItems.Add(itemEmpleados);

        var itemAsistencia = new ToolStripMenuItem("Control de Asistencia", null, (_, _) => AbrirModulo<FormAsistencia>());
        itemAsistencia.Enabled = Sesion.TieneAlgunPermiso("asistencia.ver");
        menu.DropDownItems.Add(itemAsistencia);

        var itemVacaciones = new ToolStripMenuItem("Vacaciones", null, (_, _) => AbrirModulo<FormVacaciones>());
        itemVacaciones.Enabled = Sesion.TieneAlgunPermiso("vacaciones.ver");
        menu.DropDownItems.Add(itemVacaciones);

        var itemPermisos = new ToolStripMenuItem("Permisos y Ausencias", null, (_, _) => AbrirModulo<FormPermisosEmpleados>());
        itemPermisos.Enabled = Sesion.TieneAlgunPermiso("permisos.ver");
        menu.DropDownItems.Add(itemPermisos);

        menu.DropDownItems.Add(new ToolStripSeparator());

        var itemDepartamentos = new ToolStripMenuItem("Departamentos", null, (_, _) => AbrirModulo<FormDepartamentos>());
        itemDepartamentos.Enabled = Sesion.TieneAlgunPermiso("departamentos.ver");
        menu.DropDownItems.Add(itemDepartamentos);

        var itemPuestos = new ToolStripMenuItem("Puestos de Trabajo", null, (_, _) => AbrirModulo<FormPuestos>());
        itemPuestos.Enabled = Sesion.TieneAlgunPermiso("puestos.ver");
        menu.DropDownItems.Add(itemPuestos);

        var itemHorarios = new ToolStripMenuItem("Horarios", null, (_, _) => AbrirModulo<FormHorarios>());
        itemHorarios.Enabled = Sesion.TieneAlgunPermiso("horarios.ver");
        menu.DropDownItems.Add(itemHorarios);

        return menu;
    }

    private ToolStripMenuItem CrearMenuInventario()
    {
        var menu = new ToolStripMenuItem("📦 Inventario");

        var itemProductos = new ToolStripMenuItem("Productos", null, (_, _) => AbrirModulo<FormProductos>());
        itemProductos.Enabled = Sesion.TieneAlgunPermiso("productos.ver");
        menu.DropDownItems.Add(itemProductos);

        var itemCategorias = new ToolStripMenuItem("Categorías", null, (_, _) => AbrirModulo(() => new FormCatalogoLista(TipoCatalogo.Categoria)));
        itemCategorias.Enabled = Sesion.TieneAlgunPermiso("productos.ver");
        menu.DropDownItems.Add(itemCategorias);

        var itemMarcas = new ToolStripMenuItem("Marcas", null, (_, _) => AbrirModulo(() => new FormCatalogoLista(TipoCatalogo.Marca)));
        itemMarcas.Enabled = Sesion.TieneAlgunPermiso("productos.ver");
        menu.DropDownItems.Add(itemMarcas);

        var itemUnidades = new ToolStripMenuItem("Unidades de medida", null, (_, _) => AbrirModulo(() => new FormCatalogoLista(TipoCatalogo.UnidadMedida)));
        itemUnidades.Enabled = Sesion.TieneAlgunPermiso("productos.ver");
        menu.DropDownItems.Add(itemUnidades);

        var itemProveedores = new ToolStripMenuItem("Proveedores", null, (_, _) => AbrirModulo<FormProveedores>());
        itemProveedores.Enabled = Sesion.TieneAlgunPermiso("productos.ver");
        menu.DropDownItems.Add(itemProveedores);

        menu.DropDownItems.Add(new ToolStripSeparator());

        var itemExistencias = new ToolStripMenuItem("Existencias de Inventario", null, (_, _) => AbrirModulo<FormInventario>());
        itemExistencias.Enabled = Sesion.TieneAlgunPermiso("inventario.ver");
        menu.DropDownItems.Add(itemExistencias);

        var itemMovimientos = new ToolStripMenuItem("Movimientos (Kardex)", null, (_, _) => AbrirModulo<FormMovimientos>());
        itemMovimientos.Enabled = Sesion.TieneAlgunPermiso("inventario.ver");
        menu.DropDownItems.Add(itemMovimientos);

        var itemInventarioFisico = new ToolStripMenuItem("Inventario físico (Conteo)", null, (_, _) => AbrirModulo<FormInventarioFisico>());
        itemInventarioFisico.Enabled = Sesion.TieneAlgunPermiso("inventariofisico.ver");
        menu.DropDownItems.Add(itemInventarioFisico);

        var itemAjustar = new ToolStripMenuItem("Ajustar stock", null, (_, _) => AbrirModulo<FormAjusteStock>());
        itemAjustar.Enabled = Sesion.TieneAlgunPermiso("inventario.ajustar");
        menu.DropDownItems.Add(itemAjustar);

        return menu;
    }

    private void AbrirModulo<T>() where T : Form, new()
        => AbrirModulo(() => new T());

    private void AbrirModulo(Func<Form> fabrica)
    {
        var nuevo = fabrica();
        foreach (Form hijo in MdiChildren)
        {
            if (hijo.GetType() == nuevo.GetType() && hijo.Text == nuevo.Text)
            {
                hijo.Activate();
                return;
            }
        }

        nuevo.MdiParent = this;
        nuevo.Show();
    }

    private void AbrirCambiarContrasena()
    {
        using var f = new FormCambiarContrasena();
        f.ShowDialog(this);
    }
}