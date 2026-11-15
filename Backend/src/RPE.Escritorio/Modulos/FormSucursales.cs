using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormSucursales : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly DataGridView _grid = new();

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Direccion { get; set; } = "";
        public string Telefono { get; set; } = "";
        public string Responsable { get; set; } = "";
        public string Principal { get; set; } = "";
        public string Estado { get; set; } = "";
    }

    public FormSucursales()
    {
        Text = "Administración de Sucursales — RPE";
        Width = 900;
        Height = 480;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 220;
        _txtBuscar.ToolTipText = "Buscar sucursal...";
        toolbar.Items.Add(_txtBuscar);

        var btnBuscar = new ToolStripButton("🔍 Buscar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("🔄 Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnNueva = new ToolStripButton("➕ Nueva Sucursal");
        btnNueva.Click += async (_, _) =>
        {
            using var f = new FormSucursalEditar(null);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNueva);

        var btnEditar = new ToolStripButton("✏️ Editar");
        btnEditar.Click += async (_, _) => await EditarSeleccionadaAsync();
        toolbar.Items.Add(btnEditar);

        var btnEstado = new ToolStripButton("⚡ Activar / Desactivar");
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
        _grid.BackgroundColor = Color.White;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", Width = 45 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre Sucursal", DataPropertyName = "Nombre", FillWeight = 25 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Dirección", DataPropertyName = "Direccion", FillWeight = 25 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Teléfono", DataPropertyName = "Telefono", FillWeight = 13 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Responsable", DataPropertyName = "Responsable", FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Principal", DataPropertyName = "Principal", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", FillWeight = 10 });

        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarSeleccionadaAsync();
            }
        };

        Controls.Add(_grid);

        Shown += async (_, _) => await CargarAsync();
    }

    private async Task CargarAsync()
    {
        try
        {
            using var db = BaseDatos.Crear();
            var q = db.Sucursales.AsQueryable();

            var texto = _txtBuscar.Text.Trim();
            if (!string.IsNullOrWhiteSpace(texto))
            {
                q = q.Where(s => s.Nombre.Contains(texto) || s.Codigo.Contains(texto) || s.Responsable.Contains(texto));
            }

            var lista = await q.OrderByDescending(s => s.EsPrincipal).ThenBy(s => s.Nombre)
                .Select(s => new Fila
                {
                    Id = s.Id,
                    Codigo = s.Codigo,
                    Nombre = s.Nombre,
                    Direccion = s.Direccion,
                    Telefono = s.Telefono,
                    Responsable = s.Responsable,
                    Principal = s.EsPrincipal ? "SÍ" : "No",
                    Estado = s.Estado.ToString()
                })
                .ToListAsync();

            _grid.DataSource = lista;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cargar sucursales: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private int? ObtenerIdSeleccionado()
    {
        if (_grid.CurrentRow?.DataBoundItem is Fila f)
        {
            return f.Id;
        }
        return null;
    }

    private async Task EditarSeleccionadaAsync()
    {
        var id = ObtenerIdSeleccionado();
        if (!id.HasValue) return;

        using var f = new FormSucursalEditar(id.Value);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task CambiarEstadoAsync()
    {
        var id = ObtenerIdSeleccionado();
        if (!id.HasValue) return;

        using var db = BaseDatos.Crear();
        var s = await db.Sucursales.FindAsync(id.Value);
        if (s == null) return;

        if (s.EsPrincipal)
        {
            MessageBox.Show("No puede desactivar la sucursal principal del sistema.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        s.Estado = s.Estado == EstadoRegistro.Activo ? EstadoRegistro.Inactivo : EstadoRegistro.Activo;
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Sucursales", "Configuración", "Sucursal", s.Id, $"Cambió estado de sucursal '{s.Nombre}' a {s.Estado}.");
        await CargarAsync();
    }
}

public sealed class FormSucursalEditar : Form
{
    private readonly int? _sucursalId;
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtDireccion = new();
    private readonly TextBox _txtTelefono = new();
    private readonly TextBox _txtCorreo = new();
    private readonly TextBox _txtResponsable = new();
    private readonly CheckBox _chkEsPrincipal = new();
    private readonly Label _lblError = new();

    public FormSucursalEditar(int? sucursalId)
    {
        _sucursalId = sucursalId;
        Text = sucursalId.HasValue ? "Editar Sucursal" : "Nueva Sucursal";
        Width = 480;
        Height = 390;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 9.5F);

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            Padding = new Padding(16)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AgregarFila(string etiqueta, Control control)
        {
            var lbl = new Label { Text = etiqueta, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 0, 6) };
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 4, 0, 4);
            panel.Controls.Add(lbl);
            panel.Controls.Add(control);
        }

        AgregarFila("Código *:", _txtCodigo);
        AgregarFila("Nombre *:", _txtNombre);
        AgregarFila("Dirección:", _txtDireccion);
        AgregarFila("Teléfono:", _txtTelefono);
        AgregarFila("Correo:", _txtCorreo);
        AgregarFila("Responsable:", _txtResponsable);

        _chkEsPrincipal.Text = "Es Sucursal Principal";
        AgregarFila("Opciones:", _chkEsPrincipal);

        _lblError.ForeColor = Color.Firebrick;
        _lblError.AutoSize = true;
        _lblError.Dock = DockStyle.Bottom;
        Controls.Add(_lblError);

        var pnlBotones = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 45,
            Padding = new Padding(8)
        };
        var btnGuardar = new Button { Text = "Guardar", Size = new Size(100, 32), BackColor = Color.FromArgb(33, 150, 243), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = new Button { Text = "Cancelar", Size = new Size(90, 32), DialogResult = DialogResult.Cancel };
        pnlBotones.Controls.Add(btnCancelar);
        pnlBotones.Controls.Add(btnGuardar);

        Controls.Add(panel);
        Controls.Add(pnlBotones);

        Shown += async (_, _) =>
        {
            if (_sucursalId.HasValue)
            {
                await CargarDatosAsync();
            }
        };
    }

    private async Task CargarDatosAsync()
    {
        using var db = BaseDatos.Crear();
        var s = await db.Sucursales.FindAsync(_sucursalId!.Value);
        if (s == null) return;

        _txtCodigo.Text = s.Codigo;
        _txtNombre.Text = s.Nombre;
        _txtDireccion.Text = s.Direccion;
        _txtTelefono.Text = s.Telefono;
        _txtCorreo.Text = s.Correo;
        _txtResponsable.Text = s.Responsable;
        _chkEsPrincipal.Checked = s.EsPrincipal;
    }

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        var codigo = _txtCodigo.Text.Trim();
        var nombre = _txtNombre.Text.Trim();

        if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(nombre))
        {
            _lblError.Text = "Código y Nombre son obligatorios.";
            return;
        }

        using var db = BaseDatos.Crear();

        if (_chkEsPrincipal.Checked)
        {
            // Desmarcar las demás sucursales como principales
            var principales = await db.Sucursales.Where(s => s.EsPrincipal).ToListAsync();
            foreach (var p in principales)
            {
                p.EsPrincipal = false;
            }
        }

        if (!_sucursalId.HasValue)
        {
            if (await db.Sucursales.AnyAsync(s => s.Codigo == codigo))
            {
                _lblError.Text = "Ese código de sucursal ya existe.";
                return;
            }

            var nueva = new Sucursal
            {
                Codigo = codigo.ToUpper(),
                Nombre = nombre,
                Direccion = _txtDireccion.Text.Trim(),
                Telefono = _txtTelefono.Text.Trim(),
                Correo = _txtCorreo.Text.Trim(),
                Responsable = _txtResponsable.Text.Trim(),
                EsPrincipal = _chkEsPrincipal.Checked,
                Estado = EstadoRegistro.Activo
            };
            db.Sucursales.Add(nueva);
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Sucursales", "Configuración", "Sucursal", nueva.Id, $"Creó la sucursal '{nueva.Nombre}'.");
        }
        else
        {
            var existente = await db.Sucursales.FindAsync(_sucursalId.Value);
            if (existente == null) return;

            existente.Codigo = codigo.ToUpper();
            existente.Nombre = nombre;
            existente.Direccion = _txtDireccion.Text.Trim();
            existente.Telefono = _txtTelefono.Text.Trim();
            existente.Correo = _txtCorreo.Text.Trim();
            existente.Responsable = _txtResponsable.Text.Trim();
            existente.EsPrincipal = _chkEsPrincipal.Checked;

            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Sucursales", "Configuración", "Sucursal", existente.Id, $"Modificó la sucursal '{existente.Nombre}'.");
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
