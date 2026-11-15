using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormEmpleados : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly ComboBox _cmbDepartamento = new();
    private readonly ComboBox _cmbEstado = new();
    private readonly DataGridView _grid = new();

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string NombreCompleto { get; set; } = "";
        public string Dui { get; set; } = "";
        public string Departamento { get; set; } = "";
        public string Puesto { get; set; } = "";
        public decimal SalarioBase { get; set; }
        public string Estado { get; set; } = "";
    }

    public FormEmpleados()
    {
        Text = "Empleados";
        Width = 980;
        Height = 540;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 230;
        toolbar.Items.Add(_txtBuscar);

        _cmbDepartamento.Width = 160;
        toolbar.Items.Add(new ToolStripLabel("Depto:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbDepartamento));

        _cmbEstado.Width = 110;
        toolbar.Items.Add(new ToolStripLabel("Estado:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbEstado));

        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());
        var btnNuevo = new ToolStripButton("Nuevo") { Enabled = Sesion.TienePermiso("empleados.crear") };
        btnNuevo.Click += async (_, _) =>
        {
            using var f = new FormEmpleadoEditar(false);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNuevo);

        var btnEditar = new ToolStripButton("Editar") { Enabled = Sesion.TienePermiso("empleados.editar") };
        btnEditar.Click += async (_, _) => await EditarAsync();
        toolbar.Items.Add(btnEditar);

        var btnSalario = new ToolStripButton("Cambio salarial") { Enabled = Sesion.TienePermiso("empleados.editar") };
        btnSalario.Click += async (_, _) => await CambioSalarialAsync();
        toolbar.Items.Add(btnSalario);

        var btnPuesto = new ToolStripButton("Cambio de puesto") { Enabled = Sesion.TienePermiso("empleados.editar") };
        btnPuesto.Click += async (_, _) => await CambioPuestoAsync();
        toolbar.Items.Add(btnPuesto);

        var btnEstado = new ToolStripButton("Cambiar estado") { Enabled = Sesion.TienePermiso("empleados.editar") };
        btnEstado.Click += async (_, _) => await CambiarEstadoAsync();
        toolbar.Items.Add(btnEstado);

        var btnExpediente = new ToolStripButton("📁 Expediente") { Enabled = Sesion.TienePermiso("empleados.ver") };
        btnExpediente.Click += (_, _) => AbrirExpediente();
        toolbar.Items.Add(btnExpediente);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 9 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre", DataPropertyName = "NombreCompleto", FillWeight = 26 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "DUI", DataPropertyName = "Dui", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Departamento", DataPropertyName = "Departamento", FillWeight = 17 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Puesto", DataPropertyName = "Puesto", FillWeight = 19 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Salario", DataPropertyName = "SalarioBase", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", FillWeight = 10 });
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

        _cmbEstado.Items.Add(new ElementoCombo(0, "(todos)"));
        foreach (var est in Enum.GetValues<EstadoEmpleado>())
        {
            _cmbEstado.Items.Add(new ElementoCombo((int)est, est.ToString()));
        }

        _cmbEstado.SelectedIndex = 0;
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var busqueda = _txtBuscar.Text?.Trim();
        var consulta = db.Empleados.Include(e => e.Departamento).Include(e => e.Puesto).AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(e => e.Nombres.Contains(busqueda) || e.Apellidos.Contains(busqueda)
                || e.Codigo.Contains(busqueda) || e.Dui.Contains(busqueda));
        }

        if (_cmbDepartamento.SelectedItem is ElementoCombo dep && dep.Id > 0)
        {
            consulta = consulta.Where(e => e.DepartamentoId == dep.Id);
        }

        if (_cmbEstado.SelectedItem is ElementoCombo estado && estado.Id > 0)
        {
            consulta = consulta.Where(e => (int)e.Estado == estado.Id);
        }

        var filas = await consulta.OrderBy(e => e.Apellidos).ThenBy(e => e.Nombres)
            .Select(e => new Fila
            {
                Id = e.Id,
                Codigo = e.Codigo,
                NombreCompleto = e.Nombres + " " + e.Apellidos,
                Dui = e.Dui,
                Departamento = e.Departamento.Nombre,
                Puesto = e.Puesto.Nombre,
                SalarioBase = e.SalarioBase,
                Estado = e.Estado.ToString()
            }).ToListAsync();
        _grid.DataSource = filas;
    }

    private Fila? Seleccion() => _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].DataBoundItem as Fila : null;

    private async Task EditarAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione un empleado.", "Empleados", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new FormEmpleadoEditar(true, fila.Id);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task CambioSalarialAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            return;
        }

        var motivo = Microsoft.VisualBasic.Interaction.InputBox($"Motivo del cambio salarial ({fila.NombreCompleto}):", "Cambio salarial", "", -1, -1);
        if (motivo == null)
        {
            return;
        }

        var nuevo = Microsoft.VisualBasic.Interaction.InputBox($"Nuevo salario para {fila.NombreCompleto} (actual {fila.SalarioBase:N2}):", "Cambio salarial", fila.SalarioBase.ToString("0.00"), -1, -1);
        if (nuevo == null)
        {
            return;
        }

        if (!decimal.TryParse(nuevo.Replace('.', ','), out var valor) || valor <= 0)
        {
            MessageBox.Show(this, "El salario debe ser mayor que cero.", "Cambio salarial", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var db = BaseDatos.Crear();
        var empleado = await db.Empleados.FindAsync(fila.Id);
        if (empleado == null)
        {
            return;
        }

        var cambio = new RPE.Web.Modelos.Entidades.CambioSalarial
        {
            EmpleadoId = empleado.Id,
            SalarioAnterior = empleado.SalarioBase,
            SalarioNuevo = valor,
            Fecha = DateTime.Today,
            Motivo = motivo?.Trim() ?? "",
            UsuarioId = Sesion.UsuarioId
        };
        empleado.SalarioBase = valor;
        db.CambiosSalariales.Add(cambio);
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "RRHH", "CambioSalarial", cambio.Id,
            $"Cambio salarial de '{empleado.Nombres}': {cambio.SalarioAnterior:N2} -> {cambio.SalarioNuevo:N2}.");
        await CargarAsync();
    }

    private async Task CambioPuestoAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var empleado = await db.Empleados.Include(e => e.Departamento).Include(e => e.Puesto).AsNoTracking().FirstOrDefaultAsync(e => e.Id == fila.Id);
        if (empleado == null)
        {
            return;
        }

        var puestos = await db.Puestos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        var deptos = await db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        using var f = new FormCambioPuesto(empleado, puestos, deptos);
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

        var menu = new ContextMenuStrip();
        foreach (var est in Enum.GetValues<EstadoEmpleado>())
        {
            var item = new ToolStripMenuItem(est.ToString());
            item.Click += async (_, _) =>
            {
                using var db = BaseDatos.Crear();
                var e = await db.Empleados.FindAsync(fila.Id);
                if (e == null)
                {
                    return;
                }

                e.Estado = est;
                await db.SaveChangesAsync();
                await Auditor.RegistrarAsync("Acciones", "RRHH", "Empleado", e.Id, $"Cambió el estado del empleado '{e.Nombres}' a {est}.");
                await CargarAsync();
            };
            menu.Items.Add(item);
        }

        menu.Show(Cursor.Position);
    }

    private void AbrirExpediente()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione un empleado para ver su expediente.", "Expediente Digital", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new FormExpediente(fila.Id);
        f.ShowDialog(this);
    }
}

/// <summary>Alta/edición de empleado.</summary>
public sealed class FormEmpleadoEditar : Form
{
    private readonly bool _esEdicion;
    private readonly int _id;
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtNombres = new();
    private readonly TextBox _txtApellidos = new();
    private readonly TextBox _txtDui = new();
    private readonly DateTimePicker _dtpNacimiento = new() { Format = DateTimePickerFormat.Short };
    private readonly ComboBox _cmbGenero = new();
    private readonly ComboBox _cmbEstadoCivil = new();
    private readonly TextBox _txtTelefono = new();
    private readonly TextBox _txtCorreo = new();
    private readonly TextBox _txtDireccion = new();
    private readonly TextBox _txtContactoNombre = new();
    private readonly TextBox _txtContactoTelefono = new();
    private readonly ComboBox _cmbDepartamento = new();
    private readonly ComboBox _cmbPuesto = new();
    private readonly DateTimePicker _dtpContratacion = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
    private readonly ComboBox _cmbTipoContrato = new();
    private readonly ComboBox _cmbJornada = new();
    private readonly TextBox _txtSalario = new();
    private readonly ComboBox _cmbSupervisor = new();
    private readonly ComboBox _cmbUsuario = new();
    private readonly ComboBox _cmbHorario = new();
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    public FormEmpleadoEditar(bool esEdicion, int id = 0)
    {
        _esEdicion = esEdicion;
        _id = id;
        Text = esEdicion ? "Editar empleado" : "Nuevo empleado";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(560, 640);
        Font = new Font("Segoe UI", 9.5F);

        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        int y = 16;
        var labels = new (string Text, Control Ctrl)[]
        {
            ("Código *", _txtCodigo), ("Nombres *", _txtNombres), ("Apellidos *", _txtApellidos),
            ("DUI", _txtDui), ("F. nacimiento", _dtpNacimiento), ("Género", _cmbGenero),
            ("Estado civil", _cmbEstadoCivil), ("Teléfono", _txtTelefono), ("Correo", _txtCorreo),
            ("Dirección", _txtDireccion), ("Contacto emergencia", _txtContactoNombre),
            ("Tel. emergencia", _txtContactoTelefono), ("Departamento *", _cmbDepartamento),
            ("Puesto *", _cmbPuesto), ("F. contratación", _dtpContratacion),
            ("Tipo contrato", _cmbTipoContrato), ("Jornada", _cmbJornada), ("Salario base", _txtSalario),
            ("Supervisor", _cmbSupervisor), ("Usuario vinculado", _cmbUsuario), ("Horario", _cmbHorario)
        };

        foreach (var (texto, ctrl) in labels)
        {
            var lbl = new Label { Text = texto, AutoSize = true, Location = new Point(24, y + 3) };
            panel.Controls.Add(lbl);
            int x = 190;
            int w = 330;
            if (ctrl is DateTimePicker)
            {
                ctrl.Location = new Point(x, y);
                ctrl.Width = 150;
            }
            else if (ctrl is ComboBox cmb)
            {
                cmb.Location = new Point(x, y);
                cmb.Width = w;
                cmb.DropDownStyle = ComboBoxStyle.DropDownList;
                cmb.Items.Clear();
            }
            else
            {
                ctrl.Location = new Point(x, y);
                ctrl.Width = w;
            }

            panel.Controls.Add(ctrl);
            y += 38;
        }

        foreach (var g in Enum.GetValues<TipoContrato>())
        {
            _cmbTipoContrato.Items.Add(new ElementoCombo((int)g, g.ToString()));
        }

        _cmbTipoContrato.SelectedIndex = 0;

        foreach (var j in Enum.GetValues<TipoJornada>())
        {
            _cmbJornada.Items.Add(new ElementoCombo((int)j, j.ToString()));
        }

        _cmbJornada.SelectedIndex = 0;
        _cmbGenero.Items.AddRange(new object[] { "Masculino", "Femenino" });
        _cmbEstadoCivil.Items.AddRange(new object[] { "Soltero/a", "Casado/a", "Divorciado/a", "Viudo/a" });

        _lblError.Location = new Point(24, y + 4);
        panel.Controls.Add(_lblError);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(110, 34), Location = new Point(310, y + 4), DialogResult = DialogResult.Cancel };
        panel.Controls.Add(btnCancelar);
        var btnGuardar = new Button
        {
            Text = "Guardar",
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(110, 34),
            Location = new Point(430, y + 4)
        };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        panel.Controls.Add(btnGuardar);
        Controls.Add(panel);
        AcceptButton = btnGuardar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();

        var deptos = await db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        _cmbDepartamento.Items.AddRange(deptos.Select(d => new ElementoCombo(d.Id, d.Nombre)).ToArray());

        var puestos = await db.Puestos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        _cmbPuesto.Items.AddRange(puestos.Select(p => new ElementoCombo(p.Id, p.Nombre)).ToArray());

        var supervisores = await db.Empleados.Where(em => em.Estado == EstadoEmpleado.Activo && em.EstadoRegistro == EstadoRegistro.Activo && em.Id != _id)
            .OrderBy(em => em.Apellidos).ToListAsync();
        _cmbSupervisor.Items.Add(new ElementoCombo(0, "(ninguno)"));
        _cmbSupervisor.Items.AddRange(supervisores.Select(em => new ElementoCombo(em.Id, $"{em.Apellidos}, {em.Nombres}")).ToArray());

        var usuarios = await db.Usuarios.Where(u => u.EstadoRegistro == EstadoRegistro.Activo).OrderBy(u => u.Nombres).ToListAsync();
        _cmbUsuario.Items.Add(new ElementoCombo(0, "(ninguno)"));
        _cmbUsuario.Items.AddRange(usuarios.Select(u => new ElementoCombo(u.Id, $"{u.Nombres} {u.Apellidos} ({u.NombreUsuario})")).ToArray());

        var horarios = await db.Horarios.Where(h => h.Estado == EstadoRegistro.Activo).OrderBy(h => h.Nombre).ToListAsync();
        _cmbHorario.Items.Add(new ElementoCombo(0, "(ninguno)"));
        _cmbHorario.Items.AddRange(horarios.Select(h => new ElementoCombo(h.Id, h.Nombre)).ToArray());

        foreach (var cmb in new[] { _cmbDepartamento, _cmbPuesto, _cmbSupervisor, _cmbUsuario, _cmbHorario })
        {
            if (cmb.Items.Count > 0)
            {
                cmb.SelectedIndex = 0;
            }
        }

        if (_esEdicion)
        {
            var em = await db.Empleados.AsNoTracking().FirstOrDefaultAsync(x => x.Id == _id);
            if (em != null)
            {
                _txtCodigo.Text = em.Codigo;
                _txtNombres.Text = em.Nombres;
                _txtApellidos.Text = em.Apellidos;
                _txtDui.Text = em.Dui;
                _dtpNacimiento.Value = em.FechaNacimiento.Year > 1900 ? em.FechaNacimiento : DateTime.Today;
                if (_cmbGenero.Items.Contains(em.Genero))
                {
                    _cmbGenero.SelectedItem = em.Genero;
                }

                if (_cmbEstadoCivil.Items.Contains(em.EstadoCivil))
                {
                    _cmbEstadoCivil.SelectedItem = em.EstadoCivil;
                }

                _txtTelefono.Text = em.Telefono;
                _txtCorreo.Text = em.Correo;
                _txtDireccion.Text = em.Direccion;
                _txtContactoNombre.Text = em.ContactoEmergenciaNombre;
                _txtContactoTelefono.Text = em.ContactoEmergenciaTelefono;
                SelecPorId(_cmbDepartamento, em.DepartamentoId);
                SelecPorId(_cmbPuesto, em.PuestoId);
                _dtpContratacion.Value = em.FechaContratacion;
                SelecPorId(_cmbTipoContrato, (int)em.TipoContrato);
                SelecPorId(_cmbJornada, (int)em.Jornada);
                _txtSalario.Text = em.SalarioBase.ToString("0.00");
                SelecPorId(_cmbSupervisor, em.SupervisorId ?? 0);
                SelecPorId(_cmbUsuario, em.UsuarioId ?? 0);
                SelecPorId(_cmbHorario, em.HorarioId ?? 0);
            }
        }
    }

    private static void SelecPorId(ComboBox cmb, int id)
    {
        foreach (var item in cmb.Items)
        {
            if (item is ElementoCombo ec && ec.Id == id)
            {
                cmb.SelectedItem = item;
                return;
            }
        }

        if (cmb.Items.Count > 0 && cmb.SelectedIndex < 0)
        {
            cmb.SelectedIndex = 0;
        }
    }

    private static decimal ObtenerDecimal(string texto) =>
        decimal.TryParse(texto?.Replace('.', ','), out var v) ? v : 0m;

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        if (string.IsNullOrWhiteSpace(_txtCodigo.Text) || string.IsNullOrWhiteSpace(_txtNombres.Text) ||
            string.IsNullOrWhiteSpace(_txtApellidos.Text) || _cmbDepartamento.SelectedItem is not ElementoCombo ||
            _cmbPuesto.SelectedItem is not ElementoCombo)
        {
            _lblError.Text = "Complete código, nombres, apellidos, departamento y puesto.";
            return;
        }

        using var db = BaseDatos.Crear();
        var codigo = _txtCodigo.Text.Trim();
        if (await db.Empleados.AnyAsync(x => x.Codigo == codigo && x.Id != _id))
        {
            _lblError.Text = "Ese código ya está en uso.";
            return;
        }

        var empleado = await db.Empleados.FindAsync(_id);
        if (!_esEdicion)
        {
            empleado = new RPE.Web.Modelos.Entidades.Empleado { Estado = EstadoEmpleado.Activo, EstadoRegistro = EstadoRegistro.Activo };
            db.Empleados.Add(empleado);
        }

        if (empleado != null)
        {
            empleado.Codigo = codigo.ToUpper();
            empleado.Nombres = _txtNombres.Text.Trim();
            empleado.Apellidos = _txtApellidos.Text.Trim();
            empleado.Dui = _txtDui.Text.Trim();
            empleado.FechaNacimiento = _dtpNacimiento.Value;
            empleado.Genero = _cmbGenero.SelectedItem?.ToString() ?? "";
            empleado.EstadoCivil = _cmbEstadoCivil.SelectedItem?.ToString() ?? "";
            empleado.Telefono = _txtTelefono.Text.Trim();
            empleado.Correo = _txtCorreo.Text.Trim();
            empleado.Direccion = _txtDireccion.Text.Trim();
            empleado.ContactoEmergenciaNombre = _txtContactoNombre.Text.Trim();
            empleado.ContactoEmergenciaTelefono = _txtContactoTelefono.Text.Trim();
            empleado.DepartamentoId = ((ElementoCombo)_cmbDepartamento.SelectedItem).Id;
            empleado.PuestoId = ((ElementoCombo)_cmbPuesto.SelectedItem).Id;
            empleado.FechaContratacion = _dtpContratacion.Value;
            empleado.TipoContrato = _cmbTipoContrato.SelectedItem is ElementoCombo tc ? (TipoContrato)tc.Id : TipoContrato.TiempoIndefinido;
            empleado.Jornada = _cmbJornada.SelectedItem is ElementoCombo jn ? (TipoJornada)jn.Id : TipoJornada.TiempoCompleto;
            empleado.SalarioBase = ObtenerDecimal(_txtSalario.Text);
            empleado.SupervisorId = _cmbSupervisor.SelectedItem is ElementoCombo sup && sup.Id > 0 ? sup.Id : null;
            empleado.UsuarioId = _cmbUsuario.SelectedItem is ElementoCombo usu && usu.Id > 0 ? usu.Id : null;
            empleado.HorarioId = _cmbHorario.SelectedItem is ElementoCombo hor && hor.Id > 0 ? hor.Id : null;
        }

        await db.SaveChangesAsync();
        if (empleado != null)
        {
            if (_esEdicion)
            {
                await Auditor.RegistrarAsync("Acciones", "RRHH", "Empleado", empleado.Id, $"Editó al empleado '{empleado.Nombres} {empleado.Apellidos}'.");
            }
            else
            {
                await Auditor.RegistrarAsync("Acciones", "RRHH", "Empleado", empleado.Id, $"Registró al empleado '{empleado.Nombres} {empleado.Apellidos}'.");
            }
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Cambio de puesto con departamento opcional.</summary>
public sealed class FormCambioPuesto : Form
{
    private readonly RPE.Web.Modelos.Entidades.Empleado _empleado;
    private readonly List<RPE.Web.Modelos.Entidades.Puesto> _puestos;
    private readonly List<RPE.Web.Modelos.Entidades.Departamento> _deptos;
    private readonly ComboBox _cmbPuesto = new();
    private readonly ComboBox _cmbDepartamento = new();
    private readonly TextBox _txtMotivo = new();
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    public FormCambioPuesto(RPE.Web.Modelos.Entidades.Empleado empleado, List<RPE.Web.Modelos.Entidades.Puesto> puestos, List<RPE.Web.Modelos.Entidades.Departamento> deptos)
    {
        _empleado = empleado;
        _puestos = puestos;
        _deptos = deptos;
        Text = $"Cambio de puesto — {empleado.Apellidos}, {empleado.Nombres}";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(430, 240);
        Font = new Font("Segoe UI", 9.5F);

        var lblP = new Label { Text = "Puesto nuevo", AutoSize = true, Location = new Point(24, 20) };
        Controls.Add(lblP);
        _cmbPuesto.Location = new Point(150, 16);
        _cmbPuesto.Size = new Size(250, 26);
        _cmbPuesto.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(_cmbPuesto);

        var lblD = new Label { Text = "Departamento nuevo", AutoSize = true, Location = new Point(24, 56) };
        Controls.Add(lblD);
        _cmbDepartamento.Location = new Point(150, 52);
        _cmbDepartamento.Size = new Size(250, 26);
        Controls.Add(_cmbDepartamento);

        var lblM = new Label { Text = "Motivo", AutoSize = true, Location = new Point(24, 92) };
        Controls.Add(lblM);
        _txtMotivo.Location = new Point(150, 88);
        _txtMotivo.Size = new Size(250, 25);
        Controls.Add(_txtMotivo);

        _lblError.Location = new Point(24, 128);
        Controls.Add(_lblError);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(202, 164), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnGuardar = new Button { Text = "Guardar", BackColor = Color.FromArgb(33, 150, 243), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(310, 164) };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _cmbPuesto.Items.Add(new ElementoCombo(0, "(sin cambio)"));
        _cmbPuesto.Items.AddRange(_puestos.Select(p => new ElementoCombo(p.Id, p.Nombre)).ToArray());
        _cmbDepartamento.Items.Add(new ElementoCombo(0, "(sin cambio)"));
        _cmbDepartamento.Items.AddRange(_deptos.Select(d => new ElementoCombo(d.Id, d.Nombre)).ToArray());
        SelecPorId(_cmbPuesto, _empleado.PuestoId);
        SelecPorId(_cmbDepartamento, _empleado.DepartamentoId);
    }

    private static void SelecPorId(ComboBox cmb, int id)
    {
        foreach (var item in cmb.Items)
        {
            if (item is ElementoCombo ec && ec.Id == id)
            {
                cmb.SelectedItem = item;
                return;
            }
        }

        if (cmb.Items.Count > 0 && cmb.SelectedIndex < 0)
        {
            cmb.SelectedIndex = 0;
        }
    }

    private async Task GuardarAsync()
    {
        if (_cmbPuesto.SelectedItem is not ElementoCombo puestoNuevo || _cmbDepartamento.SelectedItem is not ElementoCombo depNuevo)
        {
            _lblError.Text = "Seleccione puesto y/o departamento.";
            return;
        }

        using var db = BaseDatos.Crear();
        var empleado = await db.Empleados.FindAsync(_empleado.Id);
        if (empleado == null)
        {
            return;
        }

        var cambio = new RPE.Web.Modelos.Entidades.CambioPuesto
        {
            EmpleadoId = empleado.Id,
            PuestoAnteriorId = empleado.PuestoId,
            DepartamentoAnteriorId = empleado.DepartamentoId,
            PuestoNuevoId = puestoNuevo.Id > 0 ? puestoNuevo.Id : null,
            DepartamentoNuevoId = depNuevo.Id > 0 ? depNuevo.Id : null,
            Fecha = DateTime.Today,
            Motivo = _txtMotivo.Text.Trim(),
            UsuarioId = Sesion.UsuarioId
        };
        if (puestoNuevo.Id > 0)
        {
            empleado.PuestoId = puestoNuevo.Id;
        }

        if (depNuevo.Id > 0)
        {
            empleado.DepartamentoId = depNuevo.Id;
        }

        db.CambiosPuesto.Add(cambio);
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "RRHH", "CambioPuesto", cambio.Id,
            $"Cambio de puesto para '{empleado.Nombres}'.");
        DialogResult = DialogResult.OK;
        Close();
    }
}