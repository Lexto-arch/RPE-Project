using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormVacaciones : Form
{
    private readonly ComboBox _cmbEmpleado = new();
    private readonly ComboBox _cmbEstado = new();
    private readonly DataGridView _grid = new();

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Empleado { get; set; } = "";
        public string FechaInicio { get; set; } = "";
        public string FechaFin { get; set; } = "";
        public decimal Dias { get; set; }
        public decimal Disponibles { get; set; }
        public string Estado { get; set; } = "";
    }

    public FormVacaciones()
    {
        Text = "Vacaciones";
        Width = 860;
        Height = 500;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        _cmbEmpleado.Width = 190;
        toolbar.Items.Add(new ToolStripLabel("Empleado:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbEmpleado));

        _cmbEstado.Width = 120;
        toolbar.Items.Add(new ToolStripLabel("Estado:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbEstado));

        var btnRefrescar = new ToolStripButton("Buscar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());
        var btnNueva = new ToolStripButton("Nueva solicitud");
        btnNueva.Click += async (_, _) =>
        {
            using var f = new FormVacacionNueva();
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNueva);

        var btnAprobar = new ToolStripButton("Aprobar") { Enabled = Sesion.TienePermiso("vacaciones.aprobar") };
        btnAprobar.Click += async (_, _) => await CambiarEstadoAsync(true);
        toolbar.Items.Add(btnAprobar);

        var btnRechazar = new ToolStripButton("Rechazar") { Enabled = Sesion.TienePermiso("vacaciones.aprobar") };
        btnRechazar.Click += async (_, _) => await CambiarEstadoAsync(false);
        toolbar.Items.Add(btnRechazar);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleado", DataPropertyName = "Empleado", FillWeight = 28 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Inicio", DataPropertyName = "FechaInicio", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fin", DataPropertyName = "FechaFin", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Días", DataPropertyName = "Dias", FillWeight = 8, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Disponibles", DataPropertyName = "Disponibles", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", FillWeight = 12 });
        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        _cmbEmpleado.Items.Add(new ElementoCombo(0, "(todos)"));
        var emp = await db.Empleados.Where(x => x.EstadoRegistro == EstadoRegistro.Activo).OrderBy(x => x.Apellidos).ToListAsync();
        _cmbEmpleado.Items.AddRange(emp.Select(x => new ElementoCombo(x.Id, $"{x.Apellidos}, {x.Nombres}")).ToArray());

        _cmbEstado.Items.Add(new ElementoCombo(0, "(todos)"));
        foreach (var s in Enum.GetValues<EstadoSolicitud>())
        {
            _cmbEstado.Items.Add(new ElementoCombo((int)s, s.ToString()));
        }

        _cmbEmpleado.SelectedIndex = 0;
        _cmbEstado.SelectedIndex = 0;
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var consulta = db.SolicitudesVacaciones.Include(v => v.Empleado).AsNoTracking().AsQueryable();
        if (_cmbEmpleado.SelectedItem is ElementoCombo emp && emp.Id > 0)
        {
            consulta = consulta.Where(v => v.EmpleadoId == emp.Id);
        }

        if (_cmbEstado.SelectedItem is ElementoCombo estado && estado.Id > 0)
        {
            consulta = consulta.Where(v => v.Estado == (EstadoSolicitud)estado.Id);
        }

        var filas = await consulta.OrderByDescending(v => v.FechaCreacion)
            .Select(v => new Fila
            {
                Id = v.Id,
                Empleado = v.Empleado.Apellidos + ", " + v.Empleado.Nombres,
                FechaInicio = v.FechaInicio.ToString("dd/MM/yyyy"),
                FechaFin = v.FechaFin.ToString("dd/MM/yyyy"),
                Dias = v.DiasSolicitados,
                Disponibles = v.DiasDisponibles,
                Estado = v.Estado.ToString()
            }).ToListAsync();
        _grid.DataSource = filas;
    }

    private async Task CambiarEstadoAsync(bool aprobar)
    {
        if (_grid.SelectedRows.Count == 0)
        {
            MessageBox.Show(this, "Seleccione una solicitud.", "Vacaciones", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var fila = (Fila)_grid.SelectedRows[0].DataBoundItem;
        using var db = BaseDatos.Crear();
        var solicitud = await db.SolicitudesVacaciones.Include(v => v.Empleado).FirstOrDefaultAsync(v => v.Id == fila.Id);
        if (solicitud == null)
        {
            return;
        }

        if (solicitud.Estado != EstadoSolicitud.Pendiente)
        {
            MessageBox.Show(this, "Solo puede modificar solicitudes pendientes.", "Vacaciones", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        solicitud.Estado = aprobar ? EstadoSolicitud.Aprobada : EstadoSolicitud.Rechazada;
        solicitud.UsuarioApruebaId = Sesion.UsuarioId;
        solicitud.FechaAprobacion = DateTime.Now;
        if (aprobar)
        {
            solicitud.Empleado.Estado = EstadoEmpleado.Vacaciones;
        }

        await db.SaveChangesAsync();
        var verbo = aprobar ? "aprobó" : "rechazó";
        await Auditor.RegistrarAsync("Acciones", "RRHH", "Vacación", solicitud.Id,
            $"{verbo} la solicitud de vacaciones de '{solicitud.Empleado.Nombres}'.");
        await CargarAsync();
    }
}

public sealed class FormVacacionNueva : Form
{
    private readonly ComboBox _cmbEmpleado = new();
    private readonly DateTimePicker _dtpInicio = new() { Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _dtpFin = new() { Format = DateTimePickerFormat.Short };
    private readonly TextBox _txtMotivo = new();
    private readonly Label _lblSaldo = new() { ForeColor = Color.DimGray, AutoSize = true };
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    private List<RPE.Web.Modelos.Entidades.Empleado> _empleados = new();
    private decimal _diasPorAnio = 15;

    public FormVacacionNueva()
    {
        Text = "Nueva solicitud de vacaciones";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 300);
        Font = new Font("Segoe UI", 9.5F);

        var lblE = new Label { Text = "Empleado *", AutoSize = true, Location = new Point(24, 22) };
        Controls.Add(lblE);
        _cmbEmpleado.Location = new Point(130, 18);
        _cmbEmpleado.Size = new Size(300, 26);
        _cmbEmpleado.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbEmpleado.SelectedIndexChanged += (_, _) => CalcularSaldo();
        Controls.Add(_cmbEmpleado);

        var lblI = new Label { Text = "Fecha inicio", AutoSize = true, Location = new Point(24, 62) };
        Controls.Add(lblI);
        _dtpInicio.Location = new Point(130, 58);
        _dtpInicio.Size = new Size(150, 25);
        _dtpInicio.ValueChanged += (_, _) => CalcularSaldo();
        Controls.Add(_dtpInicio);

        var lblF = new Label { Text = "Fecha fin", AutoSize = true, Location = new Point(24, 98) };
        Controls.Add(lblF);
        _dtpFin.Location = new Point(130, 94);
        _dtpFin.Size = new Size(150, 25);
        _dtpFin.ValueChanged += (_, _) => CalcularSaldo();
        Controls.Add(_dtpFin);

        var lblM = new Label { Text = "Motivo", AutoSize = true, Location = new Point(24, 134) };
        Controls.Add(lblM);
        _txtMotivo.Location = new Point(130, 130);
        _txtMotivo.Size = new Size(300, 25);
        Controls.Add(_txtMotivo);

        _lblSaldo.Location = new Point(24, 170);
        Controls.Add(_lblSaldo);
        _lblError.Location = new Point(24, 194);
        Controls.Add(_lblError);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(232, 226), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnGuardar = new Button { Text = "Guardar", BackColor = Color.FromArgb(33, 150, 243), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(340, 226) };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        _diasPorAnio = decimal.TryParse((await db.Configuraciones.FirstOrDefaultAsync(c => c.Clave == "vacaciones.dias_por_anio"))?.Valor, out var v) ? v : 15m;
        _empleados = await db.Empleados.Where(x => x.EstadoRegistro == EstadoRegistro.Activo).OrderBy(x => x.Apellidos).ToListAsync();
        _cmbEmpleado.Items.AddRange(_empleados.Select(x => new ElementoCombo(x.Id, $"{x.Apellidos}, {x.Nombres}")).ToArray());
        if (_empleados.Count > 0)
        {
            _cmbEmpleado.SelectedIndex = 0;
        }
    }

    private void CalcularSaldo()
    {
        _lblSaldo.Text = "";
        if (_cmbEmpleado.SelectedItem is not ElementoCombo emp)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var usuario = db.Empleados.AsNoTracking().FirstOrDefault(x => x.Id == emp.Id);
        if (usuario == null)
        {
            return;
        }

        var diasUsados = db.SolicitudesVacaciones.Where(v => v.EmpleadoId == emp.Id && v.Estado == EstadoSolicitud.Aprobada)
            .Sum(v => (decimal?)v.DiasSolicitados) ?? 0;
        var anios = Math.Max(0, DateTime.Today.Year - usuario.FechaContratacion.Year);
        var disponibles = Math.Max(0, anios * _diasPorAnio - diasUsados);
        var diasSolicitados = (decimal)(_dtpFin.Value.Date - _dtpInicio.Value.Date).TotalDays + 1;
        _lblSaldo.Text = $"Empleado: {disponibles:N0} días disponibles; se solicitarán {diasSolicitados:N0}.";
    }

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        if (_dtpFin.Value.Date < _dtpInicio.Value.Date)
        {
            _lblError.Text = "La fecha de fin debe ser posterior al inicio.";
            return;
        }

        if (_cmbEmpleado.SelectedItem is not ElementoCombo emp)
        {
            _lblError.Text = "Seleccione un empleado.";
            return;
        }

        using var db = BaseDatos.Crear();
        var empleado = await db.Empleados.AsNoTracking().FirstOrDefaultAsync(x => x.Id == emp.Id);
        if (empleado == null)
        {
            return;
        }

        var diasUsados = await db.SolicitudesVacaciones.Where(v => v.EmpleadoId == emp.Id && v.Estado == EstadoSolicitud.Aprobada)
            .SumAsync(v => (decimal?)v.DiasSolicitados) ?? 0;
        var anios = Math.Max(0, DateTime.Today.Year - empleado.FechaContratacion.Year);
        var disponibles = Math.Max(0, anios * _diasPorAnio - diasUsados);
        var diasSolicitados = (decimal)(_dtpFin.Value.Date - _dtpInicio.Value.Date).TotalDays + 1;

        if (diasSolicitados > disponibles)
        {
            _lblError.Text = $"El empleado tiene {disponibles:N0} días disponibles y solicitó {diasSolicitados:N0}.";
            return;
        }

        var solicitud = new RPE.Web.Modelos.Entidades.SolicitudVacacion
        {
            EmpleadoId = emp.Id,
            FechaInicio = _dtpInicio.Value.Date,
            FechaFin = _dtpFin.Value.Date,
            DiasSolicitados = diasSolicitados,
            DiasDisponibles = disponibles,
            Motivo = _txtMotivo.Text?.Trim() ?? "",
            Estado = EstadoSolicitud.Pendiente,
            CreadaPorId = Sesion.UsuarioId
        };
        db.SolicitudesVacaciones.Add(solicitud);
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "RRHH", "Vacación", null,
            $"Solicitud de vacaciones ({diasSolicitados:N0} días) para '{empleado.Nombres}'.");
        DialogResult = DialogResult.OK;
        Close();
    }
}

public sealed class FormPermisosEmpleados : Form
{
    private readonly ComboBox _cmbEmpleado = new();
    private readonly ComboBox _cmbEstado = new();
    private readonly DataGridView _grid = new();

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Empleado { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Fecha { get; set; } = "";
        public string Motivo { get; set; } = "";
        public string Estado { get; set; } = "";
    }

    public FormPermisosEmpleados()
    {
        Text = "Permisos de empleados";
        Width = 860;
        Height = 500;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        _cmbEmpleado.Width = 180;
        toolbar.Items.Add(new ToolStripLabel("Empleado:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbEmpleado));
        _cmbEstado.Width = 110;
        toolbar.Items.Add(new ToolStripLabel("Estado:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbEstado));

        var btnRefrescar = new ToolStripButton("Buscar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());
        var btnNuevo = new ToolStripButton("Nuevo permiso");
        btnNuevo.Click += async (_, _) =>
        {
            using var f = new FormPermisoNuevo();
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNuevo);

        var btnAprobar = new ToolStripButton("Aprobar") { Enabled = Sesion.TienePermiso("permisos.aprobar") };
        btnAprobar.Click += async (_, _) => await CambiarEstadoAsync(true);
        toolbar.Items.Add(btnAprobar);

        var btnRechazar = new ToolStripButton("Rechazar") { Enabled = Sesion.TienePermiso("permisos.aprobar") };
        btnRechazar.Click += async (_, _) => await CambiarEstadoAsync(false);
        toolbar.Items.Add(btnRechazar);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleado", DataPropertyName = "Empleado", FillWeight = 26 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", DataPropertyName = "Tipo", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "Fecha", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Motivo", DataPropertyName = "Motivo", FillWeight = 30 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", FillWeight = 10 });
        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        _cmbEmpleado.Items.Add(new ElementoCombo(0, "(todos)"));
        var emp = await db.Empleados.Where(x => x.EstadoRegistro == EstadoRegistro.Activo).OrderBy(x => x.Apellidos).ToListAsync();
        _cmbEmpleado.Items.AddRange(emp.Select(x => new ElementoCombo(x.Id, $"{x.Apellidos}, {x.Nombres}")).ToArray());
        _cmbEstado.Items.Add(new ElementoCombo(0, "(todos)"));
        foreach (var s in Enum.GetValues<EstadoSolicitud>())
        {
            _cmbEstado.Items.Add(new ElementoCombo((int)s, s.ToString()));
        }

        _cmbEmpleado.SelectedIndex = 0;
        _cmbEstado.SelectedIndex = 0;
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var consulta = db.PermisosEmpleados.Include(p => p.Empleado).AsNoTracking().AsQueryable();
        if (_cmbEmpleado.SelectedItem is ElementoCombo emp && emp.Id > 0)
        {
            consulta = consulta.Where(p => p.EmpleadoId == emp.Id);
        }

        if (_cmbEstado.SelectedItem is ElementoCombo estado && estado.Id > 0)
        {
            consulta = consulta.Where(p => p.Estado == (EstadoSolicitud)estado.Id);
        }

        var filas = await consulta.OrderByDescending(p => p.FechaCreacion)
            .Select(p => new Fila
            {
                Id = p.Id,
                Empleado = p.Empleado.Apellidos + ", " + p.Empleado.Nombres,
                Tipo = p.Tipo.ToString(),
                Fecha = p.Fecha.ToString("dd/MM/yyyy"),
                Motivo = p.Motivo,
                Estado = p.Estado.ToString()
            }).ToListAsync();
        _grid.DataSource = filas;
    }

    private async Task CambiarEstadoAsync(bool aprobar)
    {
        if (_grid.SelectedRows.Count == 0)
        {
            MessageBox.Show(this, "Seleccione un permiso.", "Permisos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var fila = (Fila)_grid.SelectedRows[0].DataBoundItem;
        using var db = BaseDatos.Crear();
        var permiso = await db.PermisosEmpleados.Include(p => p.Empleado).FirstOrDefaultAsync(p => p.Id == fila.Id);
        if (permiso == null)
        {
            return;
        }

        if (permiso.Estado != EstadoSolicitud.Pendiente)
        {
            MessageBox.Show(this, "Solo puede modificar solicitudes pendientes.", "Permisos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        permiso.Estado = aprobar ? EstadoSolicitud.Aprobada : EstadoSolicitud.Rechazada;
        permiso.UsuarioApruebaId = Sesion.UsuarioId;
        permiso.FechaAprobacion = DateTime.Now;
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "RRHH", "PermisoEmpleado", permiso.Id,
            $"{permiso.Estado} el permiso de '{permiso.Empleado.Nombres}'.");
        await CargarAsync();
    }
}

public sealed class FormPermisoNuevo : Form
{
    private readonly ComboBox _cmbEmpleado = new();
    private readonly ComboBox _cmbTipo = new();
    private readonly DateTimePicker _dtpFecha = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
    private readonly TextBox _txtHora = new();
    private readonly TextBox _txtMotivo = new();
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    public FormPermisoNuevo()
    {
        Text = "Nuevo permiso de empleado";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(440, 280);
        Font = new Font("Segoe UI", 9.5F);

        var lblE = new Label { Text = "Empleado *", AutoSize = true, Location = new Point(24, 22) };
        Controls.Add(lblE);
        _cmbEmpleado.Location = new Point(130, 18);
        _cmbEmpleado.Size = new Size(280, 26);
        _cmbEmpleado.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(_cmbEmpleado);

        var lblT = new Label { Text = "Tipo *", AutoSize = true, Location = new Point(24, 62) };
        Controls.Add(lblT);
        _cmbTipo.Location = new Point(130, 58);
        _cmbTipo.Size = new Size(280, 26);
        _cmbTipo.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (var t in Enum.GetValues<TipoPermisoEmpleado>())
        {
            _cmbTipo.Items.Add(new ElementoCombo((int)t, t.ToString()));
        }

        _cmbTipo.SelectedIndex = 0;
        Controls.Add(_cmbTipo);

        var lblF = new Label { Text = "Fecha *", AutoSize = true, Location = new Point(24, 102) };
        Controls.Add(lblF);
        _dtpFecha.Location = new Point(130, 98);
        _dtpFecha.Size = new Size(130, 25);
        Controls.Add(_dtpFecha);

        var lblH = new Label { Text = "Hora", AutoSize = true, Location = new Point(270, 102) };
        Controls.Add(lblH);
        _txtHora.Location = new Point(330, 98);
        _txtHora.Size = new Size(80, 25);
        Controls.Add(_txtHora);

        var lblM = new Label { Text = "Motivo", AutoSize = true, Location = new Point(24, 138) };
        Controls.Add(lblM);
        _txtMotivo.Location = new Point(130, 134);
        _txtMotivo.Size = new Size(280, 25);
        Controls.Add(_txtMotivo);

        _lblError.Location = new Point(24, 176);
        Controls.Add(_lblError);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(212, 206), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnGuardar = new Button { Text = "Guardar", BackColor = Color.FromArgb(33, 150, 243), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(320, 206) };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        var emp = await db.Empleados.Where(x => x.EstadoRegistro == EstadoRegistro.Activo).OrderBy(x => x.Apellidos).ToListAsync();
        _cmbEmpleado.Items.AddRange(emp.Select(x => new ElementoCombo(x.Id, $"{x.Apellidos}, {x.Nombres}")).ToArray());
        if (_cmbEmpleado.Items.Count > 0)
        {
            _cmbEmpleado.SelectedIndex = 0;
        }
    }

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        if (_cmbEmpleado.SelectedItem is not ElementoCombo emp || _cmbTipo.SelectedItem is not ElementoCombo tipo)
        {
            _lblError.Text = "Seleccione empleado y tipo.";
            return;
        }

        TimeSpan? hora = null;
        if (!string.IsNullOrWhiteSpace(_txtHora.Text) && !TimeSpan.TryParse(_txtHora.Text.Trim(), out var hTemp))
        {
            _lblError.Text = "Hora inválida (use HH:mm).";
            return;
        }

        if (!string.IsNullOrWhiteSpace(_txtHora.Text))
        {
            hora = _txtHora.Text.Trim() == "" ? null : TimeSpan.Parse(_txtHora.Text.Trim());
        }

        using var db = BaseDatos.Crear();
        var empleado = await db.Empleados.FirstOrDefaultAsync(x => x.Id == emp.Id);
        if (empleado == null)
        {
            return;
        }

        var permiso = new RPE.Web.Modelos.Entidades.PermisoEmpleado
        {
            EmpleadoId = emp.Id,
            Tipo = (TipoPermisoEmpleado)tipo.Id,
            Fecha = _dtpFecha.Value,
            Hora = hora,
            Motivo = _txtMotivo.Text?.Trim() ?? "",
            Estado = EstadoSolicitud.Pendiente,
            CreadaPorId = Sesion.UsuarioId
        };
        db.PermisosEmpleados.Add(permiso);
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "RRHH", "PermisoEmpleado", null,
            $"Permiso ({permiso.Tipo}) para '{empleado.Nombres}' el {permiso.Fecha:dd/MM/yyyy}.");
        DialogResult = DialogResult.OK;
        Close();
    }
}