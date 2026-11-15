using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Datos;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormProductoEditar : Form
{
    private const int Izq = 24;
    private const int Ancho = 508;
    private const int AnchoCol = 242;
    private const int Separacion = 24;
    private const int AltoEtiqueta = 20;
    private const int AltoTitulo = 22;
    private const int AltoControl = 26;
    private const int AltoCombo = 28;
    private const int AltoFila = AltoEtiqueta + AltoCombo + 10;
    private const int MargenInferior = 16;

    private readonly int? _productoId;
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtSku = new();
    private readonly TextBox _txtBarras = new();
    private readonly TextBox _txtPrecioCompra = new();
    private readonly TextBox _txtPrecioVenta = new();
    private readonly TextBox _txtStockMinimo = new();
    private readonly TextBox _txtStockMaximo = new();
    private readonly TextBox _txtDescripcion = new();
    private readonly ComboBox _cmbCategoria = new();
    private readonly ComboBox _cmbUnidad = new();
    private readonly ComboBox _cmbMarca = new();
    private readonly ComboBox _cmbProveedor = new();
    private readonly Label _lblMensaje = new();

    public FormProductoEditar(int? productoId)
    {
        _productoId = productoId;
        Text = productoId.HasValue ? "Editar producto" : "Nuevo producto";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoScroll = true;
        Font = new Font("Segoe UI", 9.5F);

        var y = 16;
        y = AgregarCampo(y, "Código *", _txtCodigo);
        y = AgregarCampo(y, "Nombre *", _txtNombre);
        y = AgregarCampo(y, "SKU", _txtSku);
        y = AgregarCampo(y, "Código de barras", _txtBarras);
        y = AgregarCampo(y, "Categoría *", _cmbCategoria, combo: true);
        y = AgregarCampo(y, "Unidad de medida *", _cmbUnidad, combo: true);
        y = AgregarCampo(y, "Marca", _cmbMarca, combo: true);
        y = AgregarCampo(y, "Proveedor", _cmbProveedor, combo: true);

        y += 12;
        Controls.Add(CrearEtiqueta("Precios y existencias", new Point(Izq, y), Ancho, negrita: true));
        y += 30;

        y = AgregarPar(y, "Precio compra", _txtPrecioCompra, "Precio venta *", _txtPrecioVenta);
        y = AgregarPar(y, "Stock mínimo", _txtStockMinimo, "Stock máximo", _txtStockMaximo);

        Controls.Add(CrearEtiqueta("Descripción", new Point(Izq, y), Ancho));
        _txtDescripcion.Location = new Point(Izq, y + AltoEtiqueta);
        _txtDescripcion.Size = new Size(Ancho, 66);
        _txtDescripcion.Multiline = true;
        _txtDescripcion.ScrollBars = ScrollBars.Vertical;
        Controls.Add(_txtDescripcion);
        y += AltoEtiqueta + 66 + 12;

        _lblMensaje.ForeColor = Color.Firebrick;
        _lblMensaje.AutoSize = true;
        _lblMensaje.Location = new Point(Izq, y);
        Controls.Add(_lblMensaje);
        y += AltoEtiqueta + 12;

        var btnCancelar = new Button
        {
            Text = "Cancelar",
            Size = new Size(104, 32),
            Location = new Point(Izq + Ancho - 228, y),
            FlatStyle = FlatStyle.Flat,
            DialogResult = DialogResult.Cancel
        };
        Controls.Add(btnCancelar);

        var btnAceptar = new Button
        {
            Text = "Guardar",
            Size = new Size(112, 32),
            Location = new Point(Izq + Ancho - 112, y),
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnAceptar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnAceptar);
        y += 32;

        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
        ClientSize = new Size(Izq * 2 + Ancho, Math.Min(y + MargenInferior, Math.Max(420, area.Height - 60)));

        CancelButton = btnCancelar;
        AcceptButton = btnAceptar;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CargarCatalogosAsync();
        if (_productoId.HasValue)
        {
            await CargarProductoAsync(_productoId.Value);
        }
        else
        {
            _txtCodigo.Text = await GenerarCodigoAsync();
        }
    }

    private static Label CrearEtiqueta(string texto, Point ubicacion, int ancho, bool negrita = false)
    {
        var etiqueta = new Label
        {
            Text = texto,
            Location = ubicacion,
            Size = new Size(ancho, negrita ? AltoTitulo : AltoEtiqueta),
            AutoSize = false
        };

        if (negrita)
        {
            etiqueta.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        }

        return etiqueta;
    }

    private int AgregarCampo(int y, string etiqueta, Control control, bool combo = false)
    {
        Controls.Add(CrearEtiqueta(etiqueta, new Point(Izq, y), Ancho));
        control.Location = new Point(Izq, y + AltoEtiqueta);
        if (combo)
        {
            ((ComboBox)control).DropDownStyle = ComboBoxStyle.DropDownList;
            control.Size = new Size(Ancho, AltoCombo);
        }
        else
        {
            control.Size = new Size(Ancho, AltoControl);
        }

        Controls.Add(control);
        return y + AltoFila;
    }

    private int AgregarPar(int y, string etiquetaIzq, Control controlIzq, string etiquetaDer, Control controlDer)
    {
        var xDer = Izq + AnchoCol + Separacion;
        Controls.Add(CrearEtiqueta(etiquetaIzq, new Point(Izq, y), AnchoCol));
        Controls.Add(CrearEtiqueta(etiquetaDer, new Point(xDer, y), AnchoCol));

        controlIzq.Location = new Point(Izq, y + AltoEtiqueta);
        controlIzq.Size = new Size(AnchoCol, AltoControl);
        controlDer.Location = new Point(xDer, y + AltoEtiqueta);
        controlDer.Size = new Size(AnchoCol, AltoControl);

        Controls.Add(controlIzq);
        Controls.Add(controlDer);
        return y + AltoFila;
    }

    private async Task CargarCatalogosAsync()
    {
        using var db = BaseDatos.Crear();
        var categorias = await db.Categorias.Where(c => c.Estado == EstadoRegistro.Activo).OrderBy(c => c.Nombre).ToListAsync();
        var unidades = await db.UnidadesMedida.Where(u => u.Estado == EstadoRegistro.Activo).OrderBy(u => u.Nombre).ToListAsync();
        var marcas = await db.Marcas.Where(m => m.Estado == EstadoRegistro.Activo).OrderBy(m => m.Nombre).ToListAsync();
        var proveedores = await db.Proveedores.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Empresa).ToListAsync();

        var contenedores = new[]
        {
            new { Combo = _cmbCategoria, Datos = (object[])categorias.Select(c => new ElementoCombo(c.Id, c.Nombre)).ToArray() },
            new { Combo = _cmbUnidad, Datos = (object[])unidades.Select(u => new ElementoCombo(u.Id, $"{u.Nombre} ({u.Simbolo})")).ToArray() },
            new { Combo = _cmbMarca, Datos = new object[] { new ElementoCombo(0, "(sin marca)") }.Concat(marcas.Select(m => new ElementoCombo(m.Id, m.Nombre))).ToArray() },
            new { Combo = _cmbProveedor, Datos = new object[] { new ElementoCombo(0, "(sin proveedor)") }.Concat(proveedores.Select(p => new ElementoCombo(p.Id, p.Empresa))).ToArray() }
        };

        foreach (var contenedor in contenedores)
        {
            contenedor.Combo.Items.AddRange(contenedor.Datos);
        }
    }

    private async Task CargarProductoAsync(int id)
    {
        using var db = BaseDatos.Crear();
        var p = await db.Productos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (p == null)
        {
            return;
        }

        _txtCodigo.Text = p.Codigo;
        _txtNombre.Text = p.Nombre;
        _txtSku.Text = p.SKU;
        _txtBarras.Text = p.CodigoBarras;
        _txtPrecioCompra.Text = p.PrecioCompra.ToString("0.00");
        _txtPrecioVenta.Text = p.PrecioVenta.ToString("0.00");
        _txtStockMinimo.Text = p.StockMinimo.ToString("0.00");
        _txtStockMaximo.Text = p.StockMaximo.ToString("0.00");
        _txtDescripcion.Text = p.Descripcion;

        _cmbCategoria.SelectedItem = _cmbCategoria.Items.OfType<ElementoCombo>().FirstOrDefault(c => c.Id == p.CategoriaId);
        _cmbUnidad.SelectedItem = _cmbUnidad.Items.OfType<ElementoCombo>().FirstOrDefault(u => u.Id == p.UnidadMedidaId);
        _cmbMarca.SelectedItem = _cmbMarca.Items.OfType<ElementoCombo>().FirstOrDefault(m => m.Id == (p.MarcaId ?? 0));
        _cmbProveedor.SelectedItem = _cmbProveedor.Items.OfType<ElementoCombo>().FirstOrDefault(x => x.Id == (p.ProveedorId ?? 0));
    }

    private async Task GuardarAsync()
    {
        _lblMensaje.Text = "";
        var codigo = _txtCodigo.Text?.Trim().ToUpper() ?? "";
        var nombre = _txtNombre.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(codigo))
        {
            _lblMensaje.Text = "El código es obligatorio.";
            _txtCodigo.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(nombre))
        {
            _lblMensaje.Text = "El nombre es obligatorio.";
            _txtNombre.Focus();
            return;
        }

        if (!decimal.TryParse(_txtPrecioVenta.Text?.Replace('.', ','), out var precioVenta) || precioVenta <= 0)
        {
            _lblMensaje.Text = "El precio de venta debe ser mayor a cero.";
            _txtPrecioVenta.Focus();
            return;
        }

        if (_cmbCategoria.SelectedItem is not ElementoCombo categoria)
        {
            _lblMensaje.Text = "Seleccione una categoría.";
            return;
        }

        if (_cmbUnidad.SelectedItem is not ElementoCombo unidad)
        {
            _lblMensaje.Text = "Seleccione una unidad de medida.";
            return;
        }

        var marca = _cmbMarca.SelectedItem as ElementoCombo;
        var proveedor = _cmbProveedor.SelectedItem as ElementoCombo;
        var precioCompra = decimal.TryParse(_txtPrecioCompra.Text?.Replace('.', ','), out var pc) ? pc : 0;
        var stockMinimo = decimal.TryParse(_txtStockMinimo.Text?.Replace('.', ','), out var sm) ? sm : 0;
        var stockMaximo = decimal.TryParse(_txtStockMaximo.Text?.Replace('.', ','), out var sx) ? sx : 0;

        using var db = BaseDatos.Crear();
        var codigoDuplicado = await db.Productos.AnyAsync(x => x.Codigo == codigo && x.Id != (_productoId ?? 0));
        if (codigoDuplicado)
        {
            _lblMensaje.Text = "Ya existe un producto con ese código.";
            _txtCodigo.Focus();
            return;
        }

        if (_productoId.HasValue)
        {
            var p = await db.Productos.FindAsync(_productoId.Value);
            if (p == null)
            {
                return;
            }

            p.Codigo = codigo;
            p.SKU = _txtSku.Text?.Trim() ?? "";
            p.CodigoBarras = _txtBarras.Text?.Trim() ?? "";
            p.Nombre = nombre;
            p.Descripcion = _txtDescripcion.Text?.Trim() ?? "";
            p.CategoriaId = categoria.Id;
            p.UnidadMedidaId = unidad.Id;
            p.MarcaId = marca != null && marca.Id > 0 ? marca.Id : null;
            p.ProveedorId = proveedor != null && proveedor.Id > 0 ? proveedor.Id : null;
            p.PrecioCompra = precioCompra;
            p.PrecioVenta = precioVenta;
            p.StockMinimo = stockMinimo;
            p.StockMaximo = stockMaximo;

            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Acciones", "Inventario", "Producto", p.Id, $"Producto '{p.Nombre}' actualizado.");
        }
        else
        {
            var p = new Producto
            {
                Codigo = codigo,
                SKU = _txtSku.Text?.Trim() ?? "",
                CodigoBarras = _txtBarras.Text?.Trim() ?? "",
                Nombre = nombre,
                Descripcion = _txtDescripcion.Text?.Trim() ?? "",
                CategoriaId = categoria.Id,
                UnidadMedidaId = unidad.Id,
                MarcaId = marca != null && marca.Id > 0 ? marca.Id : null,
                ProveedorId = proveedor != null && proveedor.Id > 0 ? proveedor.Id : null,
                PrecioCompra = precioCompra,
                PrecioVenta = precioVenta,
                StockMinimo = stockMinimo,
                StockMaximo = stockMaximo,
                Existencia = 0,
                Estado = EstadoRegistro.Activo
            };

            db.Productos.Add(p);
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Acciones", "Inventario", "Producto", p.Id, $"Producto '{p.Nombre}' creado.");
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private async Task<string> GenerarCodigoAsync()
    {
        using var db = BaseDatos.Crear();
        var ultimo = await db.Productos.OrderByDescending(p => p.Id).Select(p => p.Codigo).FirstOrDefaultAsync();
        if (string.IsNullOrWhiteSpace(ultimo))
        {
            return "PROD-001";
        }

        var num = int.TryParse(ultimo.Split('-').LastOrDefault(), out var n) ? n + 1 : 1;
        return $"PROD-{num:D3}";
    }
}