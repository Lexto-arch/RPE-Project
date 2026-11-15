using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormAjusteStock : Form
{
    private readonly ComboBox _cmbProducto = new();
    private readonly ComboBox _cmbTipo = new();
    private readonly TextBox _txtCantidad = new() { Text = "1" };
    private readonly TextBox _txtMotivo = new();
    private readonly Label _lblExistencia = new() { ForeColor = Color.DimGray, AutoSize = true };
    private readonly Label _lblMensaje = new() { ForeColor = Color.Firebrick, AutoSize = true };

    public FormAjusteStock()
    {
        Text = "Ajustar stock";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(480, 300);
        Font = new Font("Segoe UI", 9.5F);

        var lblProducto = new Label { Text = "Producto *", Location = new Point(24, 20), AutoSize = true };
        Controls.Add(lblProducto);
        _cmbProducto.Location = new Point(24, 44);
        _cmbProducto.Size = new Size(424, 26);
        _cmbProducto.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbProducto.SelectedIndexChanged += async (_, _) => await ActualizarExistenciaAsync();
        Controls.Add(_cmbProducto);

        _lblExistencia.Location = new Point(24, 74);
        Controls.Add(_lblExistencia);

        var lblTipo = new Label { Text = "Tipo de movimiento *", Location = new Point(24, 102), AutoSize = true };
        Controls.Add(lblTipo);
        _cmbTipo.Location = new Point(24, 126);
        _cmbTipo.Size = new Size(424, 26);
        _cmbTipo.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTipo.Items.AddRange(new object[] { "Entrada", "Salida", "Ajuste", "Devolución" });
        _cmbTipo.SelectedIndex = 2;
        Controls.Add(_cmbTipo);

        var lblCantidad = new Label { Text = "Cantidad *", Location = new Point(24, 160), AutoSize = true };
        Controls.Add(lblCantidad);
        _txtCantidad.Location = new Point(24, 184);
        _txtCantidad.Size = new Size(120, 25);
        Controls.Add(_txtCantidad);

        var lblMotivo = new Label { Text = "Motivo *", Location = new Point(160, 160), AutoSize = true };
        Controls.Add(lblMotivo);
        _txtMotivo.Location = new Point(160, 184);
        _txtMotivo.Size = new Size(288, 25);
        Controls.Add(_txtMotivo);

        var btnCancelar = new Button { Text = "Cancelar", Size = new Size(100, 32), Location = new Point(272, 240), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat };
        Controls.Add(btnCancelar);

        var btnAceptar = new Button
        {
            Text = "Aplicar",
            Size = new Size(100, 32),
            Location = new Point(380, 240),
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnAceptar.Click += async (_, _) => await AplicarAsync();
        Controls.Add(btnAceptar);
        CancelButton = btnCancelar;
        AcceptButton = btnAceptar;

        _lblMensaje.Location = new Point(24, 246);
        Controls.Add(_lblMensaje);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        using var db = BaseDatos.Crear();
        var productos = await db.Productos.Where(p => p.Estado == EstadoRegistro.Activo).OrderBy(p => p.Nombre).ToListAsync();
        _cmbProducto.Items.AddRange(productos.Select(p => new ElementoCombo(p.Id, p.Nombre)).ToArray());
        if (productos.Count > 0)
        {
            _cmbProducto.SelectedIndex = 0;
        }
    }

    private async Task ActualizarExistenciaAsync()
    {
        if (_cmbProducto.SelectedItem is not ElementoCombo prod)
        {
            _lblExistencia.Text = "";
            return;
        }

        using var db = BaseDatos.Crear();
        var p = await db.Productos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == prod.Id);
        _lblExistencia.Text = p == null ? "" : $"Existencia actual: {p.Existencia:N2}";
    }

    private TipoMovimientoInventario TipoSeleccionado() => _cmbTipo.SelectedIndex switch
    {
        0 => TipoMovimientoInventario.Entrada,
        1 => TipoMovimientoInventario.Salida,
        2 => TipoMovimientoInventario.Ajuste,
        _ => TipoMovimientoInventario.Devolucion
    };

    private async Task AplicarAsync()
    {
        _lblMensaje.Text = "";
        if (_cmbProducto.SelectedItem is not ElementoCombo prod)
        {
            _lblMensaje.Text = "Seleccione un producto.";
            return;
        }

        if (!decimal.TryParse(_txtCantidad.Text?.Replace('.', ','), out var cantidad) || cantidad <= 0)
        {
            _lblMensaje.Text = "La cantidad debe ser mayor a cero.";
            _txtCantidad.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(_txtMotivo.Text))
        {
            _lblMensaje.Text = "Indique el motivo del ajuste.";
            _txtMotivo.Focus();
            return;
        }

        using var db = BaseDatos.Crear();
        var producto = await db.Productos.FindAsync(prod.Id);
        if (producto == null)
        {
            _lblMensaje.Text = "Producto inválido.";
            return;
        }

        var tipo = TipoSeleccionado();
        if (tipo != TipoMovimientoInventario.Devolucion && tipo != TipoMovimientoInventario.Entrada && producto.Existencia < cantidad)
        {
            _lblMensaje.Text = "No hay existencia suficiente para esta salida.";
            return;
        }

        var anterior = producto.Existencia;
        var nueva = tipo switch
        {
            TipoMovimientoInventario.Entrada or TipoMovimientoInventario.Devolucion => anterior + cantidad,
            _ => anterior - cantidad
        };

        producto.Existencia = nueva;
        db.MovimientosInventario.Add(new RPE.Web.Modelos.Entidades.MovimientoInventario
        {
            ProductoId = producto.Id,
            Tipo = tipo,
            Cantidad = cantidad,
            ExistenciaAnterior = anterior,
            ExistenciaPosterior = nueva,
            Motivo = _txtMotivo.Text.Trim(),
            UsuarioId = Sesion.UsuarioId,
            DocumentoRelacionado = "AJUSTE"
        });

        await db.SaveChangesAsync();
        await Auditor.RegistrarAsync("Acciones", "Inventario", "Movimiento", null,
            $"Ajuste {tipo} de {cantidad} '{producto.Nombre}' ({anterior} → {nueva}).");

        DialogResult = DialogResult.OK;
        Close();
    }
}