using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormAsistencia : Form
{
    private readonly DateTimePicker _dtpFecha = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
    private readonly ComboBox _cmbDepartamento = new();
    private readonly DataGridView _grid = new();
    private readonly bool _permitirMarcar = Sesion.TieneAlgunPermiso("asistencia.edit", "asistencia.registrar");

    private sealed class Fila
    {
        public int EmpleadoId { get; set; }
        public string Empleado { get; set; } = "";
        public string Entrada { get; set; } = "";
        public string Salida { get; set; } = "";
        public decimal Horas { get; set; }
        public int Retraso { get; set; }
        public string Metodo { get; set; } = "";
    }

    public FormAsistencia()
    {
        Text = "Asistencia";
        Width = 900;
        Height = 540;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        toolbar.Items.Add(new ToolStripLabel("Fecha:"));
        _dtpFecha.ValueChanged += async (_, _) => await CargarAsync();
        toolbar.Items.Add(new ToolStripControlHost(_dtpFecha));

        _cmbDepartamento.Width = 160;
        toolbar.Items.Add(new ToolStripLabel("Depto:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbDepartamento));

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());
        var btnMarcar = new ToolStripButton("Marcar marcaje") { Enabled = _permitirMarcar };
        btnMarcar.Click += async (_, _) => await MarcarAsync();
        toolbar.Items.Add(btnMarcar);

        var btnPin = new ToolStripButton("Marcar con PIN");
        btnPin.Click += async (_, _) => await MarcarPinAsync();
        toolbar.Items.Add(btnPin);

        var btnResumen = new ToolStripButton("Resumen");
        btnResumen.Click += async (_, _) =>
        {
            using var f = new FormResumenAsistencia();
            f.ShowDialog(this);
        };
        toolbar.Items.Add(btnResumen);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleado", DataPropertyName = "Empleado", FillWeight = 34 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Entrada", DataPropertyName = "Entrada", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Salida", DataPropertyName = "Salida", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Horas", DataPropertyName = "Horas", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Retraso(min)", DataPropertyName = "Retraso", FillWeight = 11, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Método", DataPropertyName = "Metodo", FillWeight = 10 });
        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        _cmbDepartamento.Items.Add(new ElementoCombo(0, "(todos)"));
        var deptos = await db.Departamentos.Where(d => d.Estado == EstadoRegistro.Activo).OrderBy(d => d.Nombre).ToListAsync();
        _cmbDepartamento.Items.AddRange(deptos.Select(d => new ElementoCombo(d.Id, d.Nombre)).ToArray());
        _cmbDepartamento.SelectedIndexChanged += async (_, _) => await CargarAsync();
        _cmbDepartamento.SelectedIndex = 0;
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var dia = DateOnly.FromDateTime(_dtpFecha.Value.Date);
        var consulta = db.Asistencias.Include(a => a.Empleado).AsNoTracking()
            .Where(a => a.Fecha == dia).AsQueryable();
        if (_cmbDepartamento.SelectedItem is ElementoCombo dep && dep.Id > 0)
        {
            consulta = consulta.Where(a => a.Empleado.DepartamentoId == dep.Id);
        }

        var filas = await consulta.OrderBy(a => a.Empleado.Apellidos).ThenBy(a => a.Empleado.Nombres)
            .Select(a => new Fila
            {
                EmpleadoId = a.EmpleadoId,
                Empleado = a.Empleado.Apellidos + ", " + a.Empleado.Nombres,
                Entrada = a.Entrada.HasValue ? a.Entrada.Value.ToString("HH:mm") : "",
                Salida = a.Salida.HasValue ? a.Salida.Value.ToString("HH:mm") : "",
                Horas = a.HorasTrabajadas,
                Retraso = a.MinutosRetraso,
                Metodo = a.Metodo
            }).ToListAsync();
        _grid.DataSource = filas;
    }

    private async Task MarcarAsync()
    {
        using var db = BaseDatos.Crear();
        var dia = DateOnly.FromDateTime(_dtpFecha.Value.Date);
        var empleados = await db.Empleados
            .Where(e => e.Estado == EstadoEmpleado.Activo && e.EstadoRegistro == EstadoRegistro.Activo
                && !db.Asistencias.Any(a => a.EmpleadoId == e.Id && a.Fecha == dia))
            .OrderBy(e => e.Apellidos).ToListAsync();
        if (empleados.Count == 0)
        {
            MessageBox.Show(this, "No hay empleados pendientes de marcar para esta fecha.", "Asistencia", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new FormMarcarAsistencia(empleados, dia);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task MarcarPinAsync()
    {
        var pin = Microsoft.VisualBasic.Interaction.InputBox("Ingrese su PIN:", "Marcar con PIN", "", -1, -1);
        if (string.IsNullOrWhiteSpace(pin))
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var registroPin = await db.PinesEmpleados.Include(p => p.Empleado)
            .Where(p => p.Activo && p.Pin == pin.Trim()).FirstOrDefaultAsync();
        if (registroPin?.Empleado == null)
        {
            MessageBox.Show(this, "PIN inválido.", "Marcar con PIN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var asistencia = await db.Asistencias.FirstOrDefaultAsync(a => a.EmpleadoId == registroPin.EmpleadoId && a.Fecha == hoy);

        if (asistencia == null)
        {
            asistencia = new RPE.Web.Modelos.Entidades.Asistencia
            {
                EmpleadoId = registroPin.EmpleadoId,
                Fecha = hoy,
                Entrada = DateTime.Now,
                Metodo = "PIN"
            };
            db.Asistencias.Add(asistencia);
            CalcularRetraso(db, asistencia);
            await db.SaveChangesAsync();
            MessageBox.Show(this, $"Bienvenido {registroPin.Empleado.Nombres} {registroPin.Empleado.Apellidos}. Entrada registrada.",
                "Marcar con PIN", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else if (asistencia.Salida == null)
        {
            asistencia.Salida = DateTime.Now;
            asistencia.Metodo = "PIN";
            CalcularHoras(asistencia);
            await db.SaveChangesAsync();
            MessageBox.Show(this, $"Hasta luego {registroPin.Empleado.Nombres}. Salida registrada.",
                "Marcar con PIN", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show(this, "Ya registró salida hoy.", "Marcar con PIN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal static void CalcularHoras(RPE.Web.Modelos.Entidades.Asistencia a)
    {
        if (a.Entrada.HasValue && a.Salida.HasValue)
        {
            var total = a.Salida - a.Entrada;
            if (a.EntradaAlmuerzo.HasValue && a.SalidaAlmuerzo.HasValue)
            {
                total -= (a.SalidaAlmuerzo - a.EntradaAlmuerzo);
            }

            a.HorasTrabajadas = Math.Round(Math.Max(0, (decimal)total.Value.TotalHours), 2);
        }
    }

    internal static void CalcularRetraso(RPE.Web.Datos.RpeContext db, RPE.Web.Modelos.Entidades.Asistencia a)
    {
        var empleado = db.Empleados.Include(e => e.Horario).AsNoTracking().FirstOrDefault(e => e.Id == a.EmpleadoId);
        if (empleado?.Horario == null || a.Entrada == null)
        {
            a.MinutosRetraso = 0;
            return;
        }

        TimeSpan entradaEsperada = a.Fecha.DayOfWeek switch
        {
            DayOfWeek.Monday => empleado.Horario.LunesEntrada ?? TimeSpan.Zero,
            DayOfWeek.Tuesday => empleado.Horario.MartesEntrada ?? TimeSpan.Zero,
            DayOfWeek.Wednesday => empleado.Horario.MiercolesEntrada ?? TimeSpan.Zero,
            DayOfWeek.Thursday => empleado.Horario.JuevesEntrada ?? TimeSpan.Zero,
            DayOfWeek.Friday => empleado.Horario.ViernesEntrada ?? TimeSpan.Zero,
            DayOfWeek.Saturday => empleado.Horario.SabadoEntrada ?? TimeSpan.Zero,
            _ => empleado.Horario.DomingoEntrada ?? TimeSpan.Zero
        };

        var diferencia = a.Entrada.Value.TimeOfDay - entradaEsperada;
        a.MinutosRetraso = diferencia > TimeSpan.FromMinutes(10) ? (int)diferencia.TotalMinutes : 0;
    }
}

/// <summary>Marcaje manual de un empleado en un día.</summary>
public sealed class FormMarcarAsistencia : Form
{
    private readonly ComboBox _cmbEmpleado = new();
    private readonly ComboBox _cmbTipo = new();
    private readonly DateOnly _dia;
    private readonly Label _lblError = new() { ForeColor = Color.Firebrick, AutoSize = true };

    public FormMarcarAsistencia(List<RPE.Web.Modelos.Entidades.Empleado> empleados, DateOnly dia)
    {
        _dia = dia;
        Text = $"Marcaje — {dia:dd/MM/yyyy}";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 210);
        Font = new Font("Segoe UI", 9.5F);

        var lblE = new Label { Text = "Empleado *", AutoSize = true, Location = new Point(24, 22) };
        Controls.Add(lblE);
        _cmbEmpleado.Location = new Point(110, 18);
        _cmbEmpleado.Size = new Size(280, 26);
        _cmbEmpleado.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbEmpleado.Items.AddRange(empleados.Select(e => new ElementoCombo(e.Id, $"{e.Apellidos}, {e.Nombres}")).ToArray());
        if (_cmbEmpleado.Items.Count > 0)
        {
            _cmbEmpleado.SelectedIndex = 0;
        }

        Controls.Add(_cmbEmpleado);

        var lblT = new Label { Text = "Tipo de marcaje *", AutoSize = true, Location = new Point(24, 62) };
        Controls.Add(lblT);
        _cmbTipo.Location = new Point(110, 58);
        _cmbTipo.Size = new Size(280, 26);
        _cmbTipo.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTipo.Items.AddRange(new object[] { "entrada", "salida", "entrada_almuerzo", "salida_almuerzo" });
        _cmbTipo.SelectedIndex = 0;
        Controls.Add(_cmbTipo);

        _lblError.Location = new Point(24, 100);
        Controls.Add(_lblError);

        var btnCancelar = new Button { Text = "Cancelar", FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(192, 140), DialogResult = DialogResult.Cancel };
        Controls.Add(btnCancelar);
        var btnGuardar = new Button { Text = "Guardar", BackColor = Color.FromArgb(33, 150, 243), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Size = new Size(100, 32), Location = new Point(300, 140) };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;
    }

    private async Task GuardarAsync()
    {
        if (_cmbEmpleado.SelectedItem is not ElementoCombo emp)
        {
            _lblError.Text = "Seleccione un empleado.";
            return;
        }

        var tipo = _cmbTipo.SelectedItem?.ToString() ?? "";
        using var db = BaseDatos.Crear();
        var asistencia = await db.Asistencias.FirstOrDefaultAsync(a => a.EmpleadoId == emp.Id && a.Fecha == _dia);
        if (asistencia == null)
        {
            asistencia = new RPE.Web.Modelos.Entidades.Asistencia
            {
                EmpleadoId = emp.Id,
                Fecha = _dia,
                FechaRegistro = DateTime.Now
            };
            db.Asistencias.Add(asistencia);
        }

        switch (tipo)
        {
            case "entrada":
                if (asistencia.Entrada.HasValue)
                {
                    _lblError.Text = "Marcaje no válido para hoy.";
                    return;
                }

                asistencia.Entrada = DateTime.Now;
                FormAsistencia.CalcularRetraso(db, asistencia);
                break;
            case "salida":
                if (asistencia.Salida.HasValue)
                {
                    _lblError.Text = "Marcaje no válido para hoy.";
                    return;
                }

                asistencia.Salida = DateTime.Now;
                break;
            case "entrada_almuerzo":
                if (asistencia.EntradaAlmuerzo.HasValue)
                {
                    _lblError.Text = "Marcaje no válido para hoy.";
                    return;
                }

                asistencia.EntradaAlmuerzo = DateTime.Now;
                break;
            case "salida_almuerzo":
                if (asistencia.SalidaAlmuerzo.HasValue)
                {
                    _lblError.Text = "Marcaje no válido para hoy.";
                    return;
                }

                asistencia.SalidaAlmuerzo = DateTime.Now;
                break;
            default:
                return;
        }

        asistencia.Metodo = "Usuario";
        asistencia.MarcadoPorId = Sesion.UsuarioId;
        FormAsistencia.CalcularHoras(asistencia);
        await db.SaveChangesAsync();
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Resumen horario por empleado en un rango.</summary>
public sealed class FormResumenAsistencia : Form
{
    private readonly DateTimePicker _dtpDesde = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-30) };
    private readonly DateTimePicker _dtpHasta = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
    private readonly DataGridView _grid = new();

    public FormResumenAsistencia()
    {
        Text = "Resumen de asistencia";
        Width = 720;
        Height = 480;
        StartPosition = FormStartPosition.CenterParent;

        var toolbar = new ToolStrip();
        toolbar.Items.Add(new ToolStripLabel("Desde:"));
        toolbar.Items.Add(new ToolStripControlHost(_dtpDesde));
        toolbar.Items.Add(new ToolStripLabel("Hasta:"));
        toolbar.Items.Add(new ToolStripControlHost(_dtpHasta));
        var btnGenerar = new ToolStripButton("Generar");
        btnGenerar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnGenerar);
        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleado", FillWeight = 40 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Horas", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Extras", FillWeight = 12, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Días", FillWeight = 12, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Retrasos(min)", FillWeight = 16, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        Controls.Add(_grid);
        Shown += async (_, _) => await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var desde = DateOnly.FromDateTime(_dtpDesde.Value.Date);
        var hasta = DateOnly.FromDateTime(_dtpHasta.Value.Date);
        var filas = await db.Asistencias.Include(a => a.Empleado).AsNoTracking()
            .Where(a => a.Fecha >= desde && a.Fecha <= hasta)
            .GroupBy(a => new { a.EmpleadoId, a.Empleado.Nombres, a.Empleado.Apellidos })
            .Select(g => new
            {
                Nombre = g.Key.Apellidos + ", " + g.Key.Nombres,
                Horas = Math.Round(g.Sum(x => x.HorasTrabajadas), 2),
                Extras = Math.Round(g.Sum(x => x.HorasExtras), 2),
                Dias = g.Count(),
                Retrasos = g.Sum(x => x.MinutosRetraso)
            })
            .OrderByDescending(x => x.Horas)
            .ToListAsync();
        _grid.DataSource = filas;
    }
}