using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormMovimientos : Form
{
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly ToolStripComboBox _cmbTipo = new();
    private readonly DataGridView _grid = new();

    private sealed class FilaMovimiento
    {
        public int Id { get; set; }
        public string Fecha { get; set; } = "";
        public string Producto { get; set; } = "";
        public string Tipo { get; set; } = "";
        public decimal Cantidad { get; set; }
        public decimal Anterior { get; set; }
        public decimal Posterior { get; set; }
        public string Motivo { get; set; } = "";
        public string Documento { get; set; } = "";
        public string Usuario { get; set; } = "";
    }

    public FormMovimientos()
    {
        Text = "Movimientos de inventario";
        Width = 900;
        Height = 520;
        StartPosition = FormStartPosition.CenterParent;

        var toolbar = new ToolStrip();
        _txtBuscar.Width = 220;
        toolbar.Items.Add(_txtBuscar);

        _cmbTipo.Width = 150;
        toolbar.Items.Add(new ToolStripLabel("Tipo:"));
        toolbar.Items.Add(_cmbTipo);

        var btnBuscar = new ToolStripButton("Buscar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "Fecha", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Producto", DataPropertyName = "Producto", FillWeight = 26 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", DataPropertyName = "Tipo", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cantidad", DataPropertyName = "Cantidad", FillWeight = 8, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Antes", DataPropertyName = "Anterior", FillWeight = 8, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Después", DataPropertyName = "Posterior", FillWeight = 8, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Motivo", DataPropertyName = "Motivo", FillWeight = 22 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Documento", DataPropertyName = "Documento", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Usuario", DataPropertyName = "Usuario", FillWeight = 10 });
        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);

        _cmbTipo.Items.Clear();
        _cmbTipo.Items.Add("(todos)");
        foreach (var tipo in Enum.GetValues<TipoMovimientoInventario>())
        {
            _cmbTipo.Items.Add(new ElementoCombo((int)tipo, Descripcion(tipo)));
        }

        _cmbTipo.SelectedIndex = 0;
        await CargarAsync();
    }

    private static string Descripcion(TipoMovimientoInventario tipo) => tipo switch
    {
        TipoMovimientoInventario.Entrada => "Entrada",
        TipoMovimientoInventario.Salida => "Salida",
        TipoMovimientoInventario.Ajuste => "Ajuste",
        TipoMovimientoInventario.Devolucion => "Devolución",
        _ => tipo.ToString()
    };

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var busqueda = _txtBuscar.Text?.Trim();
        var consulta = db.MovimientosInventario.Include(m => m.Producto).Include(m => m.Usuario)
            .AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(m => m.Producto.Nombre.Contains(busqueda) || m.Motivo.Contains(busqueda) || m.DocumentoRelacionado.Contains(busqueda));
        }

        if (_cmbTipo.SelectedItem is ElementoCombo tipo)
        {
            consulta = consulta.Where(m => m.Tipo == (TipoMovimientoInventario)tipo.Id);
        }

        var filas = await consulta.OrderByDescending(m => m.Fecha)
            .Select(m => new FilaMovimiento
            {
                Id = m.Id,
                Fecha = m.Fecha.ToString("dd/MM/yyyy HH:mm"),
                Producto = m.Producto.Nombre,
                Tipo = Descripcion(m.Tipo),
                Cantidad = m.Cantidad,
                Anterior = m.ExistenciaAnterior,
                Posterior = m.ExistenciaPosterior,
                Motivo = m.Motivo,
                Documento = m.DocumentoRelacionado,
                Usuario = m.Usuario.NombreUsuario
            })
            .Take(500)
            .ToListAsync();

        _grid.DataSource = filas;
    }
}