using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormRolesPermisos : Form
{
    private readonly ListBox _lstRoles = new();
    private readonly TreeView _treePermisos = new();
    private readonly TextBox _txtNombreRol = new();
    private readonly TextBox _txtDescripcionRol = new();
    private readonly Button _btnNuevoRol = new();
    private readonly Button _btnGuardarRol = new();
    private readonly Button _btnEliminarRol = new();
    private readonly Label _lblEstado = new();
    private int? _rolSeleccionadoId;

    public FormRolesPermisos()
    {
        Text = "Roles y Permisos Granulares del Sistema";
        Width = 980;
        Height = 600;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 320,
            Padding = new Padding(8)
        };

        // Panel Izquierdo: Lista de Roles
        var pnlIzq = new Panel { Dock = DockStyle.Fill };
        var lblRoles = new Label { Text = "Roles del Sistema:", Font = new Font("Segoe UI", 10F, FontStyle.Bold), Dock = DockStyle.Top, Height = 26 };
        _lstRoles.Dock = DockStyle.Fill;
        _lstRoles.DisplayMember = "Nombre";
        _lstRoles.SelectedIndexChanged += async (_, _) => await AlSeleccionarRolAsync();

        var pnlBotonesIzq = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(4) };
        _btnNuevoRol.Text = "➕ Nuevo Rol";
        _btnNuevoRol.Size = new Size(110, 30);
        _btnNuevoRol.Click += (_, _) => PrepararNuevoRol();

        _btnEliminarRol.Text = "🗑️ Desactivar";
        _btnEliminarRol.Size = new Size(100, 30);
        _btnEliminarRol.Click += async (_, _) => await DesactivarRolAsync();

        pnlBotonesIzq.Controls.Add(_btnNuevoRol);
        pnlBotonesIzq.Controls.Add(_btnEliminarRol);

        pnlIzq.Controls.Add(_lstRoles);
        pnlIzq.Controls.Add(lblRoles);
        pnlIzq.Controls.Add(pnlBotonesIzq);
        split.Panel1.Controls.Add(pnlIzq);

        // Panel Derecho: Detalles del Rol y Árbol de Permisos
        var pnlDer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

        var pnlDetallesRol = new TableLayoutPanel { Dock = DockStyle.Top, Height = 80, ColumnCount = 2, RowCount = 2 };
        pnlDetallesRol.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        pnlDetallesRol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pnlDetallesRol.Controls.Add(new Label { Text = "Nombre Rol:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
        _txtNombreRol.Dock = DockStyle.Fill;
        pnlDetallesRol.Controls.Add(_txtNombreRol, 1, 0);

        pnlDetallesRol.Controls.Add(new Label { Text = "Descripción:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
        _txtDescripcionRol.Dock = DockStyle.Fill;
        pnlDetallesRol.Controls.Add(_txtDescripcionRol, 1, 1);

        var lblArbol = new Label { Text = "Matriz de Permisos Granulares (Marque los permisos que aplican):", Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Dock = DockStyle.Top, Height = 28 };

        _treePermisos.Dock = DockStyle.Fill;
        _treePermisos.CheckBoxes = true;
        _treePermisos.AfterCheck += TreePermisos_AfterCheck;

        var pnlBotonesDer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(4) };
        _btnGuardarRol.Text = "💾 Guardar Rol y Permisos";
        _btnGuardarRol.Size = new Size(190, 32);
        _btnGuardarRol.BackColor = Color.FromArgb(33, 150, 243);
        _btnGuardarRol.ForeColor = Color.White;
        _btnGuardarRol.FlatStyle = FlatStyle.Flat;
        _btnGuardarRol.Click += async (_, _) => await GuardarRolYPermisosAsync();

        _lblEstado.ForeColor = Color.DarkGreen;
        _lblEstado.AutoSize = true;
        _lblEstado.Anchor = AnchorStyles.Left;

        pnlBotonesDer.Controls.Add(_btnGuardarRol);
        pnlBotonesDer.Controls.Add(_lblEstado);

        pnlDer.Controls.Add(_treePermisos);
        pnlDer.Controls.Add(lblArbol);
        pnlDer.Controls.Add(pnlDetallesRol);
        pnlDer.Controls.Add(pnlBotonesDer);
        split.Panel2.Controls.Add(pnlDer);

        Controls.Add(split);

        Shown += async (_, _) =>
        {
            await CargarArbolPermisosAsync();
            await CargarRolesAsync();
        };
    }

    private void TreePermisos_AfterCheck(object? sender, TreeViewEventArgs e)
    {
        if (e.Action != TreeViewAction.Unknown)
        {
            // Propagar a los nodos hijos (si es módulo)
            foreach (TreeNode hijo in e.Node!.Nodes)
            {
                hijo.Checked = e.Node.Checked;
            }
        }
    }

    private async Task CargarArbolPermisosAsync()
    {
        _treePermisos.Nodes.Clear();
        using var db = BaseDatos.Crear();
        var permisos = await db.Permisos.OrderBy(p => p.Modulo).ThenBy(p => p.Nombre).ToListAsync();

        var agrupados = permisos.GroupBy(p => p.Modulo);
        foreach (var grupo in agrupados)
        {
            var nodoModulo = new TreeNode($"Módulo: {grupo.Key}")
            {
                Tag = null,
                NodeFont = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };

            foreach (var p in grupo)
            {
                var nodoPermiso = new TreeNode($"{p.Nombre} ({p.Clave})")
                {
                    Tag = p.Id,
                    ToolTipText = p.Descripcion
                };
                nodoModulo.Nodes.Add(nodoPermiso);
            }

            _treePermisos.Nodes.Add(nodoModulo);
        }

        _treePermisos.ExpandAll();
    }

    private async Task CargarRolesAsync()
    {
        using var db = BaseDatos.Crear();
        var roles = await db.Roles.OrderBy(r => r.Nombre).ToListAsync();
        _lstRoles.Items.Clear();
        foreach (var r in roles)
        {
            _lstRoles.Items.Add(r);
        }

        if (_lstRoles.Items.Count > 0)
        {
            _lstRoles.SelectedIndex = 0;
        }
    }

    private async Task AlSeleccionarRolAsync()
    {
        if (_lstRoles.SelectedItem is not Rol rol)
        {
            return;
        }

        _rolSeleccionadoId = rol.Id;
        _txtNombreRol.Text = rol.Nombre;
        _txtDescripcionRol.Text = rol.Descripcion;
        _lblEstado.Text = "";

        using var db = BaseDatos.Crear();
        var permisosRol = await db.RolesPermisos
            .Where(rp => rp.RolId == rol.Id)
            .Select(rp => rp.PermisoId)
            .ToListAsync();

        var set = new HashSet<int>(permisosRol);

        foreach (TreeNode moduloNode in _treePermisos.Nodes)
        {
            var todosHijosMarcados = true;
            foreach (TreeNode hijo in moduloNode.Nodes)
            {
                if (hijo.Tag is int permisoId)
                {
                    hijo.Checked = set.Contains(permisoId);
                    if (!hijo.Checked) todosHijosMarcados = false;
                }
            }
            moduloNode.Checked = moduloNode.Nodes.Count > 0 && todosHijosMarcados;
        }
    }

    private void PrepararNuevoRol()
    {
        _rolSeleccionadoId = null;
        _txtNombreRol.Text = "";
        _txtDescripcionRol.Text = "";
        _txtNombreRol.Focus();
        _lblEstado.Text = "Creando nuevo rol. Ingrese nombre y seleccione permisos.";

        foreach (TreeNode moduloNode in _treePermisos.Nodes)
        {
            moduloNode.Checked = false;
            foreach (TreeNode hijo in moduloNode.Nodes)
            {
                hijo.Checked = false;
            }
        }
    }

    private async Task GuardarRolYPermisosAsync()
    {
        var nombre = _txtNombreRol.Text.Trim();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            MessageBox.Show("Ingrese un nombre para el rol.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var db = BaseDatos.Crear();
        Rol rol;

        if (_rolSeleccionadoId.HasValue)
        {
            rol = await db.Roles.FindAsync(_rolSeleccionadoId.Value) ?? new Rol();
            rol.Nombre = nombre;
            rol.Descripcion = _txtDescripcionRol.Text.Trim();

            // Limpiar permisos existentes del rol
            var actuales = await db.RolesPermisos.Where(rp => rp.RolId == rol.Id).ToListAsync();
            db.RolesPermisos.RemoveRange(actuales);
        }
        else
        {
            rol = new Rol
            {
                Nombre = nombre,
                Descripcion = _txtDescripcionRol.Text.Trim(),
                Estado = EstadoRegistro.Activo
            };
            db.Roles.Add(rol);
            await db.SaveChangesAsync();
            _rolSeleccionadoId = rol.Id;
        }

        // Agregar permisos marcados
        var nuevosPermisos = new List<RolPermiso>();
        foreach (TreeNode moduloNode in _treePermisos.Nodes)
        {
            foreach (TreeNode hijo in moduloNode.Nodes)
            {
                if (hijo.Checked && hijo.Tag is int permisoId)
                {
                    nuevosPermisos.Add(new RolPermiso { RolId = rol.Id, PermisoId = permisoId });
                }
            }
        }

        db.RolesPermisos.AddRange(nuevosPermisos);
        await db.SaveChangesAsync();

        await Auditor.RegistrarAsync("Roles", "Seguridad", "Rol", rol.Id, $"Guardó permisos para el rol '{rol.Nombre}' ({nuevosPermisos.Count} asignados).");

        _lblEstado.Text = "✅ ¡Rol y permisos guardados con éxito!";
        await CargarRolesAsync();
    }

    private async Task DesactivarRolAsync()
    {
        if (_rolSeleccionadoId == null || _lstRoles.SelectedItem is not Rol rol)
        {
            return;
        }

        if (rol.Nombre.Equals("Superadministrador", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("No se puede desactivar el rol Superadministrador.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (MessageBox.Show($"¿Desea desactivar el rol '{rol.Nombre}'?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            using var db = BaseDatos.Crear();
            var r = await db.Roles.FindAsync(rol.Id);
            if (r != null)
            {
                r.Estado = r.Estado == EstadoRegistro.Activo ? EstadoRegistro.Inactivo : EstadoRegistro.Activo;
                await db.SaveChangesAsync();
                await Auditor.RegistrarAsync("Roles", "Seguridad", "Rol", r.Id, $"Cambió estado del rol '{r.Nombre}' a {r.Estado}.");
                await CargarRolesAsync();
            }
        }
    }
}
