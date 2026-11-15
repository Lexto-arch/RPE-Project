using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormCajas : Form
{
    private readonly DataGridView _grid = new();

    private sealed class FilaCaja
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Usuario { get; set; } = "";
        public string FechaApertura { get; set; } = "";
        public decimal FondoInicial { get; set; }
        public decimal TotalVentas { get; set; }
        public decimal EfectivoEsperado { get; set; }
        public string Estado { get; set; } = "";
    }

    public FormCajas()
    {
        Text = "Cajas";
        Width = 860;
        Height = 500;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        var btnAbrir = new ToolStripButton("Abrir caja") { Enabled = Sesion.TienePermiso("caja.apertura") };
        btnAbrir.Click += async (_, _) => await AbrirAsync();
        toolbar.Items.Add(btnAbrir);

        var btnDetalle = new ToolStripButton("Ver detalle");
        btnDetalle.Click += async (_, _) => await VerDetalleAsync();
        toolbar.Items.Add(btnDetalle);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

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

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cajas", DataPropertyName = "Codigo", FillWeight = 13 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Usuario", DataPropertyName = "Usuario", FillWeight = 16 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Apertura", DataPropertyName = "FechaApertura", FillWeight = 13 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fondo", DataPropertyName = "FondoInicial", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ventas", DataPropertyName = "TotalVentas", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Esperado", DataPropertyName = "EfectivoEsperado", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", FillWeight = 10 });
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
        var filas = await db.Cajas.Include(c => c.Usuario).AsNoTracking()
            .OrderByDescending(c => c.FechaApertura)
            .Select(c => new FilaCaja
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Usuario = c.Usuario.NombreUsuario,
                FechaApertura = c.FechaApertura.ToString("dd/MM/yyyy HH:mm"),
                FondoInicial = c.FondoInicial,
                TotalVentas = c.TotalVentas,
                EfectivoEsperado = c.EfectivoEsperado,
                Estado = c.Estado.ToString()
            })
            .ToListAsync();
        _grid.DataSource = filas;
    }

    private FilaCaja? Seleccion() => _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].DataBoundItem as FilaCaja : null;

    private async Task AbrirAsync()
    {
        using var db = BaseDatos.Crear();
        var abierta = await db.Cajas.AnyAsync(c => c.UsuarioId == Sesion.UsuarioId && c.Estado == EstadoCaja.Abierta);
        if (abierta)
        {
            MessageBox.Show(this, "Usted ya tiene una caja abierta.", "Cajas", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new FormAbrirCaja();
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task VerDetalleAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione una caja.", "Cajas", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new FormCajaDetalle(fila.Id);
        f.ShowDialog(this);
        await CargarAsync();
    }
}

/// <summary>Apertura de caja con fondo inicial.</summary>
public sealed class FormAbrirCaja : Form
{
    private readonly ComboBox _cmbSucursal = new();
    private readonly TextBox _txtCodigo = new() { ReadOnly = true };
    private readonly TextBox _txtFondo = new() { Text = "0" };
    private readonly TextBox _txtObservaciones = new();

    public FormAbrirCaja()
    {
        Text = "Abrir caja";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 270);
        Font = new Font("Segoe UI", 9.5F);

        var lblCod = new Label { Text = "Código", Location = new Point(24, 20), AutoSize = true };
        Controls.Add(lblCod);
        _txtCodigo.Location = new Point(110, 16);
        _txtCodigo.Size = new Size(120, 25);
        Controls.Add(_txtCodigo);

        var lblSuc = new Label { Text = "Sucursal", Location = new Point(24, 56), AutoSize = true };
        Controls.Add(lblSuc);
        _cmbSucursal.Location = new Point(110, 52);
        _cmbSucursal.Size = new Size(280, 26);
        _cmbSucursal.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(_cmbSucursal);

        var lblFondo = new Label { Text = "Fondo inicial ($)", Location = new Point(24, 92), AutoSize = true };
        Controls.Add(lblFondo);
        _txtFondo.Location = new Point(140, 88);
        _txtFondo.Size = new Size(110, 25);
        Controls.Add(_txtFondo);

        var lblObs = new Label { Text = "Observaciones", Location = new Point(24, 128), AutoSize = true };
        Controls.Add(lblObs);
        _txtObservaciones.Location = new Point(110, 124);
        _txtObservaciones.Size = new Size(280, 25);
        Controls.Add(_txtObservaciones);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(202, 200), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnAceptar = new Button
        {
            Text = "Abrir",
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(100, 32),
            Location = new Point(310, 200)
        };
        btnAceptar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnAceptar);
        CancelButton = btnCancelar;
        AcceptButton = btnAceptar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        var sucursales = await db.Sucursales.Where(s => s.Estado == EstadoRegistro.Activo).OrderBy(s => s.Nombre).ToListAsync();
        _cmbSucursal.Items.Add(new ElementoCombo(0, "(ninguna)"));
        _cmbSucursal.Items.AddRange(sucursales.Select(s => new ElementoCombo(s.Id, s.Nombre)).ToArray());
        _cmbSucursal.SelectedIndex = 0;

        var ultimo = await db.Cajas.OrderByDescending(c => c.Id).Select(c => c.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo))
        {
            int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        }

        _txtCodigo.Text = $"CAJA-{num:D3}";
    }

    private static decimal ObtenerDecimal(string texto) =>
        decimal.TryParse(texto?.Replace('.', ','), out var v) ? v : 0m;

    private async Task GuardarAsync()
    {
        using var db = BaseDatos.Crear();
        var abierta = await db.Cajas.AnyAsync(c => c.UsuarioId == Sesion.UsuarioId && c.Estado == EstadoCaja.Abierta);
        if (abierta)
        {
            MessageBox.Show(this, "Usted ya tiene una caja abierta.", "Cajas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Close();
            return;
        }

        var ahora = DateTime.Now;
        var caja = new RPE.Web.Modelos.Entidades.Caja
        {
            Codigo = _txtCodigo.Text.Trim().ToUpper(),
            UsuarioId = Sesion.UsuarioId,
            SucursalId = _cmbSucursal.SelectedItem is ElementoCombo suc && suc.Id > 0 ? suc.Id : null,
            FechaApertura = ahora,
            HoraApertura = ahora.ToString("HH:mm"),
            FondoInicial = ObtenerDecimal(_txtFondo.Text),
            EfectivoEsperado = ObtenerDecimal(_txtFondo.Text),
            Observaciones = _txtObservaciones.Text?.Trim() ?? "",
            Estado = EstadoCaja.Abierta
        };
        caja.Movimientos.Add(new RPE.Web.Modelos.Entidades.MovimientoCaja
        {
            Tipo = TipoMovimientoCaja.Entrada,
            Concepto = "Apertura de caja (fondo inicial)",
            Monto = ObtenerDecimal(_txtFondo.Text),
            UsuarioId = Sesion.UsuarioId,
            Fecha = ahora,
            Referencia = caja.Codigo
        });

        db.Cajas.Add(caja);
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Caja", "Caja", caja.Id,
            $"Caja '{caja.Codigo}' abierta con fondo {caja.FondoInicial:N2}.");
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Detalle de caja: movimientos, ventas y cierre.</summary>
public sealed class FormCajaDetalle : Form
{
    private readonly int _id;
    private readonly DataGridView _gridMov = new();
    private readonly DataGridView _gridVentas = new();
    private readonly RichTextBox _txtResumen = new() { ReadOnly = true, BorderStyle = BorderStyle.None };

    public FormCajaDetalle(int id)
    {
        _id = id;
        Text = "Detalle de caja";
        Width = 820;
        Height = 640;
        StartPosition = FormStartPosition.CenterParent;

        var toolbar = new ToolStrip();
        var btnMovimiento = new ToolStripButton("Registrar movimiento") { Enabled = Sesion.TienePermiso("caja.movimientos") };
        btnMovimiento.Click += async (_, _) => await RegistrarMovimientoAsync();
        toolbar.Items.Add(btnMovimiento);

        var btnCerrar = new ToolStripButton("Cerrar caja") { Enabled = Sesion.TienePermiso("caja.cierre") };
        btnCerrar.Click += async (_, _) => await CerrarAsync();
        toolbar.Items.Add(btnCerrar);

        btnCerrar.Click += async (_, _) => Text = "Detalle de caja";
        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _txtResumen.Dock = DockStyle.Top;
        _txtResumen.Height = 92;
        _txtResumen.BackColor = Color.White;
        Controls.Add(_txtResumen);

        var lblMov = new Label { Text = "Movimientos de caja", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Padding = new Padding(8, 4, 0, 0) };
        Controls.Add(lblMov);
        _gridMov.Dock = DockStyle.Top;
        _gridMov.Height = 230;
        _gridMov.ReadOnly = true;
        _gridMov.AllowUserToAddRows = false;
        _gridMov.AllowUserToDeleteRows = false;
        _gridMov.RowHeadersVisible = false;
        _gridMov.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _gridMov.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", FillWeight = 14 });
        _gridMov.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", FillWeight = 10 });
        _gridMov.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Concepto", FillWeight = 44 });
        _gridMov.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Monto", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _gridMov.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Referencia", FillWeight = 14 });
        Controls.Add(_gridMov);

        var lblVen = new Label { Text = "Ventas de la caja", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Padding = new Padding(8, 4, 0, 0) };
        Controls.Add(lblVen);
        _gridVentas.Dock = DockStyle.Fill;
        _gridVentas.ReadOnly = true;
        _gridVentas.AllowUserToAddRows = false;
        _gridVentas.AllowUserToDeleteRows = false;
        _gridVentas.RowHeadersVisible = false;
        _gridVentas.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _gridVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", FillWeight = 14 });
        _gridVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", FillWeight = 16 });
        _gridVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pago", FillWeight = 12 });
        _gridVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _gridVentas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Usuario", FillWeight = 14 });
        Controls.Add(_gridVentas);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var caja = await db.Cajas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == _id);
        if (caja == null)
        {
            Close();
            return;
        }

        var ventas = await db.Ventas.Where(v => v.CajaId == _id && v.Estado != EstadoDocumento.Anulada).ToListAsync();
        var movs = await db.MovimientosCaja.Where(m => m.CajaId == _id).OrderByDescending(m => m.Fecha).ToListAsync();
        caja.TotalVentas = ventas.Sum(v => v.Total);
        caja.TotalEntradas = movs.Where(m => m.Tipo == TipoMovimientoCaja.Entrada).Sum(m => m.Monto);
        caja.TotalSalidas = movs.Where(m => m.Tipo == TipoMovimientoCaja.Salida).Sum(m => m.Monto);
        var efectivoVentas = ventas.Where(v => v.MetodoPago == MetodoPago.Efectivo).Sum(v => v.Total);
        caja.EfectivoEsperado = caja.FondoInicial + efectivoVentas + caja.TotalEntradas - caja.TotalSalidas;

        Text = $"Detalle: {caja.Codigo} ({caja.Estado})";
        _txtResumen.Text =
            $"Caja: {caja.Codigo}  |  Estado: {caja.Estado}  |  Apertura: {caja.FechaApertura:dd/MM/yyyy HH:mm} ({caja.HoraApertura})\n" +
            $"Fondo inicial: {caja.FondoInicial:N2}  |  Ventas: {caja.TotalVentas:N2}  |  Entradas: {caja.TotalEntradas:N2}  |  Salidas: {caja.TotalSalidas:N2}\n" +
            $"Efectivo esperado: {caja.EfectivoEsperado:N2}" +
            (caja.Estado == EstadoCaja.Cerrada
                ? $"  |  Contado: {caja.EfectivoContado:N2}  |  Diferencia: {caja.Diferencia:N2}  |  Cierre: {caja.FechaCierre:dd/MM/yyyy HH:mm}"
                : "");

        _gridMov.Rows.Clear();
        foreach (var m in movs)
        {
            _gridMov.Rows.Add(m.Fecha.ToString("dd/MM/yyyy HH:mm"), m.Tipo.ToString(), m.Concepto, m.Monto, m.Referencia);
        }

        _gridVentas.Rows.Clear();
        foreach (var v in ventas.OrderByDescending(v => v.Fecha))
        {
            _gridVentas.Rows.Add(v.Codigo, v.Fecha.ToString("dd/MM/yyyy HH:mm"), v.MetodoPago.ToString(), v.Total, v.UsuarioId);
        }
    }

    private async Task RegistrarMovimientoAsync()
    {
        using (var db = BaseDatos.Crear())
        {
            var caja = await db.Cajas.FindAsync(_id);
            if (caja == null)
            {
                return;
            }

            if (caja.Estado != EstadoCaja.Abierta)
            {
                MessageBox.Show(this, "La caja está cerrada; no puede registrar movimientos.", "Caja", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
        }

        using var f = new FormMovimientoCaja(_id);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task CerrarAsync()
    {
        using (var db = BaseDatos.Crear())
        {
            var caja = await db.Cajas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == _id);
            if (caja == null)
            {
                return;
            }

            if (caja.Estado != EstadoCaja.Abierta)
            {
                MessageBox.Show(this, "La caja ya está cerrada.", "Caja", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
                return;
            }
        }

        using var f = new FormCerrarCaja(_id);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }
}

/// <summary>Registro de entrada/salida de dinero.</summary>
public sealed class FormMovimientoCaja : Form
{
    private readonly int _cajaId;
    private readonly ComboBox _cmbTipo = new();
    private readonly TextBox _txtConcepto = new();
    private readonly TextBox _txtMonto = new();
    private readonly TextBox _txtReferencia = new();

    public FormMovimientoCaja(int cajaId)
    {
        _cajaId = cajaId;
        Text = "Movimiento de caja";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(400, 230);
        Font = new Font("Segoe UI", 9.5F);

        var lblTipo = new Label { Text = "Tipo", AutoSize = true, Location = new Point(24, 20) };
        Controls.Add(lblTipo);
        _cmbTipo.Location = new Point(100, 16);
        _cmbTipo.Size = new Size(150, 26);
        _cmbTipo.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTipo.Items.AddRange(new object[] { "Entrada", "Salida" });
        _cmbTipo.SelectedIndex = 0;
        Controls.Add(_cmbTipo);

        var lblConc = new Label { Text = "Concepto *", AutoSize = true, Location = new Point(24, 56) };
        Controls.Add(lblConc);
        _txtConcepto.Location = new Point(100, 52);
        _txtConcepto.Size = new Size(270, 25);
        Controls.Add(_txtConcepto);

        var lblMonto = new Label { Text = "Monto ($) *", AutoSize = true, Location = new Point(24, 92) };
        Controls.Add(lblMonto);
        _txtMonto.Location = new Point(100, 88);
        _txtMonto.Size = new Size(110, 25);
        Controls.Add(_txtMonto);

        var lblRef = new Label { Text = "Referencia", AutoSize = true, Location = new Point(24, 128) };
        Controls.Add(lblRef);
        _txtReferencia.Location = new Point(100, 124);
        _txtReferencia.Size = new Size(270, 25);
        Controls.Add(_txtReferencia);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(182, 170), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnGuardar = new Button
        {
            Text = "Guardar",
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(100, 32),
            Location = new Point(290, 170)
        };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;
    }

    private async Task GuardarAsync()
    {
        if (string.IsNullOrWhiteSpace(_txtConcepto.Text) ||
            !decimal.TryParse(_txtMonto.Text?.Replace('.', ','), out var monto) || monto <= 0)
        {
            MessageBox.Show(this, "Indique concepto y un monto mayor a cero.", "Movimiento", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var db = BaseDatos.Crear();
        var caja = await db.Cajas.FindAsync(_cajaId);
        if (caja == null)
        {
            return;
        }

        if (caja.Estado != EstadoCaja.Abierta)
        {
            MessageBox.Show(this, "La caja está cerrada.", "Movimiento", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Close();
            return;
        }

        caja.Movimientos.Add(new RPE.Web.Modelos.Entidades.MovimientoCaja
        {
            Tipo = _cmbTipo.SelectedIndex == 0 ? TipoMovimientoCaja.Entrada : TipoMovimientoCaja.Salida,
            Concepto = _txtConcepto.Text.Trim(),
            Monto = monto,
            UsuarioId = Sesion.UsuarioId,
            Fecha = DateTime.Now,
            Referencia = _txtReferencia.Text?.Trim() ?? ""
        });
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Caja", "Caja", caja.Id,
            $"Movimiento {caja.Movimientos.Last().Tipo} de {monto:N2}: {_txtConcepto.Text.Trim()}.");
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Cierre de caja: efectivo contado y diferencias.</summary>
public sealed class FormCerrarCaja : Form
{
    private readonly int _cajaId;
    private readonly TextBox _txtContado = new();
    private readonly TextBox _txtObservaciones = new();
    private readonly Label _lblEsperado = new() { ForeColor = Color.DimGray, AutoSize = true };

    public FormCerrarCaja(int cajaId)
    {
        _cajaId = cajaId;
        Text = "Cerrar caja";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(400, 230);
        Font = new Font("Segoe UI", 9.5F);

        _lblEsperado.Location = new Point(24, 20);
        Controls.Add(_lblEsperado);

        var lblContado = new Label { Text = "Efectivo contado ($) *", AutoSize = true, Location = new Point(24, 52) };
        Controls.Add(lblContado);
        _txtContado.Location = new Point(180, 48);
        _txtContado.Size = new Size(120, 25);
        Controls.Add(_txtContado);

        var lblObs = new Label { Text = "Observaciones", AutoSize = true, Location = new Point(24, 88) };
        Controls.Add(lblObs);
        _txtObservaciones.Location = new Point(110, 84);
        _txtObservaciones.Size = new Size(260, 25);
        Controls.Add(_txtObservaciones);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(182, 150), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnCerrar = new Button
        {
            Text = "Cerrar",
            BackColor = Color.Firebrick,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(100, 32),
            Location = new Point(290, 150)
        };
        btnCerrar.Click += async (_, _) => await CerrarAsync();
        Controls.Add(btnCerrar);
        CancelButton = btnCancelar;
        AcceptButton = btnCerrar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        var caja = await db.Cajas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == _cajaId);
        if (caja == null)
        {
            Close();
            return;
        }

        var ventas = await db.Ventas.Where(v => v.CajaId == _cajaId && v.Estado != EstadoDocumento.Anulada).ToListAsync();
        var movs = await db.MovimientosCaja.Where(m => m.CajaId == _cajaId).ToListAsync();
        var efectivoVentas = ventas.Where(v => v.MetodoPago == MetodoPago.Efectivo).Sum(v => v.Total);
        var esperado = caja.FondoInicial + efectivoVentas
            + movs.Where(m => m.Tipo == TipoMovimientoCaja.Entrada).Sum(m => m.Monto)
            - movs.Where(m => m.Tipo == TipoMovimientoCaja.Salida).Sum(m => m.Monto);
        _lblEsperado.Text = $"Efectivo esperado en caja: {esperado:N2}";
    }

    private async Task CerrarAsync()
    {
        if (!decimal.TryParse(_txtContado.Text?.Replace('.', ','), out var contado))
        {
            MessageBox.Show(this, "Indique el efectivo contado.", "Cerrar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var db = BaseDatos.Crear();
        var caja = await db.Cajas.Include(c => c.Ventas).Include(c => c.Movimientos).FirstOrDefaultAsync(c => c.Id == _cajaId);
        if (caja == null)
        {
            return;
        }

        if (caja.Estado != EstadoCaja.Abierta)
        {
            MessageBox.Show(this, "La caja ya está cerrada.", "Cerrar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Close();
            return;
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
        caja.EfectivoContado = contado;
        caja.Diferencia = caja.EfectivoContado - caja.EfectivoEsperado;
        caja.FechaCierre = ahora;
        caja.HoraCierre = ahora.ToString("HH:mm");
        caja.Estado = EstadoCaja.Cerrada;
        if (!string.IsNullOrWhiteSpace(_txtObservaciones.Text))
        {
            caja.Observaciones = _txtObservaciones.Text.Trim();
        }

        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Caja", "Caja", caja.Id,
            $"Caja '{caja.Codigo}' cerrada. Efectivo esperado {caja.EfectivoEsperado:N2}, contado {caja.EfectivoContado:N2}, diferencia {caja.Diferencia:N2}.");
        DialogResult = DialogResult.OK;
        Close();
    }
}