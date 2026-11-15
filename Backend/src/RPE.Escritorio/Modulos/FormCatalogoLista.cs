using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public enum TipoCatalogo
{
    Categoria,
    Marca,
    UnidadMedida
}

public sealed class FormCatalogoLista : Form
{
    private readonly TipoCatalogo _tipo;
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly DataGridView _grid = new();

    private sealed class FilaCatalogo
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public int Productos { get; set; }
        public bool Activo { get; set; }
    }

    public FormCatalogoLista(TipoCatalogo tipo)
    {
        _tipo = tipo;
        Text = Titulo(tipo);
        Width = 720;
        Height = 480;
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

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", Width = 40, FillWeight = 5 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre", DataPropertyName = "Nombre", FillWeight = 35 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = ColumnaDescripcion(tipo), DataPropertyName = "Descripcion", FillWeight = 25 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Productos", DataPropertyName = "Productos", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Activo", DataPropertyName = "Activo", FillWeight = 8 });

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

    private static string Titulo(TipoCatalogo tipo) => tipo switch
    {
        TipoCatalogo.Categoria => "Categorías",
        TipoCatalogo.Marca => "Marcas",
        _ => "Unidades de medida"
    };

    private static string ColumnaDescripcion(TipoCatalogo tipo) => tipo == TipoCatalogo.UnidadMedida ? "Símbolo" : "Descripción";

    private async Task CargarDatosAsync()
    {
        using var db = BaseDatos.Crear();
        var busqueda = _txtBuscar.Text?.Trim();

        List<FilaCatalogo> filas = _tipo switch
        {
            TipoCatalogo.Categoria => await db.Categorias
                .Where(c => string.IsNullOrWhiteSpace(busqueda) || c.Nombre.Contains(busqueda) || c.Codigo.Contains(busqueda))
                .OrderBy(c => c.Nombre).AsNoTracking()
                .Select(c => new FilaCatalogo { Id = c.Id, Codigo = c.Codigo, Nombre = c.Nombre, Descripcion = c.Descripcion, Productos = c.Productos.Count, Activo = c.Estado == EstadoRegistro.Activo })
                .ToListAsync(),
            TipoCatalogo.Marca => await db.Marcas
                .Where(m => string.IsNullOrWhiteSpace(busqueda) || m.Nombre.Contains(busqueda))
                .OrderBy(m => m.Nombre).AsNoTracking()
                .Select(m => new FilaCatalogo { Id = m.Id, Codigo = m.Codigo, Nombre = m.Nombre, Descripcion = "", Productos = m.Productos.Count, Activo = m.Estado == EstadoRegistro.Activo })
                .ToListAsync(),
            _ => await db.UnidadesMedida
                .Where(u => string.IsNullOrWhiteSpace(busqueda) || u.Nombre.Contains(busqueda))
                .OrderBy(u => u.Nombre).AsNoTracking()
                .Select(u => new FilaCatalogo { Id = u.Id, Codigo = u.Codigo, Nombre = u.Nombre, Descripcion = u.Simbolo, Productos = u.Productos.Count, Activo = u.Estado == EstadoRegistro.Activo })
                .ToListAsync()
        };

        _grid.DataSource = filas;

        foreach (DataGridViewRow fila in _grid.Rows)
        {
            if (fila.DataBoundItem is not FilaCatalogo f || f.Activo)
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
        using var formulario = new FormCatalogoEditar(_tipo, id);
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
            MessageBox.Show(this, "Seleccione un registro.", Titulo(_tipo), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var nuevoActivo = !fila.Activo;
        if (MessageBox.Show(this, $"¿Desea {(nuevoActivo ? "activar" : "desactivar")} '{fila.Nombre}'?", Titulo(_tipo),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        switch (_tipo)
        {
            case TipoCatalogo.Categoria:
                if (await db.Categorias.FindAsync(fila.Id) is { } c)
                {
                    c.Estado = nuevoActivo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
                }
                break;
            case TipoCatalogo.Marca:
                if (await db.Marcas.FindAsync(fila.Id) is { } m)
                {
                    m.Estado = nuevoActivo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
                }
                break;
            default:
                if (await db.UnidadesMedida.FindAsync(fila.Id) is { } u)
                {
                    u.Estado = nuevoActivo ? EstadoRegistro.Activo : EstadoRegistro.Inactivo;
                }
                break;
        }

        await db.SaveChangesAsync();
        await CargarDatosAsync();
    }

    private FilaCatalogo? FilaSeleccionada()
        => _grid.CurrentRow?.DataBoundItem as FilaCatalogo;
}