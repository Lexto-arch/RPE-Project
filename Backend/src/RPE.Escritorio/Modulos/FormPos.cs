using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormPos : Form
{
    // Panel Izquierdo: Catálogo y Búsqueda
    private readonly TextBox _txtBuscar = new();
    private readonly FlowLayoutPanel _pnlCategorias = new();
    private readonly FlowLayoutPanel _pnlProductos = new();
    private readonly Label _lblEstadoCatalogo = new();

    // Panel Derecho: Carrito y Cobro
    private readonly ComboBox _cmbCliente = new();
    private readonly DataGridView _gridCarrito = new();
    private readonly Label _lblSubtotal = new();
    private readonly NumericUpDown _numDescuento = new() { Minimum = 0, Maximum = 99999, DecimalPlaces = 2 };
    private readonly Label _lblImpuesto = new();
    private readonly Label _lblTotal = new();
    private readonly ComboBox _cmbMetodoPago = new();
    private readonly NumericUpDown _numEfectivoRecibido = new() { Minimum = 0, Maximum = 99999, DecimalPlaces = 2 };
    private readonly Label _lblCambio = new();
    private readonly Button _btnPagarExacto = new();
    private readonly Button _btnFinalizarVenta = new();
    private readonly Button _btnGuardarApartado = new();
    private readonly Button _btnLimpiar = new();
    private readonly Button _btnVerCuentas = new();
    private readonly Button _btnImprimir = new();

    // Banner cuenta abierta activa
    private readonly Panel _pnlBannerCuenta = new() { Visible = false };
    private readonly Label _lblBannerInfo = new();

    // Estado interno
    private readonly List<ItemCarrito> _carrito = new();
    private List<Producto> _todosProductos = new();
    private string _categoriaSeleccionada = "TODAS";
    private decimal _tasaIva = 13m;
    private int? _ventaPendienteId = null; // ID de venta pendiente en edición

    public sealed class ItemCarrito
    {
        public int ProductoId { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal TotalLinea => Cantidad * PrecioUnitario;
        public decimal StockDisponible { get; set; }
    }

    public FormPos()
    {
        Text = "Punto de Venta — POS Empresarial RPE";
        Width = 1320;
        Height = 760;
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);
        KeyPreview = true;

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 740,
            Padding = new Padding(8)
        };

        // ==========================================
        // 1. PANEL IZQUIERDO: Búsqueda y Catálogo Visual
        // ==========================================
        var pnlIzq = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6) };

        // Barra de búsqueda rápida
        var pnlBusqueda = new Panel { Dock = DockStyle.Top, Height = 48 };
        var lblBuscar = new Label { Text = "🔍 Buscar / Escanear Código:", Font = PosTheme.BodyBoldFont, AutoSize = true, Location = new Point(0, 4) };
        _txtBuscar.Location = new Point(0, 22);
        _txtBuscar.Width = 480;
        _txtBuscar.Font = new Font("Segoe UI", 11F);
        _txtBuscar.PlaceholderText = "Escriba código de barras, SKU o nombre y presione Enter...";
        _txtBuscar.KeyDown += TxtBuscar_KeyDown;
        pnlBusqueda.Controls.Add(lblBuscar);
        pnlBusqueda.Controls.Add(_txtBuscar);

        // Barra de Categorías Dinámicas
        _pnlCategorias.Dock = DockStyle.Top;
        _pnlCategorias.Height = 44;
        _pnlCategorias.AutoScroll = true;
        _pnlCategorias.WrapContents = false;
        _pnlCategorias.Padding = new Padding(0, 4, 0, 4);

        // Contenedor de Tarjetas de Productos
        _pnlProductos.Dock = DockStyle.Fill;
        _pnlProductos.AutoScroll = true;
        _pnlProductos.BackColor = Color.FromArgb(248, 250, 252);
        _pnlProductos.Padding = new Padding(4);

        _lblEstadoCatalogo.Dock = DockStyle.Bottom;
        _lblEstadoCatalogo.Height = 22;
        _lblEstadoCatalogo.Font = PosTheme.SmallFont;
        _lblEstadoCatalogo.ForeColor = PosTheme.TextSecondary;

        pnlIzq.Controls.Add(_pnlProductos);
        pnlIzq.Controls.Add(_lblEstadoCatalogo);
        pnlIzq.Controls.Add(_pnlCategorias);
        pnlIzq.Controls.Add(pnlBusqueda);
        split.Panel1.Controls.Add(pnlIzq);

        // ==========================================
        // 2. PANEL DERECHO: Carrito, Cliente y Cobro
        // ==========================================
        var pnlDer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6), BackColor = Color.White };

        // Selector de Cliente
        var pnlCliente = new TableLayoutPanel { Dock = DockStyle.Top, Height = 38, ColumnCount = 3 };
        pnlCliente.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        pnlCliente.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pnlCliente.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));

        pnlCliente.Controls.Add(new Label { Text = "Cliente:", Font = PosTheme.BodyBoldFont, Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
        _cmbCliente.Dock = DockStyle.Fill;
        _cmbCliente.DropDownStyle = ComboBoxStyle.DropDownList;
        pnlCliente.Controls.Add(_cmbCliente, 1, 0);

        var btnNuevoCliente = new Button { Text = "➕ Nuevo", Dock = DockStyle.Fill, Height = 28, BackColor = Color.FromArgb(240, 244, 248), FlatStyle = FlatStyle.Flat };
        btnNuevoCliente.Click += async (_, _) =>
        {
            using var f = new FormClienteEditar(null);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarClientesAsync();
            }
        };
        pnlCliente.Controls.Add(btnNuevoCliente, 2, 0);

        // Grilla del Carrito de Compras
        ConfigurarGridCarrito();

        // Panel de Totales y Métodos de Pago
        var pnlTotales = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 260,
            ColumnCount = 2,
            RowCount = 7,
            Padding = new Padding(10, 6, 10, 6),
            BackColor = Color.FromArgb(248, 250, 252),
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
        };
        // Columna izquierda: ancho fijo de 145px para que las etiquetas NUNCA se corten
        pnlTotales.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        pnlTotales.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        // Alturas fijas por fila
        pnlTotales.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); // Subtotal
        pnlTotales.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // Descuento
        pnlTotales.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); // IVA
        pnlTotales.RowStyles.Add(new RowStyle(SizeType.Absolute, 46)); // Total
        pnlTotales.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // Metodo pago
        pnlTotales.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // Efectivo
        pnlTotales.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // Cambio

        void AgregarFilaTotal(string etiqueta, Control control, int fila)
        {
            var lbl = new Label
            {
                Text = etiqueta,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(2, 0, 6, 0),
            };
            control.Dock = DockStyle.Fill;
            pnlTotales.Controls.Add(lbl, 0, fila);
            pnlTotales.Controls.Add(control, 1, fila);
        }

        _lblSubtotal.Text = "$0.00";
        _lblSubtotal.Font = PosTheme.BodyBoldFont;
        _lblSubtotal.TextAlign = ContentAlignment.MiddleRight;
        AgregarFilaTotal("Subtotal:", _lblSubtotal, 0);

        _numDescuento.ValueChanged += (_, _) => ActualizarTotales();
        AgregarFilaTotal("Descuento ($):", _numDescuento, 1);

        _lblImpuesto.Text = "$0.00";
        _lblImpuesto.Font = PosTheme.SmallFont;
        _lblImpuesto.TextAlign = ContentAlignment.MiddleRight;
        AgregarFilaTotal("IVA (13% Incl.):", _lblImpuesto, 2);

        _lblTotal.Text = "$0.00";
        _lblTotal.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        _lblTotal.ForeColor = Color.FromArgb(22, 163, 74);
        _lblTotal.TextAlign = ContentAlignment.MiddleRight;
        AgregarFilaTotal("TOTAL A PAGAR:", _lblTotal, 3);

        _cmbMetodoPago.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbMetodoPago.Items.AddRange(new object[] { MetodoPago.Efectivo, MetodoPago.Tarjeta, MetodoPago.Transferencia, MetodoPago.Otro });
        _cmbMetodoPago.SelectedIndex = 0;
        _cmbMetodoPago.SelectedIndexChanged += (_, _) =>
        {
            var esEfectivo = (MetodoPago)_cmbMetodoPago.SelectedItem! == MetodoPago.Efectivo;
            _numEfectivoRecibido.Enabled = esEfectivo;
            _btnPagarExacto.Enabled = esEfectivo;
            ActualizarTotales();
        };
        AgregarFilaTotal("Método de Pago:", _cmbMetodoPago, 4);

        var pnlEfectivo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        pnlEfectivo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        pnlEfectivo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        _numEfectivoRecibido.ValueChanged += (_, _) => ActualizarTotales();
        pnlEfectivo.Controls.Add(_numEfectivoRecibido, 0, 0);

        _btnPagarExacto.Text = "Exacto";
        _btnPagarExacto.Dock = DockStyle.Fill;
        _btnPagarExacto.Click += (_, _) =>
        {
            if (decimal.TryParse(_lblTotal.Text.Replace("$", ""), out var tot))
            {
                _numEfectivoRecibido.Value = tot;
            }
        };
        pnlEfectivo.Controls.Add(_btnPagarExacto, 1, 0);
        AgregarFilaTotal("Efectivo Recibido:", pnlEfectivo, 5);

        _lblCambio.Text = "$0.00";
        _lblCambio.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _lblCambio.ForeColor = Color.FromArgb(21, 101, 192);
        _lblCambio.TextAlign = ContentAlignment.MiddleRight;
        AgregarFilaTotal("Cambio / Vuelto:", _lblCambio, 6);

        // Barra inferior de botones de acción
        var pnlAcciones = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(4)
        };

        _btnFinalizarVenta.Text = "✅ Cobrar (F10)";
        _btnFinalizarVenta.Size = new Size(160, 40);
        _btnFinalizarVenta.BackColor = Color.FromArgb(22, 163, 74);
        _btnFinalizarVenta.ForeColor = Color.White;
        _btnFinalizarVenta.Font = PosTheme.BodyBoldFont;
        _btnFinalizarVenta.FlatStyle = FlatStyle.Flat;
        _btnFinalizarVenta.Click += async (_, _) => await FinalizarVentaAsync(false);

        _btnGuardarApartado.Text = "📋 Apartado (F8)";
        _btnGuardarApartado.Size = new Size(140, 40);
        _btnGuardarApartado.BackColor = Color.FromArgb(217, 119, 6);
        _btnGuardarApartado.ForeColor = Color.White;
        _btnGuardarApartado.Font = PosTheme.BodyBoldFont;
        _btnGuardarApartado.FlatStyle = FlatStyle.Flat;
        _btnGuardarApartado.Click += async (_, _) => await FinalizarVentaAsync(true);

        _btnImprimir.Text = "🖨️ Imprimir (F9)";
        _btnImprimir.Size = new Size(140, 40);
        _btnImprimir.BackColor = Color.FromArgb(37, 99, 235);
        _btnImprimir.ForeColor = Color.White;
        _btnImprimir.Font = PosTheme.BodyFont;
        _btnImprimir.FlatStyle = FlatStyle.Flat;
        _btnImprimir.Enabled = false; // Se activa tras cobrar
        _btnImprimir.Click += (_, _) => ImprimirUltimaVenta();

        _btnVerCuentas.Text = "📋 Cuentas Abiertas (F7)";
        _btnVerCuentas.Size = new Size(170, 40);
        _btnVerCuentas.BackColor = Color.FromArgb(100, 116, 139);
        _btnVerCuentas.ForeColor = Color.White;
        _btnVerCuentas.Font = PosTheme.BodyFont;
        _btnVerCuentas.FlatStyle = FlatStyle.Flat;
        _btnVerCuentas.Click += async (_, _) => await AbrirCuentasAbiertasAsync();

        _btnLimpiar.Text = "🧹 Limpiar (ESC)";
        _btnLimpiar.Size = new Size(120, 40);
        _btnLimpiar.BackColor = Color.FromArgb(240, 244, 248);
        _btnLimpiar.Font = PosTheme.BodyFont;
        _btnLimpiar.FlatStyle = FlatStyle.Flat;
        _btnLimpiar.Click += (_, _) => LimpiarCarrito();

        // Banner cuenta activa
        _pnlBannerCuenta.Dock = DockStyle.Bottom;
        _pnlBannerCuenta.Height = 36;
        _pnlBannerCuenta.BackColor = Color.FromArgb(217, 119, 6);
        _pnlBannerCuenta.Padding = new Padding(10, 0, 10, 0);
        _lblBannerInfo.Dock = DockStyle.Fill;
        _lblBannerInfo.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblBannerInfo.ForeColor = Color.White;
        _lblBannerInfo.TextAlign = ContentAlignment.MiddleLeft;
        var btnSalirCuenta = new Button
        {
            Text = "✖ Nueva Venta", Dock = DockStyle.Right, Width = 120,
            BackColor = Color.FromArgb(180, 83, 9), ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Font = PosTheme.SmallFont
        };
        btnSalirCuenta.FlatAppearance.BorderSize = 0;
        btnSalirCuenta.Click += (_, _) => { _ventaPendienteId = null; LimpiarCarrito(); _pnlBannerCuenta.Visible = false; };
        _pnlBannerCuenta.Controls.Add(_lblBannerInfo);
        _pnlBannerCuenta.Controls.Add(btnSalirCuenta);

        pnlAcciones.Controls.Add(_btnFinalizarVenta);
        pnlAcciones.Controls.Add(_btnGuardarApartado);
        pnlAcciones.Controls.Add(_btnImprimir);
        pnlAcciones.Controls.Add(_btnVerCuentas);
        pnlAcciones.Controls.Add(_btnLimpiar);

        pnlDer.Controls.Add(_gridCarrito);
        pnlDer.Controls.Add(pnlTotales);
        pnlDer.Controls.Add(pnlAcciones);
        pnlDer.Controls.Add(_pnlBannerCuenta);
        pnlDer.Controls.Add(pnlCliente);
        split.Panel2.Controls.Add(pnlDer);

        Controls.Add(split);

        KeyDown += FormPos_KeyDown;

        Shown += async (_, _) =>
        {
            await CargarConfiguracionEmpresaAsync();
            await CargarClientesAsync();
            await CargarCategoriasAsync();
            await CargarProductosAsync();
            _txtBuscar.Focus();
        };
    }

    private void ConfigurarGridCarrito()
    {
        _gridCarrito.Dock = DockStyle.Fill;
        _gridCarrito.ReadOnly = false;
        _gridCarrito.AllowUserToAddRows = false;
        _gridCarrito.AllowUserToDeleteRows = false;
        _gridCarrito.RowHeadersVisible = false;
        _gridCarrito.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _gridCarrito.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _gridCarrito.BackgroundColor = Color.White;
        _gridCarrito.RowTemplate.Height = 36;
        _gridCarrito.Font = PosTheme.BodyFont;

        _gridCarrito.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", ReadOnly = true, FillWeight = 16 });
        _gridCarrito.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Producto", DataPropertyName = "Nombre", ReadOnly = true, FillWeight = 38 });
        _gridCarrito.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cant.", DataPropertyName = "Cantidad", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        _gridCarrito.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "P.Unit", DataPropertyName = "PrecioUnitario", ReadOnly = true, FillWeight = 16, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _gridCarrito.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", DataPropertyName = "TotalLinea", ReadOnly = true, FillWeight = 16, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });

        var btnColSumar = new DataGridViewButtonColumn { HeaderText = "+", Text = "+", UseColumnTextForButtonValue = true, Width = 35 };
        var btnColRestar = new DataGridViewButtonColumn { HeaderText = "-", Text = "-", UseColumnTextForButtonValue = true, Width = 35 };
        var btnColEliminar = new DataGridViewButtonColumn { HeaderText = "X", Text = "🗑️", UseColumnTextForButtonValue = true, Width = 40 };

        _gridCarrito.Columns.Add(btnColSumar);
        _gridCarrito.Columns.Add(btnColRestar);
        _gridCarrito.Columns.Add(btnColEliminar);

        _gridCarrito.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= _carrito.Count) return;
            var item = _carrito[e.RowIndex];

            if (e.ColumnIndex == 5) // +
            {
                if (item.Cantidad + 1 > item.StockDisponible)
                {
                    MessageBox.Show($"Stock insuficiente. Solo hay {item.StockDisponible:N0} unidades disponibles.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                item.Cantidad++;
                RefrescarCarrito();
            }
            else if (e.ColumnIndex == 6) // -
            {
                if (item.Cantidad > 1)
                {
                    item.Cantidad--;
                    RefrescarCarrito();
                }
                else
                {
                    _carrito.RemoveAt(e.RowIndex);
                    RefrescarCarrito();
                }
            }
            else if (e.ColumnIndex == 7) // Eliminar
            {
                _carrito.RemoveAt(e.RowIndex);
                RefrescarCarrito();
            }
        };

        _gridCarrito.CellEndEdit += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < _carrito.Count && e.ColumnIndex == 2)
            {
                var val = _gridCarrito.Rows[e.RowIndex].Cells[2].Value?.ToString();
                if (decimal.TryParse(val, out var nuevaCant) && nuevaCant > 0)
                {
                    var it = _carrito[e.RowIndex];
                    if (nuevaCant > it.StockDisponible)
                    {
                        MessageBox.Show($"Stock insuficiente ({it.StockDisponible:N0} disponibles).", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        it.Cantidad = it.StockDisponible > 0 ? it.StockDisponible : 1;
                    }
                    else
                    {
                        it.Cantidad = nuevaCant;
                    }
                }
                RefrescarCarrito();
            }
        };
    }

    private void FormPos_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F10)
        {
            e.Handled = true;
            _btnFinalizarVenta.PerformClick();
        }
        else if (e.KeyCode == Keys.F9)
        {
            e.Handled = true;
            ImprimirUltimaVenta();
        }
        else if (e.KeyCode == Keys.F8)
        {
            e.Handled = true;
            _btnGuardarApartado.PerformClick();
        }
        else if (e.KeyCode == Keys.F7)
        {
            e.Handled = true;
            _btnVerCuentas.PerformClick();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.Handled = true;
            LimpiarCarrito();
        }
    }

    private async Task CargarConfiguracionEmpresaAsync()
    {
        using var db = BaseDatos.Crear();
        var emp = await db.Empresa.FirstOrDefaultAsync();
        if (emp != null)
        {
            _tasaIva = emp.ImpuestoPorcentaje;
        }
    }

    private async Task CargarClientesAsync()
    {
        using var db = BaseDatos.Crear();
        var clientes = await db.Clientes.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        _cmbCliente.Items.Clear();
        _cmbCliente.Items.Add(new ElementoCombo(0, "Consumidor Final"));
        foreach (var c in clientes)
        {
            _cmbCliente.Items.Add(new ElementoCombo(c.Id, $"{c.Nombre} ({c.DuiNit})"));
        }
        _cmbCliente.SelectedIndex = 0;
    }

    private async Task CargarCategoriasAsync()
    {
        _pnlCategorias.Controls.Clear();
        using var db = BaseDatos.Crear();
        var categorias = await db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();

        var btnTodas = CrearBotonCategoria("TODAS");
        _pnlCategorias.Controls.Add(btnTodas);

        foreach (var cat in categorias)
        {
            var btnCat = CrearBotonCategoria(cat.Nombre);
            _pnlCategorias.Controls.Add(btnCat);
        }
    }

    private Button CrearBotonCategoria(string nombre)
    {
        var esActivo = _categoriaSeleccionada.Equals(nombre, StringComparison.OrdinalIgnoreCase);
        var btn = new Button
        {
            Text = nombre,
            Height = 32,
            AutoSize = true,
            BackColor = esActivo ? Color.FromArgb(15, 23, 42) : Color.FromArgb(240, 244, 248),
            ForeColor = esActivo ? Color.White : Color.FromArgb(15, 23, 42),
            Font = PosTheme.BodyBoldFont,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(2, 0, 4, 0),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (_, _) =>
        {
            _categoriaSeleccionada = nombre;
            // Actualizar estilo visual de botones
            foreach (Control c in _pnlCategorias.Controls)
            {
                if (c is Button b)
                {
                    var activa = b.Text.Equals(_categoriaSeleccionada, StringComparison.OrdinalIgnoreCase);
                    b.BackColor = activa ? Color.FromArgb(15, 23, 42) : Color.FromArgb(240, 244, 248);
                    b.ForeColor = activa ? Color.White : Color.FromArgb(15, 23, 42);
                }
            }
            FiltrarYRenderizarProductos();
        };
        return btn;
    }

    private async Task CargarProductosAsync()
    {
        using var db = BaseDatos.Crear();
        _todosProductos = await db.Productos
            .Include(p => p.Categoria)
            .Where(p => p.Estado == EstadoRegistro.Activo)
            .OrderBy(p => p.Nombre)
            .ToListAsync();

        FiltrarYRenderizarProductos();
    }

    private void FiltrarYRenderizarProductos()
    {
        _pnlProductos.SuspendLayout();
        _pnlProductos.Controls.Clear();

        var query = _todosProductos.AsEnumerable();
        if (!_categoriaSeleccionada.Equals("TODAS", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(p => p.Categoria != null && p.Categoria.Nombre.Equals(_categoriaSeleccionada, StringComparison.OrdinalIgnoreCase));
        }

        var texto = _txtBuscar.Text.Trim();
        if (!string.IsNullOrWhiteSpace(texto))
        {
            query = query.Where(p => p.Nombre.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                                     p.Codigo.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                                     p.SKU.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                                     p.CodigoBarras.Contains(texto, StringComparison.OrdinalIgnoreCase));
        }

        var lista = query.ToList();
        _lblEstadoCatalogo.Text = $"Mostrando {lista.Count} productos disponibles.";

        foreach (var prod in lista)
        {
            _pnlProductos.Controls.Add(CrearTarjetaProducto(prod));
        }

        _pnlProductos.ResumeLayout();
    }

    private Control CrearTarjetaProducto(Producto p)
    {
        var card = new Panel
        {
            Size = new Size(185, 110),
            Margin = new Padding(6),
            BackColor = Color.White,
            Padding = new Padding(8),
            Cursor = Cursors.Hand
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(PosTheme.BorderColor, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var lblCodigo = new Label
        {
            Text = p.Codigo,
            Font = PosTheme.SmallFont,
            ForeColor = PosTheme.TextSecondary,
            Dock = DockStyle.Top,
            Height = 16
        };

        var lblNombre = new Label
        {
            Text = p.Nombre,
            Font = PosTheme.BodyBoldFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 36,
            AutoEllipsis = true
        };

        var pnlInferior = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 32, ColumnCount = 2 };
        pnlInferior.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        pnlInferior.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var colorStock = p.Existencia <= 0 ? Color.FromArgb(220, 38, 38) : (p.Existencia <= p.StockMinimo ? Color.FromArgb(217, 119, 6) : Color.FromArgb(22, 163, 74));
        var lblStock = new Label
        {
            Text = $"Stock: {p.Existencia:N0}",
            Font = PosTheme.SmallFont,
            ForeColor = colorStock,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var lblPrecio = new Label
        {
            Text = $"${p.PrecioVenta:N2}",
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight
        };

        pnlInferior.Controls.Add(lblStock, 0, 0);
        pnlInferior.Controls.Add(lblPrecio, 1, 0);

        card.Controls.Add(pnlInferior);
        card.Controls.Add(lblNombre);
        card.Controls.Add(lblCodigo);

        void OnClick(object? _, EventArgs __) => AgregarAlCarrito(p);
        card.Click += OnClick;
        lblCodigo.Click += OnClick;
        lblNombre.Click += OnClick;
        lblStock.Click += OnClick;
        lblPrecio.Click += OnClick;

        return card;
    }

    private void TxtBuscar_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;

            var texto = _txtBuscar.Text.Trim();
            if (string.IsNullOrWhiteSpace(texto)) return;

            // Búsqueda exacta por código de barras o código
            var coincidencia = _todosProductos.FirstOrDefault(p =>
                p.CodigoBarras.Equals(texto, StringComparison.OrdinalIgnoreCase) ||
                p.Codigo.Equals(texto, StringComparison.OrdinalIgnoreCase) ||
                p.SKU.Equals(texto, StringComparison.OrdinalIgnoreCase));

            if (coincidencia != null)
            {
                AgregarAlCarrito(coincidencia);
                _txtBuscar.Clear();
            }
            else
            {
                FiltrarYRenderizarProductos();
            }
        }
    }

    private void AgregarAlCarrito(Producto p)
    {
        if (p.Existencia <= 0)
        {
            MessageBox.Show($"El producto '{p.Nombre}' no tiene existencias disponibles.", "Sin Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var existente = _carrito.FirstOrDefault(x => x.ProductoId == p.Id);
        if (existente != null)
        {
            if (existente.Cantidad + 1 > p.Existencia)
            {
                MessageBox.Show($"Stock máximo alcanzado ({p.Existencia:N0} disponibles).", "Stock Insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            existente.Cantidad++;
        }
        else
        {
            _carrito.Add(new ItemCarrito
            {
                ProductoId = p.Id,
                Codigo = p.Codigo,
                Nombre = p.Nombre,
                Cantidad = 1,
                PrecioUnitario = p.PrecioVenta,
                StockDisponible = p.Existencia
            });
        }

        RefrescarCarrito();
    }

    private void RefrescarCarrito()
    {
        _gridCarrito.DataSource = null;
        _gridCarrito.DataSource = _carrito.ToList();
        ActualizarTotales();
    }

    private void ActualizarTotales()
    {
        var subtotal = _carrito.Sum(x => x.TotalLinea);
        var descuento = _numDescuento.Value;
        if (descuento > subtotal)
        {
            descuento = subtotal;
            _numDescuento.Value = descuento;
        }

        var baseImponible = subtotal - descuento;
        var impuesto = Math.Round(baseImponible * (_tasaIva / (100m + _tasaIva)), 2);
        var total = baseImponible;

        _lblSubtotal.Text = $"${subtotal:N2}";
        _lblImpuesto.Text = $"${impuesto:N2}";
        _lblTotal.Text = $"${total:N2}";

        var recibido = _numEfectivoRecibido.Value;
        var cambio = (MetodoPago)_cmbMetodoPago.SelectedItem! == MetodoPago.Efectivo ? Math.Max(0, recibido - total) : 0;
        _lblCambio.Text = $"${cambio:N2}";
    }

    private void LimpiarCarrito()
    {
        _carrito.Clear();
        _numDescuento.Value = 0;
        _numEfectivoRecibido.Value = 0;
        _txtBuscar.Clear();
        _ventaPendienteId = null;
        _pnlBannerCuenta.Visible = false;
        _btnImprimir.Enabled = false;
        RefrescarCarrito();
        _txtBuscar.Focus();
    }

    // ── Última venta registrada para impresión inmediata ──────
    private Venta? _ultimaVentaImprimible;

    private void ImprimirUltimaVenta()
    {
        if (_ultimaVentaImprimible == null)
        {
            MessageBox.Show("No hay una venta reciente para imprimir. Finalice una venta primero.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ThermalPrintService.ImprimirTicket(_ultimaVentaImprimible, this);
    }

    private async Task AbrirCuentasAbiertasAsync()
    {
        using var f = new FormCuentasAbiertas();
        if (f.ShowDialog(this) == DialogResult.OK && f.VentaSeleccionadaId.HasValue)
        {
            await CargarVentaPendienteAsync(f.VentaSeleccionadaId.Value);
        }
    }

    /// <summary>Carga una venta pendiente (apartado) en el carrito para continuar el cobro.</summary>
    private async Task CargarVentaPendienteAsync(int ventaId)
    {
        try
        {
            using var db = BaseDatos.Crear();
            var venta = await db.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Detalles).ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(v => v.Id == ventaId && v.Estado == EstadoDocumento.Pendiente);

            if (venta == null)
            {
                MessageBox.Show("No se encontró el apartado seleccionado.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Limpiar carrito previo
            _carrito.Clear();
            _numDescuento.Value = venta.Descuento;

            // Cargar items del apartado al carrito
            foreach (var det in venta.Detalles)
            {
                if (det.Producto == null) continue;
                _carrito.Add(new ItemCarrito
                {
                    ProductoId       = det.ProductoId,
                    Codigo           = det.Producto.Codigo,
                    Nombre           = det.Producto.Nombre,
                    Cantidad         = det.Cantidad,
                    PrecioUnitario   = det.PrecioUnitario,
                    StockDisponible  = det.Producto.Existencia + det.Cantidad // stock actual + lo reservado
                });
            }

            // Seleccionar cliente
            if (venta.ClienteId.HasValue)
            {
                for (int i = 0; i < _cmbCliente.Items.Count; i++)
                {
                    if (_cmbCliente.Items[i] is ElementoCombo ec && ec.Id == venta.ClienteId.Value)
                    {
                        _cmbCliente.SelectedIndex = i;
                        break;
                    }
                }
            }

            // Mostrar banner
            _ventaPendienteId = venta.Id;
            _lblBannerInfo.Text = $"✏️ Editando apartado #{venta.Codigo} — {(venta.Cliente?.Nombre ?? "Consumidor Final")} — ${venta.Total:N2} pendiente";
            _pnlBannerCuenta.Visible = true;

            RefrescarCarrito();
            _txtBuscar.Focus();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cargar apartado: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task FinalizarVentaAsync(bool esApartado)
    {
        if (_carrito.Count == 0)
        {
            MessageBox.Show("El carrito de compras está vacío.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var subtotal = _carrito.Sum(x => x.TotalLinea);
        var descuento = _numDescuento.Value;
        var total = subtotal - descuento;
        var metodo = (MetodoPago)_cmbMetodoPago.SelectedItem!;
        var recibido = _numEfectivoRecibido.Value;

        if (!esApartado && metodo == MetodoPago.Efectivo && recibido < total)
        {
            MessageBox.Show($"El efectivo recibido (${recibido:N2}) es menor al total a pagar (${total:N2}).", "Efectivo Insuficiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _numEfectivoRecibido.Focus();
            return;
        }

        try
        {
            using var db = BaseDatos.Crear();

            // Validar caja abierta para el usuario
            var cajaAbierta = await db.Cajas.FirstOrDefaultAsync(c => c.UsuarioId == Sesion.UsuarioId && c.Estado == EstadoCaja.Abierta);
            if (cajaAbierta == null && !esApartado)
            {
                var abrir = MessageBox.Show("No tiene una caja abierta actualmente. ¿Desea abrir el módulo de Cajas?", "Caja Requerida", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (abrir == DialogResult.Yes)
                {
                    using var fCajas = new FormCajas();
                    fCajas.ShowDialog(this);
                }
                return;
            }

            // Generar correlativo de factura
            var emp = await db.Empresa.FirstOrDefaultAsync();
            var prefijo = emp?.PrefijoFactura ?? "FAC";
            var correlativo = (emp?.CorrelativoFactura ?? 1);
            var codigoVenta = $"{prefijo}-{correlativo:D6}";
            if (emp != null)
            {
                emp.CorrelativoFactura++;
            }

            var clienteId = _cmbCliente.SelectedItem is ElementoCombo c && c.Id > 0 ? c.Id : (int?)null;
            var estadoDoc = esApartado ? EstadoDocumento.Pendiente : EstadoDocumento.Completada;

            // Si se está cobrando un apartado previo, marcarlo como cancelado (se reemplazará por la nueva venta)
            if (_ventaPendienteId.HasValue && !esApartado)
            {
                var ventaAnterior = await db.Ventas.FindAsync(_ventaPendienteId.Value);
                if (ventaAnterior != null)
                {
                    ventaAnterior.Estado         = EstadoDocumento.Anulada;
                    ventaAnterior.FechaAnulacion = DateTime.Now;
                    ventaAnterior.AnuladaPorId   = Sesion.UsuarioId;
                    ventaAnterior.MotivoAnulacion = "Apartado liquidado — reemplazado por venta completa.";
                }
            }


            var venta = new Venta
            {
                Codigo = codigoVenta,
                ClienteId = clienteId,
                UsuarioId = Sesion.UsuarioId,
                CajaId = cajaAbierta?.Id,
                SucursalId = Sesion.Usuario?.SucursalId,
                Fecha = DateTime.Now,
                Estado = estadoDoc,
                Subtotal = subtotal,
                Descuento = descuento,
                Impuesto = Math.Round(total * (_tasaIva / (100m + _tasaIva)), 2),
                Total = total,
                EfectivoRecibido = metodo == MetodoPago.Efectivo ? recibido : total,
                Cambio = metodo == MetodoPago.Efectivo ? Math.Max(0, recibido - total) : 0,
                MetodoPago = metodo,
                Observaciones = esApartado ? "Venta en Apartado / Pendiente de Liquidación" : "Venta POS en Mostrador"
            };

            // Detalles y actualización de existencias
            foreach (var item in _carrito)
            {
                var det = new DetalleVenta
                {
                    ProductoId = item.ProductoId,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = item.PrecioUnitario,
                    Subtotal = item.TotalLinea,
                    TotalLinea = item.TotalLinea
                };
                venta.Detalles.Add(det);

                // Reducir inventario
                var prodDb = await db.Productos.FindAsync(item.ProductoId);
                if (prodDb != null)
                {
                    var stockAnt = prodDb.Existencia;
                    prodDb.Existencia -= item.Cantidad;

                    // Registro de Kardex
                    db.MovimientosInventario.Add(new MovimientoInventario
                    {
                        ProductoId = prodDb.Id,
                        Tipo = TipoMovimientoInventario.Salida,
                        Cantidad = item.Cantidad,
                        ExistenciaAnterior = stockAnt,
                        ExistenciaPosterior = prodDb.Existencia,
                        Fecha = DateTime.Now,
                        UsuarioId = Sesion.UsuarioId,
                        Motivo = $"Venta POS #{codigoVenta}",
                        DocumentoRelacionado = codigoVenta
                    });
                }
            }

            db.Ventas.Add(venta);

            // Actualizar totales de caja si es efectivo
            if (cajaAbierta != null && metodo == MetodoPago.Efectivo && !esApartado)
            {
                cajaAbierta.TotalVentas += total;
                cajaAbierta.EfectivoEsperado += total;
            }

            await db.SaveChangesAsync();

            await Auditor.RegistrarAsync("Ventas", "Ventas", "Venta", venta.Id, $"Registró venta POS '{venta.Codigo}' por valor de ${venta.Total:N2} ({metodo}).");

            // Cargar detalles completos para el ticket
            var ventaCompleta = await db.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Include(v => v.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == venta.Id);

            if (ventaCompleta != null)
            {
                _ultimaVentaImprimible = ventaCompleta;
                _btnImprimir.Enabled = !esApartado;
            }

            var msg = esApartado ? $"Apartado #{codigoVenta} guardado exitosamente." : $"¡Venta #{codigoVenta} completada exitosamente!";
            if (!esApartado)
            {
                var imprimir = MessageBox.Show($"{msg}\n\n¿Desea imprimir el ticket de compra?", "Venta Exitosa", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (imprimir == DialogResult.Yes && ventaCompleta != null)
                {
                    ThermalPrintService.ImprimirTicket(ventaCompleta, this);
                }
            }
            else
            {
                MessageBox.Show(msg, "Apartado Guardado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            LimpiarCarrito();
            await CargarProductosAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al procesar la venta: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}