using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormCompras : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly DataGridView _grid = new();

    private sealed class FilaCompra
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Proveedor { get; set; } = "";
        public string Fecha { get; set; } = "";
        public string Estado { get; set; } = "";
        public decimal Total { get; set; }
        public string MetodoPago { get; set; } = "";
        public string NumeroFactura { get; set; } = "";
        public string Usuario { get; set; } = "";
    }

    public FormCompras()
    {
        Text = "Compras";
        Width = 900;
        Height = 520;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 220;
        toolbar.Items.Add(_txtBuscar);

        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnNueva = new ToolStripButton("Nueva compra") { Enabled = Sesion.TienePermiso("compras.crear") };
        btnNueva.Click += async (_, _) =>
        {
            using var f = new FormCompraNueva();
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNueva);

        var btnDetalle = new ToolStripButton("Ver detalle");
        btnDetalle.Click += async (_, _) => await VerDetalleAsync();
        toolbar.Items.Add(btnDetalle);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 9 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Proveedor", DataPropertyName = "Proveedor", FillWeight = 24 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "Fecha", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", FillWeight = 11 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", DataPropertyName = "Total", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pago", DataPropertyName = "MetodoPago", FillWeight = 11 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "No. factura", DataPropertyName = "NumeroFactura", FillWeight = 11 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Usuario", DataPropertyName = "Usuario", FillWeight = 12 });
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await VerDetalleAsync();
            }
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
        var consulta = db.Compras.Include(c => c.Proveedor).Include(c => c.Usuario).AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(c => c.Codigo.Contains(busqueda)
                || c.Proveedor.Empresa.Contains(busqueda) || c.NumeroFactura.Contains(busqueda));
        }

        var filas = await consulta.OrderByDescending(c => c.Fecha)
            .Select(c => new FilaCompra
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Proveedor = c.Proveedor.Empresa,
                Fecha = c.Fecha.ToString("dd/MM/yyyy"),
                Estado = c.Estado.ToString(),
                Total = c.Total,
                MetodoPago = c.MetodoPago.ToString(),
                NumeroFactura = c.NumeroFactura,
                Usuario = c.Usuario.NombreUsuario
            })
            .ToListAsync();
        _grid.DataSource = filas;
    }

    private FilaCompra? Seleccion() => _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].DataBoundItem as FilaCompra : null;

    private async Task VerDetalleAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione una compra.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new FormCompraDetalle(fila.Id);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }
}

/// <summary>Registrar una compra pendiente con detalle de productos.</summary>
public sealed class FormCompraNueva : Form
{
    private readonly ComboBox _cmbProveedor = new();
    private readonly DateTimePicker _dtpFecha = new() { Format = DateTimePickerFormat.Short };
    private readonly ComboBox _cmbMetodo = new();
    private readonly TextBox _txtNumeroFactura = new();
    private readonly TextBox _txtDescuento = new() { Text = "0" };
    private readonly TextBox _txtImpuesto = new() { Text = "0" };
    private readonly TextBox _txtObservaciones = new();

    private readonly ComboBox _cmbProducto = new();
    private readonly TextBox _txtCantidad = new() { Text = "1" };
    private readonly TextBox _txtPrecio = new();
    private readonly DataGridView _grid = new();
    private readonly Label _lblTotal = new() { Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoSize = true };
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    private readonly List<RPE.Web.Modelos.Entidades.Producto> _productos = new();

    public FormCompraNueva()
    {
        Text = "Nueva compra";
        Width = 920;
        Height = 640;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5F);

        var panelDatos = new Panel { Dock = DockStyle.Top, Height = 160, Padding = new Padding(12, 10, 12, 0) };

        var lblProv = new Label { Text = "Proveedor *", AutoSize = true, Location = new Point(12, 12) };
        panelDatos.Controls.Add(lblProv);
        _cmbProveedor.Location = new Point(12, 34);
        _cmbProveedor.Size = new Size(300, 26);
        _cmbProveedor.DropDownStyle = ComboBoxStyle.DropDownList;
        panelDatos.Controls.Add(_cmbProveedor);

        var lblFecha = new Label { Text = "Fecha", AutoSize = true, Location = new Point(340, 12) };
        panelDatos.Controls.Add(lblFecha);
        _dtpFecha.Location = new Point(340, 34);
        _dtpFecha.Size = new Size(140, 25);
        panelDatos.Controls.Add(_dtpFecha);

        var lblMetodo = new Label { Text = "Método de pago", AutoSize = true, Location = new Point(500, 12) };
        panelDatos.Controls.Add(lblMetodo);
        _cmbMetodo.Location = new Point(500, 34);
        _cmbMetodo.Size = new Size(140, 26);
        _cmbMetodo.DropDownStyle = ComboBoxStyle.DropDownList;
        panelDatos.Controls.Add(_cmbMetodo);

        var lblFactura = new Label { Text = "No. factura", AutoSize = true, Location = new Point(660, 12) };
        panelDatos.Controls.Add(lblFactura);
        _txtNumeroFactura.Location = new Point(660, 34);
        _txtNumeroFactura.Size = new Size(170, 25);
        panelDatos.Controls.Add(_txtNumeroFactura);

        var lblDesc = new Label { Text = "Descuento ($)", AutoSize = true, Location = new Point(12, 72) };
        panelDatos.Controls.Add(lblDesc);
        _txtDescuento.Location = new Point(12, 94);
        _txtDescuento.Size = new Size(110, 25);
        panelDatos.Controls.Add(_txtDescuento);

        var lblImp = new Label { Text = "Impuesto ($)", AutoSize = true, Location = new Point(140, 72) };
        panelDatos.Controls.Add(lblImp);
        _txtImpuesto.Location = new Point(140, 94);
        _txtImpuesto.Size = new Size(110, 25);
        panelDatos.Controls.Add(_txtImpuesto);

        var lblObs = new Label { Text = "Observaciones", AutoSize = true, Location = new Point(270, 72) };
        panelDatos.Controls.Add(lblObs);
        _txtObservaciones.Location = new Point(270, 94);
        _txtObservaciones.Size = new Size(560, 25);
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
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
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
            Text = "Guardar compra",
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
        var proveedores = await db.Proveedores.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Empresa).ToListAsync();
        _cmbProveedor.Items.AddRange(proveedores.Select(p => new ElementoCombo(p.Id, p.Empresa)).ToArray());
        if (proveedores.Count > 0)
        {
            _cmbProveedor.SelectedIndex = 0;
        }

        foreach (var m in Enum.GetValues<MetodoPago>())
        {
            _cmbMetodo.Items.Add(new ElementoCombo((int)m, m.ToString()));
        }

        _cmbMetodo.SelectedIndex = 0;
        await CargarProductosAsync();
        _lblTotal.Text = "Total: $0.00";
    }

    private async Task CargarProductosAsync()
    {
        using var db = BaseDatos.Crear();
        _productos.Clear();
        _productos.AddRange(await db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync());
        _cmbProducto.Items.Clear();
        foreach (var p in _productos)
        {
            _cmbProducto.Items.Add(new ElementoCombo(p.Id, p.Nombre));
        }

        if (_productos.Count > 0)
        {
            _cmbProducto.SelectedIndex = 0;
        }
    }

    private void AgregarLinea(object? sender, EventArgs e)
    {
        if (_cmbProducto.SelectedItem is not ElementoCombo prod)
        {
            return;
        }

        if (!decimal.TryParse(_txtCantidad.Text?.Replace('.', ','), out var cantidad) || cantidad <= 0)
        {
            MessageBox.Show(this, "Cantidad inválida.", "Nueva compra", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!decimal.TryParse(_txtPrecio.Text?.Replace('.', ','), out var precio))
        {
            var producto = _productos.Find(x => x.Id == prod.Id);
            precio = producto?.PrecioCompra ?? 0;
        }

        var nombreProducto = _productos.Find(x => x.Id == prod.Id)?.Nombre ?? prod.Descripcion;foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells[0].Value?.ToString() == prod.Id.ToString())
            {
                row.Cells[2].Value = cantidad;
                row.Cells[3].Value = precio;
                RecalcularFila(row.Index);
                RecalcularTotal();
                _txtCantidad.Text = "1";
                return;
            }
        }

        _grid.Rows.Add(prod.Id, nombreProducto, cantidad, precio, cantidad * precio);
        RecalcularTotal();
        _txtCantidad.Text = "1";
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

    private void RecalcularTotal()
    {
        var subtotal = 0m;
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells[4].Value != null && decimal.TryParse(row.Cells[4].Value?.ToString(), out var st))
            {
                subtotal += st;
            }
        }

        _lblTotal.Text = $"Subtotal: {subtotal:N2}  Total: {(subtotal - ObtenerDecimal(_txtDescuento.Text) + ObtenerDecimal(_txtImpuesto.Text)):N2}";
    }

    private static decimal ObtenerDecimal(string texto) =>
        decimal.TryParse(texto?.Replace('.', ','), out var v) ? v : 0m;

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        if (_cmbProveedor.SelectedItem is not ElementoCombo proveedor)
        {
            _lblError.Text = "Seleccione un proveedor.";
            return;
        }

        if (_grid.Rows.Count == 0)
        {
            _lblError.Text = "Agregue al menos un producto con cantidad mayor a cero.";
            return;
        }

        var detalles = new List<(int ProductoId, decimal Cantidad, decimal Precio)>();
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells[0].Value == null || row.Cells[3].Value == null)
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
        var ultimo = await db.Compras.OrderByDescending(c => c.Id).Select(c => c.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo))
        {
            int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        }

        var subtotal = detalles.Sum(d => d.Cantidad * d.Precio);
        var compra = new RPE.Web.Modelos.Entidades.Compra
        {
            Codigo = $"COM-{num:D3}",
            ProveedorId = proveedor.Id,
            Fecha = _dtpFecha.Value,
            Estado = EstadoDocumento.Pendiente,
            Subtotal = subtotal,
            Descuento = ObtenerDecimal(_txtDescuento.Text),
            Impuesto = ObtenerDecimal(_txtImpuesto.Text),
            Total = subtotal - ObtenerDecimal(_txtDescuento.Text) + ObtenerDecimal(_txtImpuesto.Text),
            MetodoPago = _cmbMetodo.SelectedItem is ElementoCombo metodo ? (MetodoPago)metodo.Id : MetodoPago.Efectivo,
            NumeroFactura = _txtNumeroFactura.Text?.Trim() ?? "",
            Observaciones = _txtObservaciones.Text?.Trim() ?? "",
            UsuarioId = Sesion.UsuarioId
        };

        foreach (var d in detalles)
        {
            compra.Detalles.Add(new RPE.Web.Modelos.Entidades.DetalleCompra
            {
                ProductoId = d.ProductoId,
                Cantidad = d.Cantidad,
                PrecioUnitario = d.Precio
            });
        }

        db.Compras.Add(compra);
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Compras", "Compra", compra.Id,
            $"Compra '{compra.Codigo}' creada por {compra.Total:N2}.");
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Detalle de compra con recibir/anular según estado y permisos.</summary>
public sealed class FormCompraDetalle : Form
{
    private readonly int _id;
    private readonly DataGridView _grid = new();
    private readonly RichTextBox _txtEncabezado = new() { ReadOnly = true, BorderStyle = BorderStyle.None };

    public FormCompraDetalle(int id)
    {
        _id = id;
        Text = "Detalle de compra";
        Width = 780;
        Height = 520;
        StartPosition = FormStartPosition.CenterParent;

        var toolbar = new ToolStrip();
        var btnRecibir = new ToolStripButton("Recibir mercadería") { Enabled = Sesion.TienePermiso("compras.recibir") };
        btnRecibir.Click += async (_, _) => await RecibirAsync();
        toolbar.Items.Add(btnRecibir);

        var btnAnular = new ToolStripButton("Anular") { Enabled = Sesion.TienePermiso("compras.anular") };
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
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Costo", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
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
        var compra = await db.Compras.Include(c => c.Proveedor).Include(c => c.Usuario)
            .Include(c => c.AnuladaPor)
            .Include(c => c.Detalles).ThenInclude(d => d.Producto)
            .AsNoTracking().FirstOrDefaultAsync(c => c.Id == _id);
        if (compra == null)
        {
            Close();
            return;
        }

        Text = $"Detalle: {compra.Codigo}";
        _txtEncabezado.Text =
            $"Compra: {compra.Codigo}  |  Estado: {compra.Estado}\n" +
            $"Proveedor: {compra.Proveedor.Empresa}  |  Fecha: {compra.Fecha:dd/MM/yyyy}\n" +
            $"Pago: {compra.MetodoPago}  |  No. factura: {compra.NumeroFactura}\n" +
            $"Subtotal: {compra.Subtotal:N2}  Descuento: {compra.Descuento:N2}  Impuesto: {compra.Impuesto:N2}  " +
            $"Total: {compra.Total:N2}\n" +
            $"Usuario: {compra.Usuario.NombreUsuario}" +
            (compra.Estado == EstadoDocumento.Anulada ? $"\nAnulada por {compra.AnuladaPor?.NombreUsuario} el {compra.FechaAnulacion:dd/MM/yyyy}: {compra.MotivoAnulacion}" : "");

        _grid.Rows.Clear();
        foreach (var d in compra.Detalles)
        {
            _grid.Rows.Add(d.Producto.Codigo, d.Producto.Nombre, d.Cantidad, d.PrecioUnitario, d.CostoTotal);
        }
    }

    private async Task RecibirAsync()
    {
        using var db = BaseDatos.Crear();
        var compra = await db.Compras.Include(c => c.Detalles).FirstOrDefaultAsync(c => c.Id == _id);
        if (compra == null)
        {
            return;
        }

        if (compra.Estado != EstadoDocumento.Pendiente)
        {
            MessageBox.Show(this, "Solo las compras pendientes pueden recibirse.", "Compra", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        foreach (var d in compra.Detalles)
        {
            var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == d.ProductoId);
            if (producto == null)
            {
                continue;
            }

            var anterior = producto.Existencia;
            producto.Existencia += d.Cantidad;
            if (d.PrecioUnitario > 0)
            {
                producto.PrecioCompra = d.PrecioUnitario;
            }

            db.MovimientosInventario.Add(new RPE.Web.Modelos.Entidades.MovimientoInventario
            {
                ProductoId = producto.Id,
                Tipo = TipoMovimientoInventario.Entrada,
                Cantidad = d.Cantidad,
                ExistenciaAnterior = anterior,
                ExistenciaPosterior = producto.Existencia,
                Motivo = $"Recepción de compra {compra.Codigo}",
                DocumentoRelacionado = compra.Codigo,
                UsuarioId = Sesion.UsuarioId
            });
        }

        compra.Estado = EstadoDocumento.Recibida;
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Compras", "Compra", compra.Id,
            $"Compra '{compra.Codigo}' recibida.");
        await CargarAsync();
    }

    private async Task AnularAsync()
    {
        using var db = BaseDatos.Crear();
        var compra = await db.Compras.FindAsync(_id);
        if (compra == null)
        {
            return;
        }

        if (compra.Estado != EstadoDocumento.Pendiente)
        {
            MessageBox.Show(this, "Solo las compras pendientes pueden anularse.", "Compra", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var motivo = Microsoft.VisualBasic.Interaction.InputBox("Motivo de anulación:", "Anular compra", "", -1, -1);
        if (motivo == null)
        {
            return;
        }

        if (MessageBox.Show(this, $"¿Anular la compra '{compra.Codigo}'?", "Compra",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        compra.Estado = EstadoDocumento.Anulada;
        compra.AnuladaPorId = Sesion.UsuarioId;
        compra.FechaAnulacion = DateTime.Now;
        compra.MotivoAnulacion = motivo.Trim();
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Compras", "Compra", compra.Id,
            $"Compra '{compra.Codigo}' anulada.");
        await CargarAsync();
    }
}