using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormVentas : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly DataGridView _grid = new();
    private readonly Label _lblResumen = new();

    // Filtros de fecha (integración POS InvoiceHistoryForm)
    private readonly DateTimePicker _dtpDesde = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-30) };
    private readonly DateTimePicker _dtpHasta = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };

    private sealed class FilaVenta
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Cliente { get; set; } = "";
        public string Fecha { get; set; } = "";
        public string Estado { get; set; } = "";
        public decimal Total { get; set; }
        public string MetodoPago { get; set; } = "";
        public string Usuario { get; set; } = "";
    }

    public FormVentas()
    {
        Text = "Historial de Ventas";
        Width = 1000;
        Height = 580;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 200;
        _txtBuscar.Text = "";
        toolbar.Items.Add(new ToolStripLabel("Buscar:"));
        toolbar.Items.Add(_txtBuscar);

        toolbar.Items.Add(new ToolStripLabel("Desde:"));
        toolbar.Items.Add(new ToolStripControlHost(_dtpDesde) { Size = new Size(110, 24) });
        toolbar.Items.Add(new ToolStripLabel("Hasta:"));
        toolbar.Items.Add(new ToolStripControlHost(_dtpHasta) { Size = new Size(110, 24) });

        var btnBuscar = new ToolStripButton("🔍 Filtrar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("🔄 Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnNueva = new ToolStripButton("➕ Nueva venta") { Enabled = Sesion.TienePermiso("ventas.crear") };
        btnNueva.Click += async (_, _) =>
        {
            using var f = new FormVentaNueva();
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNueva);

        var btnDetalle = new ToolStripButton("📄 Ver detalle");
        btnDetalle.Click += async (_, _) => await VerDetalleAsync();
        toolbar.Items.Add(btnDetalle);

        var btnPdf = new ToolStripButton("📴 Exportar PDF");
        btnPdf.Click += async (_, _) => await ExportarPdfAsync();
        toolbar.Items.Add(btnPdf);

        var btnCuentas = new ToolStripButton("📋 Cuentas/Apartados");
        btnCuentas.Click += (_, _) =>
        {
            using var fc = new FormCuentasAbiertas();
            fc.ShowDialog(this);
        };
        toolbar.Items.Add(btnCuentas);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        // Panel resumen inferior
        var pnlResumen = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(10, 8, 10, 0) };
        _lblResumen.Dock = DockStyle.Fill;
        _lblResumen.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _lblResumen.ForeColor = Color.FromArgb(21, 101, 192);
        _lblResumen.TextAlign = ContentAlignment.MiddleLeft;
        pnlResumen.Controls.Add(_lblResumen);
        Controls.Add(pnlResumen);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _grid.ColumnHeadersHeight = 38;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código",     DataPropertyName = "Codigo",     FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cliente",    DataPropertyName = "Cliente",    FillWeight = 26 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha",      DataPropertyName = "Fecha",      FillWeight = 13 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado",     DataPropertyName = "Estado",     FillWeight = 11 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total",      DataPropertyName = "Total",      FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pago",       DataPropertyName = "MetodoPago", FillWeight = 11 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Usuario",    DataPropertyName = "Usuario",    FillWeight = 12 });
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await VerDetalleAsync();
            }
        };
        // Colorear filas alternas
        _grid.RowPrePaint += (_, e) =>
        {
            if (e.RowIndex >= 0)
                _grid.Rows[e.RowIndex].DefaultCellStyle.BackColor =
                    e.RowIndex % 2 == 0 ? Color.White : Color.FromArgb(241, 245, 249);
        };
        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var busqueda = _txtBuscar.Text?.Trim();
        var desde = _dtpDesde.Value.Date;
        var hasta = _dtpHasta.Value.Date.AddDays(1);

        var consulta = db.Ventas.Include(v => v.Usuario).Include(v => v.Cliente).AsNoTracking().AsQueryable();
        consulta = consulta.Where(v => v.Fecha >= desde && v.Fecha < hasta);
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(v => v.Codigo.Contains(busqueda) || (v.Cliente != null && v.Cliente.Nombre.Contains(busqueda)));
        }

        var filas = await consulta.OrderByDescending(v => v.Fecha)
            .Select(v => new FilaVenta
            {
                Id = v.Id,
                Codigo = v.Codigo,
                Cliente = v.Cliente != null ? v.Cliente.Nombre : "Consumidor Final",
                Fecha = v.Fecha.ToString("dd/MM/yyyy HH:mm"),
                Estado = v.Estado.ToString(),
                Total = v.Total,
                MetodoPago = v.MetodoPago.ToString(),
                Usuario = v.Usuario.NombreUsuario
            })
            .ToListAsync();
        _grid.DataSource = filas;

        var totalPeriodo = filas.Where(f => f.Estado == EstadoDocumento.Completada.ToString()).Sum(f => f.Total);
        _lblResumen.Text = $"Mostrando {filas.Count} ventas del {_dtpDesde.Value:dd/MM/yyyy} al {_dtpHasta.Value:dd/MM/yyyy}   |   Total del período (completadas): ${totalPeriodo:N2}";
    }

    private FilaVenta? Seleccion() => _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].DataBoundItem as FilaVenta : null;

    private async Task VerDetalleAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione una venta.", "Ventas", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new FormVentaDetalle(fila.Id);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    /// <summary>Exporta la factura seleccionada como PDF y la abre en el visor del sistema.</summary>
    private async Task ExportarPdfAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione una venta para exportar el PDF.", "Exportar PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            using var db = BaseDatos.Crear();
            var venta = await db.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Include(v => v.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == fila.Id);

            if (venta == null)
            {
                MessageBox.Show("Venta no encontrada.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            ServicioPdf.GenerarYAbrirFactura(venta, this);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al generar PDF: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

/// <summary>Registrar una venta: cliente, productos, pagos y control de existencias.</summary>
public sealed class FormVentaNueva : Form
{
    private readonly ComboBox _cmbCliente = new();
    private readonly ComboBox _cmbMetodo = new();
    private readonly TextBox _txtDescuento = new() { Text = "0" };
    private readonly TextBox _txtEfectivo = new() { Text = "0" };
    private readonly TextBox _txtObservaciones = new();
    private readonly ComboBox _cmbProducto = new();
    private readonly TextBox _txtCantidad = new() { Text = "1" };
    private readonly TextBox _txtPrecio = new();
    private readonly DataGridView _grid = new();
    private readonly Label _lblTotal = new() { Font = new Font("Segoe UI", 11F, FontStyle.Bold), AutoSize = true };
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    private List<RPE.Web.Modelos.Entidades.Producto> _productos = new();
    private bool _permitirSinExistencia;

    public FormVentaNueva()
    {
        Text = "Nueva venta";
        Width = 920;
        Height = 660;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5F);

        var panelDatos = new Panel { Dock = DockStyle.Top, Height = 140, Padding = new Padding(12, 10, 12, 0) };

        var lblCli = new Label { Text = "Cliente", AutoSize = true, Location = new Point(12, 12) };
        panelDatos.Controls.Add(lblCli);
        _cmbCliente.Location = new Point(12, 34);
        _cmbCliente.Size = new Size(300, 26);
        _cmbCliente.DropDownStyle = ComboBoxStyle.DropDownList;
        panelDatos.Controls.Add(_cmbCliente);

        var lblMet = new Label { Text = "Método de pago", AutoSize = true, Location = new Point(340, 12) };
        panelDatos.Controls.Add(lblMet);
        _cmbMetodo.Location = new Point(340, 34);
        _cmbMetodo.Size = new Size(140, 26);
        _cmbMetodo.DropDownStyle = ComboBoxStyle.DropDownList;
        panelDatos.Controls.Add(_cmbMetodo);

        var lblDesc = new Label { Text = "Descuento ($)", AutoSize = true, Location = new Point(500, 12) };
        panelDatos.Controls.Add(lblDesc);
        _txtDescuento.Location = new Point(500, 34);
        _txtDescuento.Size = new Size(90, 25);
        panelDatos.Controls.Add(_txtDescuento);

        var lblEf = new Label { Text = "Efectivo recibido ($)", AutoSize = true, Location = new Point(620, 12) };
        panelDatos.Controls.Add(lblEf);
        _txtEfectivo.Location = new Point(620, 34);
        _txtEfectivo.Size = new Size(120, 25);
        panelDatos.Controls.Add(_txtEfectivo);

        var lblObs = new Label { Text = "Observaciones", AutoSize = true, Location = new Point(12, 72) };
        panelDatos.Controls.Add(lblObs);
        _txtObservaciones.Location = new Point(12, 94);
        _txtObservaciones.Size = new Size(728, 25);
        panelDatos.Controls.Add(_txtObservaciones);

        Controls.Add(panelDatos);

        var panelDetalle = new Panel { Dock = DockStyle.Fill };
        var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(12, 10, 12, 0) };
        barra.Controls.Add(new Label { Text = "Producto:", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
        _cmbProducto.Width = 280;
        _cmbProducto.DropDownStyle = ComboBoxStyle.DropDownList;
        barra.Controls.Add(_cmbProducto);
        barra.Controls.Add(new Label { Text = "Cant.", AutoSize = true, Margin = new Padding(8, 8, 0, 0) });
        _txtCantidad.Width = 60;
        barra.Controls.Add(_txtCantidad);
        barra.Controls.Add(new Label { Text = "Precio $", AutoSize = true, Margin = new Padding(8, 8, 0, 0) });
        _txtPrecio.Width = 80;
        barra.Controls.Add(_txtPrecio);
        var btnAgregar = new Button
        {
            Text = "Agregar",
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(90, 30),
            Margin = new Padding(10, 6, 0, 0)
        };
        btnAgregar.Click += AgregarLinea;
        barra.Controls.Add(btnAgregar);
        panelDetalle.Controls.Add(barra);

        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", Width = 40, FillWeight = 4 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Producto", FillWeight = 46 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cantidad", FillWeight = 12, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Precio", FillWeight = 12, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Subtotal", FillWeight = 14, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.CellValueChanged += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex is 2 or 3)
            {
                RecalcularFila(e.RowIndex);
            }
        };
        _grid.CellEndEdit += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex is 2 or 3)
            {
                RecalcularFila(e.RowIndex);
            }
        };
        panelDetalle.Controls.Add(_grid);

        var panelPie = new Panel { Dock = DockStyle.Bottom, Height = 70 };
        var pie = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 10, 12, 0), FlowDirection = FlowDirection.RightToLeft };
        var btnGuardar = new Button
        {
            Text = "Registrar venta",
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(140, 36)
        };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        pie.Controls.Add(btnGuardar);
        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 36), DialogResult = DialogResult.Cancel };
        pie.Controls.Add(btnCancelar);
        pie.Controls.Add(_lblError);
        pie.Controls.Add(_lblTotal);
        panelPie.Controls.Add(pie);
        panelDetalle.Controls.Add(panelPie);
        panelPie.BringToFront();

        Controls.Add(panelDetalle);
        AcceptButton = btnGuardar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);

        using var db = BaseDatos.Crear();
        var config = await db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == "inventario.permitir_venta_sin_existencia");
        _permitirSinExistencia = config?.Valor == "true";

        _cmbCliente.Items.Add(new ElementoCombo(0, "(Consumidor final)"));
        var clientes = await db.Clientes.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        _cmbCliente.Items.AddRange(clientes.Select(c => new ElementoCombo(c.Id, c.Nombre)).ToArray());
        _cmbCliente.SelectedIndex = 0;

        foreach (var m in Enum.GetValues<MetodoPago>())
        {
            _cmbMetodo.Items.Add(new ElementoCombo((int)m, m.ToString()));
        }

        _cmbMetodo.SelectedIndex = 0;

        _productos = await db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        foreach (var p in _productos)
        {
            _cmbProducto.Items.Add(new ElementoCombo(p.Id, $"{p.Nombre} (ex: {p.Existencia:N0})"));
        }

        if (_productos.Count > 0)
        {
            _cmbProducto.SelectedIndex = 0;
        }

        RecalcularTotal();
    }

    private void AgregarLinea(object? sender, EventArgs e)
    {
        if (_cmbProducto.SelectedItem is not ElementoCombo prod)
        {
            return;
        }

        if (!decimal.TryParse(_txtCantidad.Text?.Replace('.', ','), out var cantidad) || cantidad <= 0)
        {
            MessageBox.Show(this, "Cantidad inválida.", "Nueva venta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var producto = _productos.Find(x => x.Id == prod.Id);
        if (!_permitirSinExistencia && producto != null && cantidad > producto.Existencia)
        {
            MessageBox.Show(this, $"No hay existencia suficiente de '{producto.Nombre}' (disponible: {producto.Existencia:N0}).",
                "Nueva venta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!decimal.TryParse(_txtPrecio.Text?.Replace('.', ','), out var precio))
        {
            precio = producto?.PrecioVenta ?? 0;
        }

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells[0].Value?.ToString() == prod.Id.ToString())
            {
                row.Cells[2].Value = cantidad;
                row.Cells[3].Value = precio;
                RecalcularFila(row.Index);
                _txtCantidad.Text = "1";
                return;
            }
        }

        _grid.Rows.Add(prod.Id, producto?.Nombre ?? prod.Descripcion, cantidad, precio, cantidad * precio);
        _txtCantidad.Text = "1";
        RecalcularTotal();
    }

    private void RecalcularFila(int rowIndex)
    {
        if (_grid.Rows[rowIndex].Cells[2].Value == null || _grid.Rows[rowIndex].Cells[3].Value == null)
        {
            return;
        }

        if (!decimal.TryParse(_grid.Rows[rowIndex].Cells[2].Value?.ToString(), out var cantidad) ||
            !decimal.TryParse(_grid.Rows[rowIndex].Cells[3].Value?.ToString(), out var precio))
        {
            return;
        }

        _grid.Rows[rowIndex].Cells[4].Value = cantidad * precio;
        RecalcularTotal();
    }

    private decimal Subtotal()
    {
        var sub = 0m;
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells[4].Value != null && decimal.TryParse(row.Cells[4].Value?.ToString(), out var st))
            {
                sub += st;
            }
        }

        return sub;
    }

    private void RecalcularTotal()
    {
        var sub = Subtotal();
        var impuesto = sub * 0.15m;
        var total = sub - ObtenerDecimal(_txtDescuento.Text) + impuesto;
        var texto = $"Subtotal: {sub:N2}  IVA(15%): {impuesto:N2}  Total: {total:N2}";
        if (ObtenerDecimal(_txtEfectivo.Text) > 0)
        {
            texto += $"  Cambio: {Math.Max(0, ObtenerDecimal(_txtEfectivo.Text) - total):N2}";
        }

        _lblTotal.Text = texto;
    }

    private static decimal ObtenerDecimal(string texto) =>
        decimal.TryParse(texto?.Replace('.', ','), out var v) ? v : 0m;

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        if (_grid.Rows.Count == 0)
        {
            _lblError.Text = "Agregue al menos un producto.";
            return;
        }

        var detalles = new List<(int ProductoId, decimal Cantidad, decimal Precio)>();
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells[0].Value == null)
            {
                continue;
            }

            if (!int.TryParse(row.Cells[0].Value?.ToString(), out var pid) ||
                !decimal.TryParse(row.Cells[2].Value?.ToString(), out var cantidad) || cantidad <= 0 ||
                !decimal.TryParse(row.Cells[3].Value?.ToString(), out var precio))
            {
                continue;
            }

            detalles.Add((pid, cantidad, precio));
        }

        if (detalles.Count == 0)
        {
            _lblError.Text = "Agregue al menos un producto con cantidad mayor a cero.";
            return;
        }

        using var db = BaseDatos.Crear();
        foreach (var d in detalles)
        {
            var p = await db.Productos.FindAsync(d.ProductoId);
            if (p != null && !_permitirSinExistencia && d.Cantidad > p.Existencia)
            {
                _lblError.Text = $"No hay existencia suficiente de '{p.Nombre}' (disponible: {p.Existencia:N0}).";
                return;
            }
        }

        var ultimo = await db.Ventas.OrderByDescending(v => v.Id).Select(v => v.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo))
        {
            int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        }

        var codigo = $"VEN-{num:D3}";
        var venta = new RPE.Web.Modelos.Entidades.Venta
        {
            Codigo = codigo,
            ClienteId = _cmbCliente.SelectedItem is ElementoCombo cli && cli.Id > 0 ? cli.Id : null,
            Fecha = DateTime.Now,
            Estado = EstadoDocumento.Completada,
            MetodoPago = _cmbMetodo.SelectedItem is ElementoCombo metodo ? (MetodoPago)metodo.Id : MetodoPago.Efectivo,
            EfectivoRecibido = ObtenerDecimal(_txtEfectivo.Text),
            Observaciones = _txtObservaciones.Text?.Trim() ?? "",
            UsuarioId = Sesion.UsuarioId
        };

        var cajaAbierta = await db.Cajas.FirstOrDefaultAsync(c => c.UsuarioId == Sesion.UsuarioId && c.Estado == EstadoCaja.Abierta);
        if (cajaAbierta != null)
        {
            venta.CajaId = cajaAbierta.Id;
        }

        var sub = 0m;
        foreach (var d in detalles)
        {
            var producto = await db.Productos.FindAsync(d.ProductoId);
            if (producto == null)
            {
                continue;
            }

            var st = d.Cantidad * d.Precio;
            sub += st;
            venta.Detalles.Add(new RPE.Web.Modelos.Entidades.DetalleVenta
            {
                ProductoId = producto.Id,
                Cantidad = d.Cantidad,
                PrecioUnitario = d.Precio,
                Descuento = 0,
                Impuesto = 0,
                Subtotal = st,
                TotalLinea = st
            });

            producto.Existencia -= d.Cantidad;
            db.MovimientosInventario.Add(new RPE.Web.Modelos.Entidades.MovimientoInventario
            {
                ProductoId = producto.Id,
                Tipo = TipoMovimientoInventario.Salida,
                Cantidad = d.Cantidad,
                ExistenciaAnterior = producto.Existencia + d.Cantidad,
                ExistenciaPosterior = producto.Existencia,
                Motivo = "Venta",
                DocumentoRelacionado = codigo,
                UsuarioId = Sesion.UsuarioId
            });
        }

        venta.Subtotal = sub;
        venta.Descuento = ObtenerDecimal(_txtDescuento.Text);
        venta.Impuesto = sub * 0.15m;
        venta.Total = sub - ObtenerDecimal(_txtDescuento.Text) + venta.Impuesto;
        venta.Cambio = Math.Max(0, ObtenerDecimal(_txtEfectivo.Text) - venta.Total);

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Ventas", "Venta", venta.Id,
            $"Venta '{venta.Codigo}' registrada por {venta.Total:N2} ({venta.MetodoPago}).");
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Detalle de venta con anulación (restaura existencias).</summary>
public sealed class FormVentaDetalle : Form
{
    private readonly int _id;
    private readonly DataGridView _grid = new();
    private readonly RichTextBox _txtEncabezado = new() { ReadOnly = true, BorderStyle = BorderStyle.None };

    public FormVentaDetalle(int id)
    {
        _id = id;
        Text = "Detalle de venta";
        Width = 780;
        Height = 520;
        StartPosition = FormStartPosition.CenterParent;

        var toolbar = new ToolStrip();
        var btnAnular = new ToolStripButton("Anular venta") { Enabled = Sesion.TienePermiso("ventas.anular") };
        btnAnular.Click += async (_, _) => await AnularAsync();
        toolbar.Items.Add(btnAnular);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _txtEncabezado.Dock = DockStyle.Top;
        _txtEncabezado.Height = 90;
        _txtEncabezado.BackColor = Color.White;
        Controls.Add(_txtEncabezado);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Producto", FillWeight = 46 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cantidad", FillWeight = 12, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Precio", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var venta = await db.Ventas.Include(v => v.Cliente).Include(v => v.Usuario)
            .Include(v => v.AnuladaPor)
            .Include(v => v.Detalles).ThenInclude(d => d.Producto)
            .AsNoTracking().FirstOrDefaultAsync(v => v.Id == _id);
        if (venta == null)
        {
            Close();
            return;
        }

        Text = $"Detalle: {venta.Codigo}";
        _txtEncabezado.Text =
            $"Venta: {venta.Codigo}  |  Estado: {venta.Estado}\n" +
            $"Cliente: {(venta.Cliente != null ? venta.Cliente.Nombre : "Consumidor Final")}  |  Fecha: {venta.Fecha:dd/MM/yyyy HH:mm}\n" +
            $"Pago: {venta.MetodoPago}  |  Efectivo: {venta.EfectivoRecibido:N2}  Cambio: {venta.Cambio:N2}\n" +
            $"Subtotal: {venta.Subtotal:N2}  Descuento: {venta.Descuento:N2}  IVA: {venta.Impuesto:N2}  Total: {venta.Total:N2}\n" +
            $"Usuario: {venta.Usuario.NombreUsuario}" +
            (venta.Estado == EstadoDocumento.Anulada ? $"\nAnulada por {venta.AnuladaPor?.NombreUsuario} el {venta.FechaAnulacion:dd/MM/yyyy}: {venta.MotivoAnulacion}" : "");

        _grid.Rows.Clear();
        foreach (var d in venta.Detalles)
        {
            _grid.Rows.Add(d.Producto.Codigo, d.Producto.Nombre, d.Cantidad, d.PrecioUnitario, d.TotalLinea);
        }
    }

    private async Task AnularAsync()
    {
        using var db = BaseDatos.Crear();
        var venta = await db.Ventas.Include(v => v.Detalles).FirstOrDefaultAsync(v => v.Id == _id);
        if (venta == null)
        {
            return;
        }

        if (venta.Estado != EstadoDocumento.Completada)
        {
            MessageBox.Show(this, "Esta venta no puede anularse.", "Venta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var motivo = Microsoft.VisualBasic.Interaction.InputBox("Motivo de anulación:", "Anular venta", "", -1, -1);
        if (motivo == null)
        {
            return;
        }

        if (MessageBox.Show(this, $"¿Anular la venta '{venta.Codigo}'? Se restaurarán las existencias.",
                "Venta", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        foreach (var d in venta.Detalles)
        {
            var producto = await db.Productos.FindAsync(d.ProductoId);
            if (producto == null)
            {
                continue;
            }

            var anterior = producto.Existencia;
            producto.Existencia += d.Cantidad;
            db.MovimientosInventario.Add(new RPE.Web.Modelos.Entidades.MovimientoInventario
            {
                ProductoId = producto.Id,
                Tipo = TipoMovimientoInventario.Devolucion,
                Cantidad = d.Cantidad,
                ExistenciaAnterior = anterior,
                ExistenciaPosterior = producto.Existencia,
                Motivo = $"Anulación de venta {venta.Codigo}",
                DocumentoRelacionado = venta.Codigo,
                UsuarioId = Sesion.UsuarioId
            });
        }

        venta.Estado = EstadoDocumento.Anulada;
        venta.AnuladaPorId = Sesion.UsuarioId;
        venta.FechaAnulacion = DateTime.Now;
        venta.MotivoAnulacion = motivo.Trim();
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Ventas", "Venta", venta.Id,
            $"Venta '{venta.Codigo}' anulada.");
        await CargarAsync();
    }
}