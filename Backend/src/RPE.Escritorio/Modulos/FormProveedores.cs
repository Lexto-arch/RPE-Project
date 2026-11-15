using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormProveedores : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly DataGridView _grid = new();

    private sealed class FilaProveedor
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Empresa { get; set; } = "";
        public string Contacto { get; set; } = "";
        public string NIT { get; set; } = "";
        public string Telefono { get; set; } = "";
        public string Correo { get; set; } = "";
        public int Productos { get; set; }
        public bool Activo { get; set; }
    }

    public FormProveedores()
    {
        Text = "Proveedores";
        Width = 850;
        Height = 500;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 220;
        toolbar.Items.Add(_txtBuscar);

        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += (_, _) => CargarDatosAsync().Wait();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += (_, _) => CargarDatosAsync().Wait();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnNuevo = new ToolStripButton("Nuevo") { Enabled = Sesion.TienePermiso("productos.editar") };
        btnNuevo.Click += (_, _) => AbrirEditor(null);
        toolbar.Items.Add(btnNuevo);

        var btnEditar = new ToolStripButton("Editar") { Enabled = Sesion.TienePermiso("productos.editar") };
        btnEditar.Click += (_, _) => AbrirEditor(FilaSeleccionada()?.Id);
        toolbar.Items.Add(btnEditar);

        var btnEstado = new ToolStripButton("Activar / Desactivar") { Enabled = Sesion.TienePermiso("productos.editar") };
        btnEstado.Click += async (_, _) => await CambiarEstadoAsync();
        toolbar.Items.Add(btnEstado);

        Controls.Add(toolbar);
        toolbar.Dock = DockStyle.Top;

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", Width = 40, FillWeight = 4 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empresa", DataPropertyName = "Empresa", FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Contacto", DataPropertyName = "Contacto", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "NIT", DataPropertyName = "NIT", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Teléfono", DataPropertyName = "Telefono", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Correo", DataPropertyName = "Correo", FillWeight = 16 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Productos", DataPropertyName = "Productos", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Activo", DataPropertyName = "Activo", FillWeight = 5 });

        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && Sesion.TienePermiso("productos.editar"))
            {
                AbrirEditor(FilaSeleccionada()?.Id);
            }
        };

        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CargarDatosAsync();
    }

    private async Task CargarDatosAsync()
    {
        using var db = BaseDatos.Crear();
        var busqueda = _txtBuscar.Text?.Trim();
        var consulta = db.Proveedores.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(p => p.Empresa.Contains(busqueda) || p.NIT.Contains(busqueda) || p.Contacto.Contains(busqueda));
        }

        var filas = await consulta.OrderBy(p => p.Empresa)
            .Select(p => new FilaProveedor
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Empresa = p.Empresa,
                Contacto = p.Contacto,
                NIT = p.NIT,
                Telefono = p.Telefono,
                Correo = p.Correo,
                Productos = p.Productos.Count,
                Activo = p.Estado == EstadoRegistro.Activo
            })
            .ToListAsync();

        _grid.DataSource = filas;

        foreach (DataGridViewRow fila in _grid.Rows)
        {
            if (fila.DataBoundItem is not FilaProveedor f || f.Activo)
            {
                continue;
            }

            foreach (DataGridViewCell celda in fila.Cells)
            {
                celda.Style.ForeColor = Color.Gray;
            }
        }
    }

    private void AbrirEditor(int? id)
    {
        using var formulario = new FormProveedorEditar(id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            CargarDatosAsync().Wait();
        }
    }

    private async Task CambiarEstadoAsync()
    {
        var fila = FilaSeleccionada();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione un proveedor.", "Proveedores", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var nuevoActivo = !fila.Activo;
        if (MessageBox.Show(this, $"¿Desea {(nuevoActivo ? "activar" : "desactivar")} el proveedor '{fila.Empresa}'?", "Proveedores",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var proveedor = await db.Proveedores.FindAsync(fila.Id);
        if (proveedor == null)
        {
            return;
        }

        proveedor.Estado = nuevoActivo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await db.SaveChangesAsync();
        await CargarDatosAsync();
    }

    private FilaProveedor? FilaSeleccionada()
        => _grid.CurrentRow?.DataBoundItem as FilaProveedor;
}