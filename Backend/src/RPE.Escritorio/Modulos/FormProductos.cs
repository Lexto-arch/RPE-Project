using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormProductos : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly ToolStripComboBox _cmbCategoria = new();
    private readonly ToolStripComboBox _cmbMarca = new();
    private readonly DataGridView _grid = new();
    private readonly ToolStripButton _btnNuevo = new();
    private readonly ToolStripButton _btnEditar = new();
    private readonly ToolStripButton _btnEstado = new();

    private sealed class FilaProducto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Categoria { get; set; } = "";
        public string? Marca { get; set; }
        public string Unidad { get; set; } = "";
        public decimal PrecioCompra { get; set; }
        public decimal PrecioVenta { get; set; }
        public decimal Existencia { get; set; }
        public decimal StockMinimo { get; set; }
        public bool Activo { get; set; }
    }

    public FormProductos()
    {
        Text = "Productos";
        Width = 980;
        Height = 600;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 240;
        toolbar.Items.Add(_txtBuscar);

        _cmbCategoria.Width = 180;
        toolbar.Items.Add(new ToolStripLabel("Categoría:"));
        toolbar.Items.Add(_cmbCategoria);

        _cmbMarca.Width = 180;
        toolbar.Items.Add(new ToolStripLabel("Marca:"));
        toolbar.Items.Add(_cmbMarca);

        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += (_, _) => CargarDatosAsync().Wait();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += (_, _) => CargarDatosAsync().Wait();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        _btnNuevo.Text = "Nuevo";
        _btnNuevo.Enabled = Sesion.TienePermiso("productos.editar");
        _btnNuevo.Click += async (_, _) => await NuevoAsync();
        toolbar.Items.Add(_btnNuevo);

        _btnEditar.Text = "Editar";
        _btnEditar.Enabled = Sesion.TienePermiso("productos.editar");
        _btnEditar.Click += async (_, _) => await EditarAsync();
        toolbar.Items.Add(_btnEditar);

        _btnEstado.Text = "Activar / Desactivar";
        _btnEstado.Enabled = Sesion.TienePermiso("productos.editar");
        _btnEstado.Click += async (_, _) => await CambiarEstadoAsync();
        toolbar.Items.Add(_btnEstado);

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
        _grid.BackgroundColor = Color.White;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", Width = 40, FillWeight = 4 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre", DataPropertyName = "Nombre", FillWeight = 30 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Categoría", DataPropertyName = "Categoria", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Marca", DataPropertyName = "Marca", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unidad", DataPropertyName = "Unidad", FillWeight = 7 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "P. Compra", DataPropertyName = "PrecioCompra", FillWeight = 9, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "P. Venta", DataPropertyName = "PrecioVenta", FillWeight = 9, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Existencia", DataPropertyName = "Existencia", FillWeight = 9, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Stock Mín.", DataPropertyName = "StockMinimo", FillWeight = 9, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Activo", DataPropertyName = "Activo", FillWeight = 6 });

        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && Sesion.TienePermiso("productos.editar"))
            {
                await EditarAsync();
            }
        };

        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CargarFiltrosAsync();
        await CargarDatosAsync();
    }

    private async Task CargarFiltrosAsync()
    {
        using var db = BaseDatos.Crear();
        var categorias = await db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        var marcas = await db.Marcas.Where(m => m.Estado == EstadoRegistro.Activo).OrderBy(m => m.Nombre).ToListAsync();

        _cmbCategoria.Items.Clear();
        _cmbCategoria.Items.Add("(todas)");
        _cmbCategoria.Items.AddRange(categorias.Select(c => new ElementoCombo(c.Id, c.Nombre)).ToArray());
        _cmbCategoria.SelectedIndex = 0;

        _cmbMarca.Items.Clear();
        _cmbMarca.Items.Add("(todas)");
        _cmbMarca.Items.AddRange(marcas.Select(m => new ElementoCombo(m.Id, m.Nombre)).ToArray());
        _cmbMarca.SelectedIndex = 0;
    }

    private async Task CargarDatosAsync()
    {
        using var db = BaseDatos.Crear();
        var consulta = db.Productos.Include(p => p.Categoria).Include(p => p.Marca).Include(p => p.UnidadMedida).AsNoTracking();

        var busqueda = _txtBuscar.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(p => p.Codigo.Contains(busqueda) || p.Nombre.Contains(busqueda) || p.CodigoBarras.Contains(busqueda));
        }

        var categoria = CategoriaSeleccionada();
        if (categoria.HasValue)
        {
            consulta = consulta.Where(p => p.CategoriaId == categoria.Value);
        }

        var marca = MarcaSeleccionada();
        if (marca.HasValue)
        {
            consulta = consulta.Where(p => p.MarcaId == marca.Value);
        }

        var productos = await consulta.OrderBy(p => p.Nombre).ToListAsync();
        var filas = productos
            .Select(p => new FilaProducto
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Nombre = p.Nombre,
                Categoria = p.Categoria.Nombre,
                Marca = p.Marca?.Nombre,
                Unidad = p.UnidadMedida.Simbolo,
                PrecioCompra = p.PrecioCompra,
                PrecioVenta = p.PrecioVenta,
                Existencia = p.Existencia,
                StockMinimo = p.StockMinimo,
                Activo = p.Estado == EstadoRegistro.Activo
            })
            .ToList();

        _grid.DataSource = filas;

        foreach (DataGridViewRow fila in _grid.Rows)
        {
            if (fila.DataBoundItem is not FilaProducto f || f.Activo)
            {
                continue;
            }

            foreach (DataGridViewCell celda in fila.Cells)
            {
                celda.Style.ForeColor = Color.Gray;
            }
        }
    }

    private async Task NuevoAsync()
    {
        using var formulario = new FormProductoEditar(null);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await CargarDatosAsync();
        }
    }

    private async Task EditarAsync()
    {
        var fila = FilaSeleccionada();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione un producto.", "Productos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var formulario = new FormProductoEditar(fila.Id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await CargarDatosAsync();
        }
    }

    private async Task CambiarEstadoAsync()
    {
        var fila = FilaSeleccionada();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione un producto.", "Productos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var nuevoActivo = !fila.Activo;
        var accion = nuevoActivo ? "activar" : "desactivar";
        if (MessageBox.Show(this, $"¿Desea {accion} el producto '{fila.Nombre}'?", "Productos",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var producto = await db.Productos.FindAsync(fila.Id);
        if (producto == null)
        {
            return;
        }

        producto.Estado = nuevoActivo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
        await db.SaveChangesAsync();
        await CargarDatosAsync();
    }

    private FilaProducto? FilaSeleccionada()
    {
        if (_grid.CurrentRow?.DataBoundItem is FilaProducto fila)
        {
            return fila;
        }

        return null;
    }

    private int? CategoriaSeleccionada()
        => (_cmbCategoria.SelectedItem as ElementoCombo)?.Id;

    private int? MarcaSeleccionada()
        => (_cmbMarca.SelectedItem as ElementoCombo)?.Id;
}