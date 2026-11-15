using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormInventario : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly ToolStripComboBox _cmbCategoria = new();
    private readonly DataGridView _grid = new();
    private readonly Label _lblValor = new();
    private readonly Label _lblUnidades = new();
    private readonly Label _lblBajos = new();

    private sealed class FilaExistencia
    {
        public int ProductoId { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Categoria { get; set; } = "";
        public string Unidad { get; set; } = "";
        public decimal Existencia { get; set; }
        public decimal StockMinimo { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal Valor => Existencia * CostoUnitario;
    }

    public FormInventario()
    {
        Text = "Existencias";
        Width = 860;
        Height = 520;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 220;
        toolbar.Items.Add(_txtBuscar);

        _cmbCategoria.Width = 180;
        toolbar.Items.Add(new ToolStripLabel("Categoría:"));
        toolbar.Items.Add(_cmbCategoria);

        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += (_, _) => CargarDatosAsync().Wait();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += (_, _) => CargarDatosAsync().Wait();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnAjustar = new ToolStripButton("Ajustar stock") { Enabled = Sesion.TienePermiso("inventario.ajustar") };
        btnAjustar.Click += (_, _) =>
        {
            using var f = new FormAjusteStock();
            f.ShowDialog(this);
            CargarDatosAsync().Wait();
        };
        toolbar.Items.Add(btnAjustar);

        var btnVerMovimientos = new ToolStripButton("Ver movimientos");
        btnVerMovimientos.Click += (_, _) =>
        {
            using var f = new FormMovimientos();
            f.ShowDialog(this);
        };
        toolbar.Items.Add(btnVerMovimientos);

        Controls.Add(toolbar);
        toolbar.Dock = DockStyle.Top;

        var panelResumen = new Panel { Dock = DockStyle.Bottom, Height = 40 };
        var flujo = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 8, 10, 0) };
        _lblValor.Text = "Valor del inventario: $0.00";
        _lblUnidades.Text = "Unidades: 0";
        _lblBajos.Text = "Productos por reponer: 0";
        flujo.Controls.Add(_lblValor);
        flujo.Controls.Add(_lblUnidades);
        flujo.Controls.Add(_lblBajos);
        panelResumen.Controls.Add(flujo);
        Controls.Add(panelResumen);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "ProductoId", Width = 40, FillWeight = 4 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre", DataPropertyName = "Nombre", FillWeight = 32 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Categoría", DataPropertyName = "Categoria", FillWeight = 18 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unidad", DataPropertyName = "Unidad", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Existencia", DataPropertyName = "Existencia", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Stock mín.", DataPropertyName = "StockMinimo", FillWeight = 9, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Costo", DataPropertyName = "CostoUnitario", FillWeight = 9, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Valor ($)", DataPropertyName = "Valor", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });

        _grid.RowPrePaint += (_, e) =>
        {
            if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not FilaExistencia f)
            {
                return;
            }

            if (f.Existencia <= f.StockMinimo)
            {
                _grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 249, 196);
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
        _cmbCategoria.Items.Clear();
        _cmbCategoria.Items.Add("(todas)");
        _cmbCategoria.Items.AddRange(categorias.Select(c => new ElementoCombo(c.Id, c.Nombre)).ToArray());
        _cmbCategoria.SelectedIndex = 0;
    }

    private async Task CargarDatosAsync()
    {
        using var db = BaseDatos.Crear();
        var busqueda = _txtBuscar.Text?.Trim();
        var consulta = db.Productos.Include(p => p.Categoria).Include(p => p.UnidadMedida)
            .Where(p => p.Estado == EstadoRegistro.Activo).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(p => p.Codigo.Contains(busqueda) || p.Nombre.Contains(busqueda));
        }

        if (_cmbCategoria.SelectedItem is ElementoCombo cat && cat.Id > 0)
        {
            consulta = consulta.Where(p => p.CategoriaId == cat.Id);
        }

        var filas = await consulta.OrderBy(p => p.Nombre)
            .Select(p => new FilaExistencia
            {
                ProductoId = p.Id,
                Codigo = p.Codigo,
                Nombre = p.Nombre,
                Categoria = p.Categoria.Nombre,
                Unidad = p.UnidadMedida.Simbolo,
                Existencia = p.Existencia,
                StockMinimo = p.StockMinimo,
                CostoUnitario = p.PrecioCompra
            })
            .ToListAsync();

        _grid.DataSource = filas;

        var valor = filas.Sum(f => f.Valor);
        var unidades = filas.Sum(f => f.Existencia);
        var bajos = filas.Count(f => f.Existencia <= f.StockMinimo);
        _lblValor.Text = $"Valor del inventario: ${valor:N2}";
        _lblUnidades.Text = $"Unidades: {unidades:N0}";
        _lblBajos.Text = $"Productos por reponer: {bajos}";
    }
}