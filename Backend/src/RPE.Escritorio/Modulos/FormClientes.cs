using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormClientes : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly DataGridView _grid = new();

    private sealed class FilaCliente
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string DuiNit { get; set; } = "";
        public string Telefono { get; set; } = "";
        public string Correo { get; set; } = "";
        public string TipoCliente { get; set; } = "";
        public int Ventas { get; set; }
        public decimal TotalCompras { get; set; }
        public bool Activo { get; set; }
    }

    public FormClientes()
    {
        Text = "Clientes";
        Width = 900;
        Height = 540;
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

        var btnNuevo = new ToolStripButton("Nuevo") { Enabled = Sesion.TienePermiso("clientes.gestionar") };
        btnNuevo.Click += (_, _) => AbrirEditor(null);
        toolbar.Items.Add(btnNuevo);

        var btnEditar = new ToolStripButton("Editar") { Enabled = Sesion.TienePermiso("clientes.gestionar") };
        btnEditar.Click += (_, _) => AbrirEditor(FilaSeleccionada()?.Id);
        toolbar.Items.Add(btnEditar);

        var btnEstado = new ToolStripButton("Activar / Desactivar") { Enabled = Sesion.TienePermiso("clientes.gestionar") };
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
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre", DataPropertyName = "Nombre", FillWeight = 22 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "DUI/NIT", DataPropertyName = "DuiNit", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Teléfono", DataPropertyName = "Telefono", FillWeight = 11 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Correo", DataPropertyName = "Correo", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", DataPropertyName = "TipoCliente", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ventas", DataPropertyName = "Ventas", FillWeight = 6 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total ($)", DataPropertyName = "TotalCompras", FillWeight = 9, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Activo", DataPropertyName = "Activo", FillWeight = 5 });

        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && Sesion.TienePermiso("clientes.gestionar"))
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
        var consulta = db.Clientes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(c => c.Nombre.Contains(busqueda) || c.DuiNit.Contains(busqueda) || c.Codigo.Contains(busqueda));
        }

        var filas = await consulta.OrderBy(c => c.Nombre)
            .Select(c => new FilaCliente
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Nombre = c.Nombre,
                DuiNit = c.DuiNit,
                Telefono = c.Telefono,
                Correo = c.Correo,
                TipoCliente = c.TipoCliente,
                Ventas = c.Ventas.Count,
                TotalCompras = c.Ventas.Where(v => v.Estado != EstadoDocumento.Anulada).Sum(v => v.Total),
                Activo = c.Estado == EstadoRegistro.Activo
            })
            .ToListAsync();

        _grid.DataSource = filas;

        foreach (DataGridViewRow fila in _grid.Rows)
        {
            if (fila.DataBoundItem is not FilaCliente f || f.Activo)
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
        using var formulario = new FormClienteEditar(id);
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
            MessageBox.Show(this, "Seleccione un cliente.", "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var nuevoActivo = !fila.Activo;
        if (MessageBox.Show(this, $"¿Desea {(nuevoActivo ? "activar" : "desactivar")} el cliente '{fila.Nombre}'?", "Clientes",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var cliente = await db.Clientes.FindAsync(fila.Id);
        if (cliente == null)
        {
            return;
        }

        cliente.Estado = nuevoActivo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await db.SaveChangesAsync();
        await CargarDatosAsync();
    }

    private FilaCliente? FilaSeleccionada()
        => _grid.CurrentRow?.DataBoundItem as FilaCliente;
}