using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;
using RPE.Web.Seguridad;

namespace RPE.Escritorio.Modulos;

public sealed class FormUsuarios : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly ComboBox _cmbRol = new();
    private readonly ComboBox _cmbEstado = new();
    private readonly DataGridView _grid = new();

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Usuario { get; set; } = "";
        public string NombreCompleto { get; set; } = "";
        public string Correo { get; set; } = "";
        public string Rol { get; set; } = "";
        public string Sucursal { get; set; } = "";
        public string Superadmin { get; set; } = "";
        public string Estado { get; set; } = "";
        public string UltimoAcceso { get; set; } = "";
    }

    public FormUsuarios()
    {
        Text = "Gestión de Usuarios del Sistema";
        Width = 1000;
        Height = 550;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 200;
        _txtBuscar.ToolTipText = "Buscar por usuario, nombre o correo...";
        toolbar.Items.Add(_txtBuscar);

        _cmbRol.Width = 150;
        _cmbRol.DropDownStyle = ComboBoxStyle.DropDownList;
        toolbar.Items.Add(new ToolStripLabel("Rol:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbRol));

        _cmbEstado.Width = 120;
        _cmbEstado.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbEstado.Items.AddRange(new object[] { "Todos los estados", "Activo", "Inactivo", "Bloqueado" });
        _cmbEstado.SelectedIndex = 0;
        toolbar.Items.Add(new ToolStripLabel("Estado:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbEstado));

        var btnBuscar = new ToolStripButton("🔍 Buscar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("🔄 Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnNuevo = new ToolStripButton("➕ Nuevo Usuario");
        btnNuevo.Click += async (_, _) =>
        {
            using var f = new FormUsuarioEditar(null);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        };
        toolbar.Items.Add(btnNuevo);

        var btnEditar = new ToolStripButton("✏️ Editar");
        btnEditar.Click += async (_, _) => await EditarSeleccionadoAsync();
        toolbar.Items.Add(btnEditar);

        var btnReset = new ToolStripButton("🔑 Resetear Clave");
        btnReset.Click += async (_, _) => await ResetearClaveAsync();
        toolbar.Items.Add(btnReset);

        var btnEstado = new ToolStripButton("⚡ Activar / Inactivar");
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

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Usuario", DataPropertyName = "Usuario", FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre Completo", DataPropertyName = "NombreCompleto", FillWeight = 25 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Correo Electrónico", DataPropertyName = "Correo", FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Rol Asignado", DataPropertyName = "Rol", FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sucursal", DataPropertyName = "Sucursal", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Superadmin", DataPropertyName = "Superadmin", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Último Acceso", DataPropertyName = "UltimoAcceso", FillWeight = 15 });

        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarSeleccionadoAsync();
            }
        };

        Controls.Add(_grid);

        Shown += async (_, _) =>
        {
            await CargarRolesComboAsync();
            await CargarAsync();
        };
    }

    private async Task CargarRolesComboAsync()
    {
        using var db = BaseDatos.Crear();
        var roles = await db.Roles.OrderBy(r => r.Nombre).ToListAsync();
        _cmbRol.Items.Clear();
        _cmbRol.Items.Add(new ElementoCombo(0, "Todos los roles"));
        foreach (var r in roles)
        {
            _cmbRol.Items.Add(new ElementoCombo(r.Id, r.Nombre));
        }
        _cmbRol.SelectedIndex = 0;
    }

    private async Task CargarAsync()
    {
        try
        {
            using var db = BaseDatos.Crear();
            var q = db.Usuarios
                .Include(u => u.Rol)
                .Include(u => u.Sucursal)
                .Where(u => u.EstadoRegistro == EstadoRegistro.Activo);

            var texto = _txtBuscar.Text.Trim();
            if (!string.IsNullOrWhiteSpace(texto))
            {
                q = q.Where(u => u.NombreUsuario.Contains(texto) ||
                                 u.Nombres.Contains(texto) ||
                                 u.Apellidos.Contains(texto) ||
                                 u.Correo.Contains(texto));
            }

            if (_cmbRol.SelectedItem is ElementoCombo rol && rol.Id > 0)
            {
                q = q.Where(u => u.RolId == rol.Id);
            }

            var estadoSel = _cmbEstado.SelectedItem?.ToString();
            if (estadoSel == "Activo")
            {
                q = q.Where(u => u.Estado == EstadoUsuario.Activo);
            }
            else if (estadoSel == "Inactivo")
            {
                q = q.Where(u => u.Estado == EstadoUsuario.Inactivo);
            }
            else if (estadoSel == "Bloqueado")
            {
                q = q.Where(u => u.Estado == EstadoUsuario.Bloqueado);
            }

            var lista = await q.OrderBy(u => u.NombreUsuario)
                .Select(u => new Fila
                {
                    Id = u.Id,
                    Usuario = u.NombreUsuario,
                    NombreCompleto = $"{u.Nombres} {u.Apellidos}",
                    Correo = u.Correo,
                    Rol = u.Rol != null ? u.Rol.Nombre : "(Sin Rol)",
                    Sucursal = u.Sucursal != null ? u.Sucursal.Nombre : "(Todas)",
                    Superadmin = u.EsSuperadministrador ? "SÍ" : "No",
                    Estado = u.Estado.ToString(),
                    UltimoAcceso = u.UltimoAcceso.HasValue ? u.UltimoAcceso.Value.ToString("dd/MM/yyyy HH:mm") : "Nunca"
                })
                .ToListAsync();

            _grid.DataSource = lista;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cargar usuarios: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

    private async Task EditarSeleccionadoAsync()
    {
        var id = ObtenerIdSeleccionado();
        if (!id.HasValue) return;

        using var f = new FormUsuarioEditar(id.Value);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task ResetearClaveAsync()
    {
        var id = ObtenerIdSeleccionado();
        if (!id.HasValue) return;

        using var prompt = new Form
        {
            Text = "Resetear Contraseña",
            Width = 380,
            Height = 180,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        var lbl = new Label { Text = "Nueva contraseña temporal:", Location = new Point(20, 15), AutoSize = true };
        var txt = new TextBox { Location = new Point(20, 40), Width = 320, UseSystemPasswordChar = true };
        var btnOk = new Button { Text = "Guardar", DialogResult = DialogResult.OK, Location = new Point(170, 85), Width = 80 };
        var btnCancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Location = new Point(260, 85), Width = 80 };
        prompt.Controls.AddRange(new Control[] { lbl, txt, btnOk, btnCancel });
        prompt.AcceptButton = btnOk;
        prompt.CancelButton = btnCancel;

        if (prompt.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(txt.Text))
        {
            using var db = BaseDatos.Crear();
            var u = await db.Usuarios.FindAsync(id.Value);
            if (u != null)
            {
                var (hash, salt) = HashContrasena.Cifrar(txt.Text);
                u.HashContrasena = hash;
                u.SaltContrasena = salt;
                u.DebeCambiarContrasena = true;
                u.IntentosFallidos = 0;
                u.BloqueoHasta = null;
                await db.SaveChangesAsync();
                await Auditor.RegistrarAsync("Usuarios", "Seguridad", "Usuario", u.Id, $"Reseteó contraseña del usuario '{u.NombreUsuario}'.");
                MessageBox.Show("Contraseña actualizada con éxito. Se requerirá cambio en el siguiente inicio.", "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }

    private async Task CambiarEstadoAsync()
    {
        var id = ObtenerIdSeleccionado();
        if (!id.HasValue) return;

        using var db = BaseDatos.Crear();
        var u = await db.Usuarios.FindAsync(id.Value);
        if (u == null) return;

        if (u.Id == Sesion.UsuarioId)
        {
            MessageBox.Show("No puede cambiar el estado de su propia cuenta.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        u.Estado = u.Estado == EstadoUsuario.Activo ? EstadoUsuario.Inactivo : EstadoUsuario.Activo;
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Usuarios", "Seguridad", "Usuario", u.Id, $"Cambió estado del usuario '{u.NombreUsuario}' a {u.Estado}.");
        await CargarAsync();
    }
}

public sealed class FormUsuarioEditar : Form
{
    private readonly int? _usuarioId;
    private readonly TextBox _txtNombres = new();
    private readonly TextBox _txtApellidos = new();
    private readonly TextBox _txtUsuario = new();
    private readonly TextBox _txtCorreo = new();
    private readonly TextBox _txtContrasena = new();
    private readonly ComboBox _cmbRol = new();
    private readonly ComboBox _cmbSucursal = new();
    private readonly ComboBox _cmbEstado = new();
    private readonly CheckBox _chkSuperadmin = new();
    private readonly CheckBox _chkDebeCambiar = new();
    private readonly Label _lblError = new();

    public FormUsuarioEditar(int? usuarioId)
    {
        _usuarioId = usuarioId;
        Text = usuarioId.HasValue ? "Editar Usuario" : "Nuevo Usuario";
        Width = 520;
        Height = 490;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 9.5F);

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 10,
            Padding = new Padding(16)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AgregarFila(string etiqueta, Control control)
        {
            var lbl = new Label { Text = etiqueta, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 0, 6) };
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 4, 0, 4);
            panel.Controls.Add(lbl);
            panel.Controls.Add(control);
        }

        AgregarFila("Nombres *:", _txtNombres);
        AgregarFila("Apellidos *:", _txtApellidos);
        AgregarFila("Nombre de Usuario *:", _txtUsuario);
        AgregarFila("Correo Electrónico *:", _txtCorreo);

        if (!_usuarioId.HasValue)
        {
            _txtContrasena.UseSystemPasswordChar = true;
            AgregarFila("Contraseña Inicial *:", _txtContrasena);
        }

        _cmbRol.DropDownStyle = ComboBoxStyle.DropDownList;
        AgregarFila("Rol Asignado:", _cmbRol);

        _cmbSucursal.DropDownStyle = ComboBoxStyle.DropDownList;
        AgregarFila("Sucursal Asignada:", _cmbSucursal);

        _cmbEstado.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbEstado.Items.AddRange(new object[] { EstadoUsuario.Activo, EstadoUsuario.Inactivo, EstadoUsuario.Bloqueado });
        _cmbEstado.SelectedIndex = 0;
        AgregarFila("Estado:", _cmbEstado);

        _chkSuperadmin.Text = "Es Superadministrador (Acceso total)";
        AgregarFila("Permisos Especiales:", _chkSuperadmin);

        _chkDebeCambiar.Text = "Debe cambiar contraseña al iniciar";
        _chkDebeCambiar.Checked = true;
        AgregarFila("Seguridad:", _chkDebeCambiar);

        _lblError.ForeColor = Color.Firebrick;
        _lblError.AutoSize = true;
        _lblError.Dock = DockStyle.Bottom;
        Controls.Add(_lblError);

        var pnlBotones = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 45,
            Padding = new Padding(10)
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
            await CargarCombosAsync();
            if (_usuarioId.HasValue)
            {
                await CargarDatosUsuarioAsync();
            }
        };
    }

    private async Task CargarCombosAsync()
    {
        using var db = BaseDatos.Crear();
        var roles = await db.Roles.OrderBy(r => r.Nombre).ToListAsync();
        _cmbRol.Items.Clear();
        _cmbRol.Items.Add(new ElementoCombo(0, "(Ninguno)"));
        foreach (var r in roles)
        {
            _cmbRol.Items.Add(new ElementoCombo(r.Id, r.Nombre));
        }
        _cmbRol.SelectedIndex = 0;

        var sucursales = await db.Sucursales.OrderBy(s => s.Nombre).ToListAsync();
        _cmbSucursal.Items.Clear();
        _cmbSucursal.Items.Add(new ElementoCombo(0, "(Todas las sucursales)"));
        foreach (var s in sucursales)
        {
            _cmbSucursal.Items.Add(new ElementoCombo(s.Id, s.Nombre));
        }
        _cmbSucursal.SelectedIndex = 0;
    }

    private async Task CargarDatosUsuarioAsync()
    {
        using var db = BaseDatos.Crear();
        var u = await db.Usuarios.FindAsync(_usuarioId!.Value);
        if (u == null) return;

        _txtNombres.Text = u.Nombres;
        _txtApellidos.Text = u.Apellidos;
        _txtUsuario.Text = u.NombreUsuario;
        _txtUsuario.Enabled = false; // No cambiar nombre de usuario
        _txtCorreo.Text = u.Correo;
        _cmbEstado.SelectedItem = u.Estado;
        _chkSuperadmin.Checked = u.EsSuperadministrador;
        _chkDebeCambiar.Checked = u.DebeCambiarContrasena;

        if (u.RolId.HasValue)
        {
            foreach (ElementoCombo item in _cmbRol.Items)
            {
                if (item.Id == u.RolId.Value)
                {
                    _cmbRol.SelectedItem = item;
                    break;
                }
            }
        }

        if (u.SucursalId.HasValue)
        {
            foreach (ElementoCombo item in _cmbSucursal.Items)
            {
                if (item.Id == u.SucursalId.Value)
                {
                    _cmbSucursal.SelectedItem = item;
                    break;
                }
            }
        }
    }

    private async Task GuardarAsync()
    {
        _lblError.Text = "";
        var nombres = _txtNombres.Text.Trim();
        var apellidos = _txtApellidos.Text.Trim();
        var usuario = _txtUsuario.Text.Trim();
        var correo = _txtCorreo.Text.Trim();

        if (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(apellidos) ||
            string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(correo))
        {
            _lblError.Text = "Por favor complete todos los campos obligatorios (*).";
            return;
        }

        using var db = BaseDatos.Crear();

        if (!_usuarioId.HasValue)
        {
            var pass = _txtContrasena.Text.Trim();
            if (string.IsNullOrWhiteSpace(pass) || pass.Length < 4)
            {
                _lblError.Text = "Ingrese una contraseña de al menos 4 caracteres.";
                return;
            }

            if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == usuario))
            {
                _lblError.Text = "Ese nombre de usuario ya existe.";
                return;
            }

            var (hash, salt) = HashContrasena.Cifrar(pass);
            var nuevo = new Usuario
            {
                Nombres = nombres,
                Apellidos = apellidos,
                NombreUsuario = usuario,
                Correo = correo,
                HashContrasena = hash,
                SaltContrasena = salt,
                RolId = _cmbRol.SelectedItem is ElementoCombo r && r.Id > 0 ? r.Id : null,
                SucursalId = _cmbSucursal.SelectedItem is ElementoCombo s && s.Id > 0 ? s.Id : null,
                Estado = _cmbEstado.SelectedItem is EstadoUsuario eu ? eu : EstadoUsuario.Activo,
                EsSuperadministrador = _chkSuperadmin.Checked,
                DebeCambiarContrasena = _chkDebeCambiar.Checked,
                FechaCreacion = DateTime.Now,
                EstadoRegistro = EstadoRegistro.Activo
            };

            db.Usuarios.Add(nuevo);
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Usuarios", "Seguridad", "Usuario", nuevo.Id, $"Creó al usuario '{nuevo.NombreUsuario}'.");
        }
        else
        {
            var existente = await db.Usuarios.FindAsync(_usuarioId.Value);
            if (existente == null) return;

            existente.Nombres = nombres;
            existente.Apellidos = apellidos;
            existente.Correo = correo;
            existente.RolId = _cmbRol.SelectedItem is ElementoCombo r && r.Id > 0 ? r.Id : null;
            existente.SucursalId = _cmbSucursal.SelectedItem is ElementoCombo s && s.Id > 0 ? s.Id : null;
            existente.Estado = _cmbEstado.SelectedItem is EstadoUsuario eu ? eu : EstadoUsuario.Activo;
            existente.EsSuperadministrador = _chkSuperadmin.Checked;
            existente.DebeCambiarContrasena = _chkDebeCambiar.Checked;

            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Usuarios", "Seguridad", "Usuario", existente.Id, $"Modificó al usuario '{existente.NombreUsuario}'.");
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
