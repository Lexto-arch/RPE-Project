using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

/// <summary>Catálogos simples de RRHH: departamentos, puestos y horarios.</summary>
public sealed class FormDepartamentos : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly DataGridView _grid = new();
    private bool _permitirEditar;

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public int Empleados { get; set; }
        public int Puestos { get; set; }
        public bool Activo { get; set; }
    }

    public FormDepartamentos()
    {
        Text = "Departamentos";
        Width = 820;
        Height = 500;
        StartPosition = FormStartPosition.CenterScreen;
        _permitirEditar = Sesion.TienePermiso("departamentos.editar");

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 240;
        toolbar.Items.Add(_txtBuscar);

        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());
        var btnNuevo = new ToolStripButton("Nuevo") { Enabled = _permitirEditar };
        btnNuevo.Click += async (_, _) =>
        {
            using var f = new FormDepartamentoEditar(false);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNuevo);

        var btnEditar = new ToolStripButton("Editar") { Enabled = _permitirEditar };
        btnEditar.Click += async (_, _) => await EditarAsync();
        toolbar.Items.Add(btnEditar);

        var btnEstado = new ToolStripButton("Activar/Desactivar") { Enabled = _permitirEditar };
        btnEstado.Click += async (_, _) => await CambiarEstadoAsync();
        toolbar.Items.Add(btnEstado);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        BuildGrid();
    }

    private void BuildGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre", DataPropertyName = "Nombre", FillWeight = 30 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Descripción", DataPropertyName = "Descripcion", FillWeight = 34 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleados", DataPropertyName = "Empleados", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Puestos", DataPropertyName = "Puestos", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Activo", DataPropertyName = "Activo", FillWeight = 8 });
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarAsync();
            }
        };
        _grid.RowPrePaint += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Rows[e.RowIndex].DataBoundItem is Fila f && !f.Activo)
            {
                _grid.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.Gray;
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
        var consulta = db.Departamentos.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(d => d.Nombre.Contains(busqueda) || d.Codigo.Contains(busqueda));
        }

        var filas = await consulta.OrderBy(d => d.Nombre)
            .Select(d => new Fila
            {
                Id = d.Id,
                Codigo = d.Codigo,
                Nombre = d.Nombre,
                Descripcion = d.Descripcion,
                Empleados = d.Empleados.Count,
                Puestos = d.Puestos.Count,
                Activo = d.Estado == EstadoRegistro.Activo
            }).ToListAsync();
        _grid.DataSource = filas;
    }

    private Fila? Seleccion() => _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].DataBoundItem as Fila : null;

    private async Task EditarAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione un departamento.", "Departamentos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new FormDepartamentoEditar(true, fila.Id);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task CambiarEstadoAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var departamento = await db.Departamentos.FindAsync(fila.Id);
        if (departamento == null)
        {
            return;
        }

        departamento.Estado = departamento.Estado == EstadoRegistro.Activo ? EstadoRegistro.Inactivo : EstadoRegistro.Activo;
        await db.SaveChangesAsync();
        await CargarAsync();
    }
}

public sealed class FormDepartamentoEditar : Form
{
    private readonly bool _esEdicion;
    private readonly int _id;
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtDescripcion = new();
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    public FormDepartamentoEditar(bool esEdicion, int id = 0)
    {
        _esEdicion = esEdicion;
        _id = id;
        Text = esEdicion ? "Editar departamento" : "Nuevo departamento";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(430, 250);
        Font = new Font("Segoe UI", 9.5F);

        var lblCodigo = new Label { Text = "Código *", AutoSize = true, Location = new Point(24, 22) };
        Controls.Add(lblCodigo);
        _txtCodigo.Location = new Point(130, 18);
        _txtCodigo.Size = new Size(150, 25);
        Controls.Add(_txtCodigo);

        var lblNombre = new Label { Text = "Nombre *", AutoSize = true, Location = new Point(24, 58) };
        Controls.Add(lblNombre);
        _txtNombre.Location = new Point(130, 54);
        _txtNombre.Size = new Size(270, 25);
        Controls.Add(_txtNombre);

        var lblDesc = new Label { Text = "Descripción", AutoSize = true, Location = new Point(24, 94) };
        Controls.Add(lblDesc);
        _txtDescripcion.Location = new Point(130, 90);
        _txtDescripcion.Size = new Size(270, 25);
        Controls.Add(_txtDescripcion);

        _lblError.Location = new Point(24, 130);
        Controls.Add(_lblError);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(202, 170), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnGuardar = new Button
        {
            Text = "Guardar",
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(100, 32),
            Location = new Point(310, 170)
        };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_esEdicion)
        {
            using var db = BaseDatos.Crear();
            var d = await db.Departamentos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == _id);
            if (d != null)
            {
                _txtCodigo.Text = d.Codigo;
                _txtNombre.Text = d.Nombre;
                _txtDescripcion.Text = d.Descripcion;
            }
        }
    }

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        if (string.IsNullOrWhiteSpace(_txtCodigo.Text) || string.IsNullOrWhiteSpace(_txtNombre.Text))
        {
            _lblError.Text = "Indique código y nombre.";
            return;
        }

        using var db = BaseDatos.Crear();
        var codigo = _txtCodigo.Text.Trim();
        var nombre = _txtNombre.Text.Trim();

        if (_esEdicion)
        {
            var duplicado = await db.Departamentos.AnyAsync(x => (x.Codigo == codigo || x.Nombre == nombre) && x.Id != _id);
            if (duplicado)
            {
                _lblError.Text = "Código o nombre ya en uso por otro departamento.";
                return;
            }

            var d = await db.Departamentos.FindAsync(_id);
            if (d == null)
            {
                return;
            }

            d.Codigo = codigo.ToUpper();
            d.Nombre = nombre;
            d.Descripcion = _txtDescripcion.Text;
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Acciones", "RRHH", "Departamento", d.Id, $"Editó el departamento '{d.Nombre}'.");
        }
        else
        {
            if (await db.Departamentos.AnyAsync(x => x.Codigo == codigo))
            {
                _lblError.Text = "Ese código ya está en uso.";
                return;
            }

            if (await db.Departamentos.AnyAsync(x => x.Nombre == nombre))
            {
                _lblError.Text = "Ya existe un departamento con ese nombre.";
                return;
            }

            var d = new RPE.Web.Modelos.Entidades.Departamento
            {
                Codigo = codigo.ToUpper(),
                Nombre = nombre,
                Descripcion = _txtDescripcion.Text,
                Estado = EstadoRegistro.Activo
            };
            db.Departamentos.Add(d);
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Acciones", "RRHH", "Departamento", null, $"Creó el departamento '{d.Nombre}'.");
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Puestos con salario por rango y departamento.</summary>
public sealed class FormPuestos : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly ComboBox _cmbDepartamento = new();
    private readonly DataGridView _grid = new();
    private readonly bool _permitirEditar;

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Departamento { get; set; } = "";
        public decimal SalarioMinimo { get; set; }
        public decimal SalarioMaximo { get; set; }
        public int Empleados { get; set; }
        public bool Activo { get; set; }
    }

    public FormPuestos()
    {
        Text = "Puestos";
        Width = 860;
        Height = 500;
        StartPosition = FormStartPosition.CenterScreen;
        _permitirEditar = Sesion.TienePermiso("puestos.editar");

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 200;
        toolbar.Items.Add(_txtBuscar);

        _cmbDepartamento.Width = 170;
        toolbar.Items.Add(new ToolStripLabel("Depto:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbDepartamento));

        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());
        var btnNuevo = new ToolStripButton("Nuevo") { Enabled = _permitirEditar };
        btnNuevo.Click += async (_, _) =>
        {
            using var f = new FormPuestoEditar(false);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNuevo);
        var btnEditar = new ToolStripButton("Editar") { Enabled = _permitirEditar };
        btnEditar.Click += async (_, _) => await EditarAsync();
        toolbar.Items.Add(btnEditar);
        var btnEstado = new ToolStripButton("Activar/Desactivar") { Enabled = _permitirEditar };
        btnEstado.Click += async (_, _) => await CambiarEstadoAsync();
        toolbar.Items.Add(btnEstado);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre", DataPropertyName = "Nombre", FillWeight = 26 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Departamento", DataPropertyName = "Departamento", FillWeight = 22 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sal. mín.", DataPropertyName = "SalarioMinimo", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sal. máx.", DataPropertyName = "SalarioMaximo", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleados", DataPropertyName = "Empleados", FillWeight = 9 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Activo", DataPropertyName = "Activo", FillWeight = 7 });
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarAsync();
            }
        };
        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        _cmbDepartamento.Items.Add(new ElementoCombo(0, "(todos)"));
        var deptos = await db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        _cmbDepartamento.Items.AddRange(deptos.Select(d => new ElementoCombo(d.Id, d.Nombre)).ToArray());
        _cmbDepartamento.SelectedIndex = 0;
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var busqueda = _txtBuscar.Text?.Trim();
        var consulta = db.Puestos.Include(p => p.Departamento).AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(p => p.Nombre.Contains(busqueda) || p.Codigo.Contains(busqueda));
        }

        if (_cmbDepartamento.SelectedItem is ElementoCombo dep && dep.Id > 0)
        {
            consulta = consulta.Where(p => p.DepartamentoId == dep.Id);
        }

        var filas = await consulta.OrderBy(p => p.Departamento.Nombre).ThenBy(p => p.Nombre)
            .Select(p => new Fila
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Nombre = p.Nombre,
                Departamento = p.Departamento.Nombre,
                SalarioMinimo = p.SalarioMinimo,
                SalarioMaximo = p.SalarioMaximo,
                Empleados = p.Empleados.Count,
                Activo = p.Estado == EstadoRegistro.Activo
            }).ToListAsync();
        _grid.DataSource = filas;
    }

    private async Task EditarAsync()
    {
        if (_grid.SelectedRows.Count == 0)
        {
            return;
        }

        using var f = new FormPuestoEditar(true, ((Fila)_grid.SelectedRows[0].DataBoundItem).Id);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task CambiarEstadoAsync()
    {
        if (_grid.SelectedRows.Count == 0)
        {
            return;
        }

        var fila = (Fila)_grid.SelectedRows[0].DataBoundItem;
        using var db = BaseDatos.Crear();
        var puesto = await db.Puestos.FindAsync(fila.Id);
        if (puesto == null)
        {
            return;
        }

        puesto.Estado = puesto.Estado == EstadoRegistro.Activo ? EstadoRegistro.Inactivo : EstadoRegistro.Activo;
        await db.SaveChangesAsync();
        await CargarAsync();
    }
}

public sealed class FormPuestoEditar : Form
{
    private readonly bool _esEdicion;
    private readonly int _id;
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtDescripcion = new();
    private readonly ComboBox _cmbDepartamento = new();
    private readonly TextBox _txtMinimo = new();
    private readonly TextBox _txtMaximo = new();
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    public FormPuestoEditar(bool esEdicion, int id = 0)
    {
        _esEdicion = esEdicion;
        _id = id;
        Text = esEdicion ? "Editar puesto" : "Nuevo puesto";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(440, 320);
        Font = new Font("Segoe UI", 9.5F);

        var lblCod = new Label { Text = "Código *", AutoSize = true, Location = new Point(24, 22) };
        Controls.Add(lblCod);
        _txtCodigo.Location = new Point(140, 18);
        _txtCodigo.Size = new Size(150, 25);
        Controls.Add(_txtCodigo);

        var lblNom = new Label { Text = "Nombre *", AutoSize = true, Location = new Point(24, 58) };
        Controls.Add(lblNom);
        _txtNombre.Location = new Point(140, 54);
        _txtNombre.Size = new Size(270, 25);
        Controls.Add(_txtNombre);

        var lblDep = new Label { Text = "Departamento *", AutoSize = true, Location = new Point(24, 94) };
        Controls.Add(lblDep);
        _cmbDepartamento.Location = new Point(140, 90);
        _cmbDepartamento.Size = new Size(270, 26);
        _cmbDepartamento.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(_cmbDepartamento);

        var lblDesc = new Label { Text = "Descripción", AutoSize = true, Location = new Point(24, 130) };
        Controls.Add(lblDesc);
        _txtDescripcion.Location = new Point(140, 126);
        _txtDescripcion.Size = new Size(270, 25);
        Controls.Add(_txtDescripcion);

        var lblMin = new Label { Text = "Salario mín.", AutoSize = true, Location = new Point(24, 166) };
        Controls.Add(lblMin);
        _txtMinimo.Location = new Point(140, 162);
        _txtMinimo.Size = new Size(110, 25);
        Controls.Add(_txtMinimo);

        var lblMax = new Label { Text = "Salario máx.", AutoSize = true, Location = new Point(260, 166) };
        Controls.Add(lblMax);
        _txtMaximo.Location = new Point(345, 162);
        _txtMaximo.Size = new Size(65, 25);
        Controls.Add(_txtMaximo);

        _lblError.Location = new Point(24, 200);
        Controls.Add(_lblError);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(212, 240), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnGuardar = new Button
        {
            Text = "Guardar",
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(100, 32),
            Location = new Point(320, 240)
        };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        var deptos = await db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        _cmbDepartamento.Items.AddRange(deptos.Select(d => new ElementoCombo(d.Id, d.Nombre)).ToArray());

        if (_esEdicion)
        {
            var p = await db.Puestos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == _id);
            if (p != null)
            {
                _txtCodigo.Text = p.Codigo;
                _txtNombre.Text = p.Nombre;
                _txtDescripcion.Text = p.Descripcion;
                _txtMinimo.Text = p.SalarioMinimo.ToString("0.00");
                _txtMaximo.Text = p.SalarioMaximo.ToString("0.00");
                var idx = _cmbDepartamento.Items.IndexOf(new ElementoCombo(p.DepartamentoId, ""));
                _cmbDepartamento.SelectedIndex = idx >= 0 ? idx : 0;
            }

            if (_cmbDepartamento.Items.Count > 0 && _cmbDepartamento.SelectedIndex < 0)
            {
                _cmbDepartamento.SelectedIndex = 0;
            }
        }
        else if (_cmbDepartamento.Items.Count > 0)
        {
            _cmbDepartamento.SelectedIndex = 0;
        }
    }

    private static decimal ObtenerDecimal(string texto) =>
        decimal.TryParse(texto?.Replace('.', ','), out var v) ? v : 0m;

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        if (string.IsNullOrWhiteSpace(_txtCodigo.Text) || string.IsNullOrWhiteSpace(_txtNombre.Text) || _cmbDepartamento.SelectedItem is not ElementoCombo)
        {
            _lblError.Text = "Complete código, nombre y departamento.";
            return;
        }

        using var db = BaseDatos.Crear();
        var codigo = _txtCodigo.Text.Trim();

        if (_esEdicion)
        {
            if (await db.Puestos.AnyAsync(p => p.Codigo == codigo && p.Id != _id))
            {
                _lblError.Text = "Ese código ya está en uso.";
                return;
            }

            var p = await db.Puestos.FindAsync(_id);
            if (p == null)
            {
                return;
            }

            p.Codigo = codigo.ToUpper();
            p.Nombre = _txtNombre.Text.Trim();
            p.Descripcion = _txtDescripcion.Text;
            p.DepartamentoId = ((ElementoCombo)_cmbDepartamento.SelectedItem).Id;
            p.SalarioMinimo = ObtenerDecimal(_txtMinimo.Text);
            p.SalarioMaximo = ObtenerDecimal(_txtMaximo.Text);
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Acciones", "RRHH", "Puesto", p.Id, $"Editó el puesto '{p.Nombre}'.");
        }
        else
        {
            if (await db.Puestos.AnyAsync(p => p.Codigo == codigo))
            {
                _lblError.Text = "Ese código ya está en uso.";
                return;
            }

            var p = new RPE.Web.Modelos.Entidades.Puesto
            {
                Codigo = codigo.ToUpper(),
                Nombre = _txtNombre.Text.Trim(),
                Descripcion = _txtDescripcion.Text,
                DepartamentoId = ((ElementoCombo)_cmbDepartamento.SelectedItem).Id,
                SalarioMinimo = ObtenerDecimal(_txtMinimo.Text),
                SalarioMaximo = ObtenerDecimal(_txtMaximo.Text),
                Estado = EstadoRegistro.Activo
            };
            db.Puestos.Add(p);
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Acciones", "RRHH", "Puesto", null, $"Creó el puesto '{p.Nombre}'.");
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Horarios con entrada/salida por día (descanso = vacío).</summary>
public sealed class FormHorarios : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly DataGridView _grid = new();
    private readonly bool _permitirEditar;

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public int Empleados { get; set; }
        public bool Activo { get; set; }
    }

    public FormHorarios()
    {
        Text = "Horarios";
        Width = 860;
        Height = 480;
        StartPosition = FormStartPosition.CenterScreen;
        _permitirEditar = Sesion.TienePermiso("horarios.editar");

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 240;
        toolbar.Items.Add(_txtBuscar);
        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);
        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);
        toolbar.Items.Add(new ToolStripSeparator());
        var btnNuevo = new ToolStripButton("Nuevo") { Enabled = _permitirEditar };
        btnNuevo.Click += async (_, _) =>
        {
            using var f = new FormHorarioEditar(false);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNuevo);
        var btnEditar = new ToolStripButton("Editar") { Enabled = _permitirEditar };
        btnEditar.Click += async (_, _) => await EditarAsync();
        toolbar.Items.Add(btnEditar);
        var btnEstado = new ToolStripButton("Activar/Desactivar") { Enabled = _permitirEditar };
        btnEstado.Click += async (_, _) => await CambiarEstadoAsync();
        toolbar.Items.Add(btnEstado);
        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre", DataPropertyName = "Nombre", FillWeight = 26 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Descripción", DataPropertyName = "Descripcion", FillWeight = 56 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleados", DataPropertyName = "Empleados", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Activo", DataPropertyName = "Activo", FillWeight = 8 });
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarAsync();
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
        var consulta = db.Horarios.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(h => h.Nombre.Contains(busqueda));
        }

        var filas = await consulta.OrderBy(h => h.Nombre)
            .Select(h => new Fila
            {
                Id = h.Id,
                Nombre = h.Nombre,
                Descripcion = h.Descripcion,
                Empleados = h.Empleados.Count,
                Activo = h.Estado == EstadoRegistro.Activo
            }).ToListAsync();
        _grid.DataSource = filas;
    }

    private async Task EditarAsync()
    {
        if (_grid.SelectedRows.Count == 0)
        {
            return;
        }

        using var f = new FormHorarioEditar(true, ((Fila)_grid.SelectedRows[0].DataBoundItem).Id);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task CambiarEstadoAsync()
    {
        if (_grid.SelectedRows.Count == 0)
        {
            return;
        }

        var fila = (Fila)_grid.SelectedRows[0].DataBoundItem;
        using var db = BaseDatos.Crear();
        var h = await db.Horarios.FindAsync(fila.Id);
        if (h == null)
        {
            return;
        }

        h.Estado = h.Estado == EstadoRegistro.Activo ? EstadoRegistro.Inactivo : EstadoRegistro.Activo;
        await db.SaveChangesAsync();
        await CargarAsync();
    }
}

public sealed class FormHorarioEditar : Form
{
    private readonly bool _esEdicion;
    private readonly int _id;
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtDescripcion = new();
    private readonly Dictionary<int, TextBox> _entradas = new();
    private readonly Dictionary<int, TextBox> _salidas = new();
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    private static readonly string[][] Dias =
    {
        new[] { "Lunes", "LunesEntrada", "LunesSalida" },
        new[] { "Martes", "MartesEntrada", "MartesSalida" },
        new[] { "Miércoles", "MiercolesEntrada", "MiercolesSalida" },
        new[] { "Jueves", "JuevesEntrada", "JuevesSalida" },
        new[] { "Viernes", "ViernesEntrada", "ViernesSalida" },
        new[] { "Sábado", "SabadoEntrada", "SabadoSalida" },
        new[] { "Domingo", "DomingoEntrada", "DomingoSalida" }
    };

    public FormHorarioEditar(bool esEdicion, int id = 0)
    {
        _esEdicion = esEdicion;
        _id = id;
        Text = esEdicion ? "Editar horario" : "Nuevo horario";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 400);
        Font = new Font("Segoe UI", 9.5F);

        var lblNom = new Label { Text = "Nombre *", AutoSize = true, Location = new Point(24, 20) };
        Controls.Add(lblNom);
        _txtNombre.Location = new Point(110, 16);
        _txtNombre.Size = new Size(180, 25);
        Controls.Add(_txtNombre);

        var lblDesc = new Label { Text = "Descripción", AutoSize = true, Location = new Point(24, 54) };
        Controls.Add(lblDesc);
        _txtDescripcion.Location = new Point(110, 50);
        _txtDescripcion.Size = new Size(320, 25);
        Controls.Add(_txtDescripcion);

        var lblHdr = new Label { Text = "Día                Entrada      Salida", AutoSize = true, Location = new Point(24, 88) };
        Controls.Add(lblHdr);

        for (var i = 0; i < Dias.Length; i++)
        {
            var y = 112 + (i * 32);
            var lblDia = new Label { Text = Dias[i][0], AutoSize = true, Location = new Point(24, y + 3), Width = 90 };
            Controls.Add(lblDia);
            var txtE = new TextBox { Location = new Point(120, y), Size = new Size(90, 25) };
            var txtS = new TextBox { Location = new Point(220, y), Size = new Size(90, 25) };
            Controls.Add(txtE);
            Controls.Add(txtS);
            _entradas[i] = txtE;
            _salidas[i] = txtS;
        }

        _lblError.Location = new Point(24, 340);
        Controls.Add(_lblError);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(232, 346), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnGuardar = new Button
        {
            Text = "Guardar",
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(100, 32),
            Location = new Point(340, 346)
        };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_esEdicion)
        {
            using var db = BaseDatos.Crear();
            var h = await db.Horarios.AsNoTracking().FirstOrDefaultAsync(x => x.Id == _id);
            if (h != null)
            {
                _txtNombre.Text = h.Nombre;
                _txtDescripcion.Text = h.Descripcion;
                for (var i = 0; i < Dias.Length; i++)
                {
                    var entrada = typeof(RPE.Web.Modelos.Entidades.Horario).GetProperty(Dias[i][1])?.GetValue(h) as TimeSpan?;
                    var salida = typeof(RPE.Web.Modelos.Entidades.Horario).GetProperty(Dias[i][2])?.GetValue(h) as TimeSpan?;
                    _entradas[i].Text = entrada?.ToString(@"hh\:mm") ?? "";
                    _salidas[i].Text = salida?.ToString(@"hh\:mm") ?? "";
                }
            }
        }
    }

    private static TimeSpan? ParseHora(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        return TimeSpan.TryParse(texto.Trim(), out var t) ? t : null;
    }

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        if (string.IsNullOrWhiteSpace(_txtNombre.Text))
        {
            _lblError.Text = "Indique el nombre del horario.";
            return;
        }

        using var db = BaseDatos.Crear();
        var nombre = _txtNombre.Text.Trim();
        if (await db.Horarios.AnyAsync(h => h.Nombre == nombre && h.Id != _id))
        {
            _lblError.Text = "Ya existe un horario con ese nombre.";
            return;
        }

        var horario = await db.Horarios.FindAsync(_id);
        if (horario == null)
        {
            horario = new RPE.Web.Modelos.Entidades.Horario { Estado = EstadoRegistro.Activo };
            db.Horarios.Add(horario);
        }

        horario.Nombre = nombre;
        horario.Descripcion = _txtDescripcion.Text;
        for (var i = 0; i < Dias.Length; i++)
        {
            typeof(RPE.Web.Modelos.Entidades.Horario).GetProperty(Dias[i][1])?.SetValue(horario, ParseHora(_entradas[i].Text));
            typeof(RPE.Web.Modelos.Entidades.Horario).GetProperty(Dias[i][2])?.SetValue(horario, ParseHora(_salidas[i].Text));
        }

        await db.SaveChangesAsync();
        DialogResult = DialogResult.OK;
        Close();
    }
}