using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormDashboard : Form
{
    private readonly Label _lblVentasHoy = new();
    private readonly Label _lblComprasHoy = new();
    private readonly Label _lblTotalProductos = new();
    private readonly Label _lblStockBajo = new();
    private readonly Label _lblEmpleados = new();
    private readonly Label _lblCajasAbiertas = new();

    private readonly DataGridView _gridAlertasStock = new();
    private readonly DataGridView _gridSolicitudesPendientes = new();
    private readonly DataGridView _gridUltimasVentas = new();

    public FormDashboard()
    {
        Text = "Tablero Principal — RPE";
        Width = 1100;
        Height = 680;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        var panelPrincipal = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(12),
            AutoScroll = true
        };
        panelPrincipal.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        panelPrincipal.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        panelPrincipal.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // 1. Barra de encabezado
        var panelHeader = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };
        var lblTitulo = new Label
        {
            Text = $"Bienvenido al Sistema RPE — {Sesion.NombreCompleto}",
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 4, 20, 0)
        };
        var btnRefrescar = new Button
        {
            Text = "🔄 Actualizar Datos",
            Size = new Size(150, 32),
            BackColor = Color.FromArgb(240, 244, 248),
            FlatStyle = FlatStyle.Flat
        };
        btnRefrescar.Click += async (_, _) => await CargarDatosAsync();

        panelHeader.Controls.Add(lblTitulo);
        panelHeader.Controls.Add(btnRefrescar);
        panelPrincipal.Controls.Add(panelHeader, 0, 0);

        // 2. Tarjetas KPI
        var panelKpis = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 1,
            ColumnCount = 6
        };
        for (int i = 0; i < 6; i++)
        {
            panelKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.66F));
        }

        panelKpis.Controls.Add(CrearTarjeta("Ventas de Hoy", _lblVentasHoy, Color.FromArgb(46, 125, 50)), 0, 0);
        panelKpis.Controls.Add(CrearTarjeta("Compras de Hoy", _lblComprasHoy, Color.FromArgb(21, 101, 192)), 1, 0);
        panelKpis.Controls.Add(CrearTarjeta("Productos Activos", _lblTotalProductos, Color.FromArgb(106, 27, 154)), 2, 0);
        panelKpis.Controls.Add(CrearTarjeta("Stock Bajo / Crítico", _lblStockBajo, Color.FromArgb(198, 40, 40)), 3, 0);
        panelKpis.Controls.Add(CrearTarjeta("Empleados Activos", _lblEmpleados, Color.FromArgb(0, 131, 143)), 4, 0);
        panelKpis.Controls.Add(CrearTarjeta("Cajas Abiertas", _lblCajasAbiertas, Color.FromArgb(239, 108, 0)), 5, 0);

        panelPrincipal.Controls.Add(panelKpis, 0, 1);

        // 3. Tablas de detalle / alertas
        var panelGrids = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 1,
            ColumnCount = 3
        };
        panelGrids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
        panelGrids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
        panelGrids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));

        // Grid 1: Stock bajo
        var grupoStock = new GroupBox { Text = "⚠️ Alertas de Inventario (Stock Bajo / Crítico)", Dock = DockStyle.Fill };
        ConfigurarGrid(_gridAlertasStock);
        _gridAlertasStock.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", Width = 70 });
        _gridAlertasStock.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Producto", DataPropertyName = "Nombre", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _gridAlertasStock.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Stock", DataPropertyName = "Stock", Width = 50, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _gridAlertasStock.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Mín.", DataPropertyName = "Minimo", Width = 50, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _gridAlertasStock.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", Width = 80 });
        grupoStock.Controls.Add(_gridAlertasStock);
        panelGrids.Controls.Add(grupoStock, 0, 0);

        // Grid 2: Solicitudes pendientes
        var grupoSolicitudes = new GroupBox { Text = "📋 Solicitudes Pendientes (RRHH)", Dock = DockStyle.Fill };
        ConfigurarGrid(_gridSolicitudesPendientes);
        _gridSolicitudesPendientes.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", DataPropertyName = "Tipo", Width = 85 });
        _gridSolicitudesPendientes.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleado", DataPropertyName = "Empleado", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _gridSolicitudesPendientes.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Detalle", DataPropertyName = "Detalle", Width = 95 });
        _gridSolicitudesPendientes.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Motivo", DataPropertyName = "Motivo", Width = 110 });
        grupoSolicitudes.Controls.Add(_gridSolicitudesPendientes);
        panelGrids.Controls.Add(grupoSolicitudes, 1, 0);

        // Grid 3: Últimas ventas
        var grupoVentas = new GroupBox { Text = "💰 Ventas Recientes", Dock = DockStyle.Fill };
        ConfigurarGrid(_gridUltimasVentas);
        _gridUltimasVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Numero", Width = 75 });
        _gridUltimasVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cliente", DataPropertyName = "Cliente", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _gridUltimasVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", DataPropertyName = "Total", Width = 70, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _gridUltimasVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Hora", DataPropertyName = "Hora", Width = 55 });
        grupoVentas.Controls.Add(_gridUltimasVentas);
        panelGrids.Controls.Add(grupoVentas, 2, 0);

        panelPrincipal.Controls.Add(panelGrids, 0, 2);
        Controls.Add(panelPrincipal);

        Shown += async (_, _) => await CargarDatosAsync();
    }

    private static Control CrearTarjeta(string titulo, Label lblValor, Color colorBorde)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(4),
            BackColor = Color.White,
            Padding = new Padding(8)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(colorBorde, 3);
            e.Graphics.DrawLine(pen, 0, 0, panel.Width, 0);
            using var borderPen = new Pen(Color.FromArgb(224, 224, 224), 1);
            e.Graphics.DrawRectangle(borderPen, 0, 0, panel.Width - 1, panel.Height - 1);
        };

        var lblTit = new Label
        {
            Text = titulo,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
            ForeColor = Color.DimGray,
            Dock = DockStyle.Top,
            Height = 22
        };
        lblValor.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
        lblValor.ForeColor = colorBorde;
        lblValor.Dock = DockStyle.Fill;
        lblValor.TextAlign = ContentAlignment.MiddleLeft;
        lblValor.Text = "...";

        panel.Controls.Add(lblValor);
        panel.Controls.Add(lblTit);
        return panel;
    }

    private static void ConfigurarGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoGenerateColumns = false;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
    }

    private async Task CargarDatosAsync()
    {
        try
        {
            using var db = BaseDatos.Crear();
            var hoy = DateTime.Today;
            var manana = hoy.AddDays(1);

            // 1. KPIs
            var totalVentasHoy = await db.Ventas
                .Where(v => v.Fecha >= hoy && v.Fecha < manana && v.Estado == EstadoDocumento.Completada)
                .SumAsync(v => (decimal?)v.Total) ?? 0m;

            var totalComprasHoy = await db.Compras
                .Where(c => c.Fecha >= hoy && c.Fecha < manana && c.Estado == EstadoDocumento.Completada)
                .SumAsync(c => (decimal?)c.Total) ?? 0m;

            var totalProductos = await db.Productos
                .CountAsync(p => p.Estado == EstadoRegistro.Activo);

            var stockBajoCount = await db.Productos
                .CountAsync(p => p.Estado == EstadoRegistro.Activo && p.Existencia <= p.StockMinimo);

            var totalEmpleados = await db.Empleados
                .CountAsync(e => e.Estado == EstadoEmpleado.Activo && e.EstadoRegistro == EstadoRegistro.Activo);

            var cajasAbiertasCount = await db.Cajas
                .CountAsync(c => c.Estado == EstadoCaja.Abierta);

            _lblVentasHoy.Text = $"${totalVentasHoy:N2}";
            _lblComprasHoy.Text = $"${totalComprasHoy:N2}";
            _lblTotalProductos.Text = totalProductos.ToString("N0");
            _lblStockBajo.Text = stockBajoCount.ToString("N0");
            _lblEmpleados.Text = totalEmpleados.ToString("N0");
            _lblCajasAbiertas.Text = cajasAbiertasCount.ToString("N0");

            // 2. Alertas de Stock
            var stockAlertas = await db.Productos
                .Where(p => p.Estado == EstadoRegistro.Activo && p.Existencia <= p.StockMinimo)
                .OrderBy(p => p.Existencia)
                .Take(25)
                .Select(p => new
                {
                    Codigo = p.Codigo,
                    Nombre = p.Nombre,
                    Stock = p.Existencia,
                    Minimo = p.StockMinimo,
                    Estado = p.Existencia <= 0 ? "SIN STOCK" : (p.Existencia <= p.StockMinimo / 2 ? "CRÍTICO" : "BAJO")
                })
                .ToListAsync();
            _gridAlertasStock.DataSource = stockAlertas;

            // 3. Solicitudes Pendientes (Vacaciones + Permisos)
            var vacacionesPendientes = await db.SolicitudesVacaciones
                .Include(v => v.Empleado)
                .Where(v => v.Estado == EstadoSolicitud.Pendiente)
                .OrderBy(v => v.FechaCreacion)
                .Take(10)
                .Select(v => new
                {
                    Tipo = "Vacaciones",
                    Empleado = v.Empleado != null ? v.Empleado.Nombres + " " + v.Empleado.Apellidos : "",
                    Detalle = $"{v.DiasSolicitados} días ({v.FechaInicio:dd/MM})",
                    Motivo = v.Observaciones != "" ? v.Observaciones : "Vacaciones reglamentarias"
                })
                .ToListAsync();

            var permisosPendientes = await db.PermisosEmpleados
                .Include(p => p.Empleado)
                .Where(p => p.Estado == EstadoSolicitud.Pendiente)
                .OrderBy(p => p.FechaCreacion)
                .Take(10)
                .Select(p => new
                {
                    Tipo = "Permiso (" + p.Tipo.ToString() + ")",
                    Empleado = p.Empleado != null ? p.Empleado.Nombres + " " + p.Empleado.Apellidos : "",
                    Detalle = $"{p.Fecha:dd/MM/yyyy}",
                    Motivo = p.Motivo
                })
                .ToListAsync();

            var listaSolicitudes = vacacionesPendientes.Concat(permisosPendientes).ToList();
            _gridSolicitudesPendientes.DataSource = listaSolicitudes;

            // 4. Últimas Ventas
            var ultimasVentas = await db.Ventas
                .Include(v => v.Cliente)
                .Where(v => v.Estado == EstadoDocumento.Completada)
                .OrderByDescending(v => v.Fecha)
                .Take(20)
                .Select(v => new
                {
                    Numero = v.Codigo,
                    Cliente = v.Cliente != null ? v.Cliente.Nombre : "Consumidor Final",
                    Total = v.Total,
                    Hora = v.Fecha.ToString("HH:mm")
                })
                .ToListAsync();
            _gridUltimasVentas.DataSource = ultimasVentas;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cargar datos del tablero: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
