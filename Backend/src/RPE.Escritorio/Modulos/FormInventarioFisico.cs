using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormInventarioFisico : Form
{
    private readonly DataGridView _grid = new();

    private sealed class FilaConteo
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public string Fecha { get; set; } = "";
        public string Estado { get; set; } = "";
        public int Productos { get; set; }
        public string Usuario { get; set; } = "";
        public string AutorizadoPor { get; set; } = "";
    }

    public FormInventarioFisico()
    {
        Text = "Inventario físico";
        Width = 820;
        Height = 500;
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new ToolStrip();
        var btnNuevo = new ToolStripButton("Nuevo conteo") { Enabled = Sesion.TienePermiso("inventario.ajustar") };
        btnNuevo.Click += async (_, _) => await NuevoConteoAsync();
        toolbar.Items.Add(btnNuevo);

        var btnContar = new ToolStripButton("Contar / editar") { Enabled = Sesion.TienePermiso("inventario.ajustar") };
        btnContar.Click += async (_, _) => await ContarAsync();
        toolbar.Items.Add(btnContar);

        var btnDetalle = new ToolStripButton("Ver detalle");
        btnDetalle.Click += async (_, _) => await VerDetalleAsync();
        toolbar.Items.Add(btnDetalle);

        var btnAnular = new ToolStripButton("Anular") { Enabled = Sesion.TienePermiso("inventario.ajustar") };
        btnAnular.Click += async (_, _) => await AnularAsync();
        toolbar.Items.Add(btnAnular);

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

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", DataPropertyName = "Codigo", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "Fecha", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Productos", DataPropertyName = "Productos", FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Creado por", DataPropertyName = "Usuario", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Autorizado por", DataPropertyName = "AutorizadoPor", FillWeight = 16 });
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await VerDetalleAsync();
            }
        };
        Controls.Add(_grid);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var filas = await db.InventariosFisicos.Include(i => i.Usuario).Include(i => i.AutorizadoPor)
            .AsNoTracking().OrderByDescending(i => i.Fecha)
            .Select(i => new FilaConteo
            {
                Id = i.Id,
                Codigo = i.Codigo,
                Fecha = i.Fecha.ToString("dd/MM/yyyy HH:mm"),
                Estado = i.Estado.ToString(),
                Productos = i.Detalles.Count,
                Usuario = i.Usuario.NombreUsuario,
                AutorizadoPor = i.AutorizadoPor != null ? i.AutorizadoPor.NombreUsuario : ""
            })
            .ToListAsync();
        _grid.DataSource = filas;
    }

    private FilaConteo? Seleccion()
    {
        if (_grid.SelectedRows.Count == 0)
        {
            return null;
        }

        return _grid.SelectedRows[0].DataBoundItem as FilaConteo;
    }

    private async Task NuevoConteoAsync()
    {
        using var f = new FormNuevoConteo();
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task ContarAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            MessageBox.Show(this, "Seleccione un conteo.", "Inventario físico", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var db = BaseDatos.Crear();
        var inventario = await db.InventariosFisicos
            .Include(i => i.Detalles).ThenInclude(d => d.Producto).ThenInclude(p => p.UnidadMedida)
            .AsNoTracking().FirstOrDefaultAsync(i => i.Id == fila.Id);
        if (inventario == null)
        {
            return;
        }

        if (inventario.Estado != EstadoDocumento.Pendiente)
        {
            await VerDetalleAsync();
            return;
        }

        using var f = new FormConteoFisico(inventario);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task VerDetalleAsync()
    {
        var fila = Seleccion();
        if (fila == null)
        {
            return;
        }

        using var f = new FormDetalleConteo(fila.Id);
        f.ShowDialog(this);
    }

    private async Task AnularAsync()
    {
        var fila = Seleccion();
        if (fila == null || fila.Estado != nameof(EstadoDocumento.Pendiente))
        {
            MessageBox.Show(this, "Solo puede anular conteos pendientes.", "Inventario físico", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (MessageBox.Show(this, $"¿Anular el conteo '{fila.Codigo}'?", "Inventario físico",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var inventario = await db.InventariosFisicos.FindAsync(fila.Id);
        if (inventario == null)
        {
            return;
        }

        inventario.Estado = EstadoDocumento.Anulada;
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Inventario", "InventarioFisico", inventario.Id,
            $"Conteo '{inventario.Codigo}' anulado.");
        await CargarAsync();
    }
}

/// <summary>Pedir categoría y generar el código para el nuevo conteo.</summary>
public sealed class FormNuevoConteo : Form
{
    private readonly ComboBox _cmbCategoria = new();
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtObservaciones = new();

    public FormNuevoConteo()
    {
        Text = "Nuevo conteo físico";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(430, 250);
        Font = new Font("Segoe UI", 9.5F);

        var lblCat = new Label { Text = "Categoría", Location = new Point(24, 20), AutoSize = true };
        Controls.Add(lblCat);
        _cmbCategoria.Location = new Point(24, 44);
        _cmbCategoria.Size = new Size(380, 26);
        _cmbCategoria.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(_cmbCategoria);

        var lblCod = new Label { Text = "Código", Location = new Point(24, 80), AutoSize = true };
        Controls.Add(lblCod);
        _txtCodigo.Location = new Point(110, 76);
        _txtCodigo.Size = new Size(120, 25);
        _txtCodigo.ReadOnly = true;
        Controls.Add(_txtCodigo);

        var lblObs = new Label { Text = "Observaciones", Location = new Point(24, 114), AutoSize = true };
        Controls.Add(lblObs);
        _txtObservaciones.Location = new Point(110, 110);
        _txtObservaciones.Size = new Size(294, 25);
        Controls.Add(_txtObservaciones);

        var btnCancelar = new Button { Text = "Cancelar", Size = new Size(100, 32), Location = new Point(212, 190), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat };
        Controls.Add(btnCancelar);
        var btnAceptar = new Button
        {
            Text = "Crear",
            Size = new Size(100, 32),
            Location = new Point(320, 190),
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnAceptar.Click += async (_, _) => await CrearAsync();
        Controls.Add(btnAceptar);
        CancelButton = btnCancelar;
        AcceptButton = btnAceptar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        var categorias = await db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        _cmbCategoria.Items.Clear();
        _cmbCategoria.Items.Add(new ElementoCombo(0, "(todas)"));
        _cmbCategoria.Items.AddRange(categorias.Select(c => new ElementoCombo(c.Id, c.Nombre)).ToArray());
        _cmbCategoria.SelectedIndex = 0;

        var ultimo = await db.InventariosFisicos.OrderByDescending(i => i.Id).Select(i => i.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo))
        {
            int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        }

        _txtCodigo.Text = $"CON-{num:D3}";
    }

    private async Task CrearAsync()
    {
        using var db = BaseDatos.Crear();
        var categoriaId = _cmbCategoria.SelectedItem is ElementoCombo cat ? cat.Id : 0;
        var productos = await db.Productos
            .Where(p => p.Estado == EstadoRegistro.Activo && (categoriaId == 0 || p.CategoriaId == categoriaId))
            .OrderBy(p => p.Nombre).ToListAsync();
        if (productos.Count == 0)
        {
            MessageBox.Show(this, "No hay productos para contar en la categoría seleccionada.", "Nuevo conteo",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var inventario = new RPE.Web.Modelos.Entidades.InventarioFisico
        {
            Codigo = _txtCodigo.Text.Trim().ToUpper(),
            Fecha = DateTime.Now,
            Estado = EstadoDocumento.Pendiente,
            UsuarioId = Sesion.UsuarioId,
            Observaciones = _txtObservaciones.Text.Trim()
        };

        foreach (var p in productos)
        {
            inventario.Detalles.Add(new RPE.Web.Modelos.Entidades.DetalleInventarioFisico
            {
                ProductoId = p.Id,
                CantidadSistema = p.Existencia,
                CantidadFisica = p.Existencia
            });
        }

        db.InventariosFisicos.Add(inventario);
        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Inventario", "InventarioFisico", inventario.Id,
            $"Conteo '{inventario.Codigo}' creado con {productos.Count} productos.");
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Edición de cantidades físicas del conteo (sistema editable).</summary>
public sealed class FormConteoFisico : Form
{
    private readonly RPE.Web.Modelos.Entidades.InventarioFisico _inventario;
    private readonly DataGridView _grid = new();
    private readonly Label _lblResumen = new() { ForeColor = Color.DimGray, AutoSize = true };

    public FormConteoFisico(RPE.Web.Modelos.Entidades.InventarioFisico inventario)
    {
        _inventario = inventario;
        Text = $"Contar: {inventario.Codigo}";
        Width = 860;
        Height = 560;
        StartPosition = FormStartPosition.CenterParent;

        var toolbar = new ToolStrip();

        var btnGuardar = new ToolStripButton("Guardar y aplicar diferencias");
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        toolbar.Items.Add(btnGuardar);
        var btnCancelar = new ToolStripButton("Cancelar") { Alignment = ToolStripItemAlignment.Right };
        btnCancelar.Click += (_, _) => Close();
        toolbar.Items.Add(btnCancelar);
        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Producto", FillWeight = 40 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unidad", FillWeight = 8, ReadOnly = true });
        var colSistema = new DataGridViewTextBoxColumn { HeaderText = "Sistema", FillWeight = 12 };
        colSistema.DefaultCellStyle.Format = "N2";
        colSistema.ReadOnly = true;
        _grid.Columns.Add(colSistema);
        var colFisica = new DataGridViewTextBoxColumn { HeaderText = "Física", FillWeight = 12 };
        colFisica.DefaultCellStyle.Format = "N2";
        _grid.Columns.Add(colFisica);
        var colDif = new DataGridViewTextBoxColumn { HeaderText = "Diferencia", FillWeight = 12, ReadOnly = true };
        colDif.DefaultCellStyle.Format = "N2";
        _grid.Columns.Add(colDif);

        Controls.Add(_grid);

        var panelResumen = new Panel { Dock = DockStyle.Bottom, Height = 40 };
        var flujo = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 8, 10, 0) };
        flujo.Controls.Add(_lblResumen);
        panelResumen.Controls.Add(flujo);
        Controls.Add(panelResumen);

        foreach (var d in _inventario.Detalles.OrderBy(d => d.Producto.Nombre))
        {
            _grid.Rows.Add(d.Producto.Codigo, d.Producto.Nombre, d.Producto.UnidadMedida.Simbolo,
                d.CantidadSistema, d.CantidadFisica, d.Diferencia);
        }

        _grid.CellValueChanged += (_, e) =>
        {
            if (e.ColumnIndex == 4 && e.RowIndex >= 0)
            {
                ActualizarFila(e.RowIndex);
            }
        };
        _grid.CellEndEdit += (_, e) =>
        {
            if (e.ColumnIndex == 4 && e.RowIndex >= 0)
            {
                ActualizarFila(e.RowIndex);
            }
        };
    }

    private void ActualizarFila(int rowIndex)
    {
        if (_grid.Rows[rowIndex].Cells[3].Value == null || _grid.Rows[rowIndex].Cells[4].Value == null)
        {
            return;
        }

        if (!decimal.TryParse(_grid.Rows[rowIndex].Cells[3].Value?.ToString(), out var sistema) ||
            !decimal.TryParse(_grid.Rows[rowIndex].Cells[4].Value?.ToString(), out var fisica) ||
            !decimal.TryParse(_grid.Rows[rowIndex].Cells[0].Value?.ToString(), out _))
        {
            return;
        }

        _grid.Rows[rowIndex].Cells[5].Value = fisica - sistema;
        var conDiferencia = 0;
        var total = 0m;
        foreach (DataGridViewRow r in _grid.Rows)
        {
            if (r.Cells[5].Value == null || !decimal.TryParse(r.Cells[5].Value?.ToString(), out var dif))
            {
                continue;
            }

            if (dif != 0)
            {
                conDiferencia++;
            }

            total += Math.Abs(dif);
        }

        _lblResumen.Text = $"Diferencias: {conDiferencia} productos, {total:N2} unidades por ajustar.";
    }

    private async Task GuardarAsync()
    {
        using var db = BaseDatos.Crear();
        var inventario = await db.InventariosFisicos.Include(i => i.Detalles)
            .FirstOrDefaultAsync(i => i.Id == _inventario.Id);
        if (inventario == null)
        {
            return;
        }

        if (inventario.Estado != EstadoDocumento.Pendiente)
        {
            MessageBox.Show(this, "Este conteo ya no está pendiente.", "Contar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
            return;
        }

        var cantidades = new Dictionary<int, decimal>();
        foreach (DataGridViewRow r in _grid.Rows)
        {
            var detalle = inventario.Detalles.FirstOrDefault(d => d.Producto.Codigo == (r.Cells[0].Value?.ToString() ?? ""));
            if (detalle == null)
            {
                continue;
            }

            if (r.Cells[4].Value != null && decimal.TryParse(r.Cells[4].Value?.ToString(), out var fisica) && fisica >= 0)
            {
                cantidades[detalle.ProductoId] = fisica;
            }
        }

        foreach (var detalle in inventario.Detalles)
        {
            if (cantidades.TryGetValue(detalle.ProductoId, out var valor))
            {
                detalle.CantidadFisica = valor;
            }
        }

        inventario.Estado = EstadoDocumento.Completada;
        inventario.AutorizadoPorId = Sesion.UsuarioId;
        inventario.FechaAutorizacion = DateTime.Now;

        foreach (var detalle in inventario.Detalles)
        {
            var dif = detalle.CantidadFisica - detalle.CantidadSistema;
            if (dif == 0)
            {
                continue;
            }

            var producto = await db.Productos.FindAsync(detalle.ProductoId);
            if (producto == null)
            {
                continue;
            }

            var anterior = producto.Existencia;
            producto.Existencia = detalle.CantidadFisica;
            db.MovimientosInventario.Add(new RPE.Web.Modelos.Entidades.MovimientoInventario
            {
                ProductoId = producto.Id,
                Tipo = TipoMovimientoInventario.Ajuste,
                Cantidad = Math.Abs(dif),
                ExistenciaAnterior = anterior,
                ExistenciaPosterior = producto.Existencia,
                Motivo = $"Conteo físico {inventario.Codigo}",
                DocumentoRelacionado = inventario.Codigo,
                UsuarioId = Sesion.UsuarioId
            });
        }

        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Inventario", "InventarioFisico", inventario.Id,
            $"Conteo '{inventario.Codigo}' completado y diferencias aplicadas.");
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Lectura del conteo (para estados no pendientes).</summary>
public sealed class FormDetalleConteo : Form
{
    private readonly int _id;

    public FormDetalleConteo(int id)
    {
        _id = id;
        Text = "Detalle de conteo";
        Width = 820;
        Height = 480;
        StartPosition = FormStartPosition.CenterParent;

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Código", FillWeight = 14 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Producto", FillWeight = 44 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sistema", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Física", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Diferencia", FillWeight = 14, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        Controls.Add(grid);

        Load += async (_, _) =>
        {
            using var db = BaseDatos.Crear();
            var inventario = await db.InventariosFisicos
                .Include(i => i.Detalles).ThenInclude(d => d.Producto)
                .AsNoTracking().FirstOrDefaultAsync(i => i.Id == _id);
            if (inventario == null)
            {
                return;
            }

            Text = $"Detalle: {inventario.Codigo} ({inventario.Estado})";
            foreach (var d in inventario.Detalles.OrderBy(d => d.Producto.Nombre))
            {
                grid.Rows.Add(d.Producto.Codigo, d.Producto.Nombre, d.CantidadSistema, d.CantidadFisica, d.Diferencia);
            }
        };
    }
}