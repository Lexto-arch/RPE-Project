using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;

namespace RPE.Escritorio.Modulos;

public sealed class FormClienteEditar : Form
{
    private readonly int? _clienteId;
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtDuiNit = new();
    private readonly TextBox _txtTelefono = new();
    private readonly TextBox _txtCorreo = new();
    private readonly TextBox _txtDireccion = new();
    private readonly ComboBox _cmbTipo = new();
    private readonly Label _lblMensaje = new();

    public FormClienteEditar(int? clienteId)
    {
        _clienteId = clienteId;
        Text = clienteId.HasValue ? "Editar cliente" : "Nuevo cliente";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(480, 420);
        Font = new Font("Segoe UI", 9.5F);

        var y = 20;
        y = AgregarCampo(y, "Código *", _txtCodigo);
        y = AgregarCampo(y, "Nombre *", _txtNombre);
        y = AgregarCampo(y, "DUI/NIT", _txtDuiNit);
        y = AgregarCampo(y, "Teléfono", _txtTelefono);
        y = AgregarCampo(y, "Correo", _txtCorreo);

        var lblTipo = new Label { Text = "Tipo de cliente", Location = new Point(24, y), AutoSize = true };
        _cmbTipo.Location = new Point(24, y + 22);
        _cmbTipo.Size = new Size(424, 26);
        _cmbTipo.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTipo.Items.AddRange(new object[] { "Consumidor Final", "Empresa", "Mayorista", "Gobierno" });
        Controls.Add(lblTipo);
        Controls.Add(_cmbTipo);
        y += 40;

        var lblDireccion = new Label { Text = "Dirección", Location = new Point(24, y), AutoSize = true };
        Controls.Add(lblDireccion);
        _txtDireccion.Location = new Point(24, y + 22);
        _txtDireccion.Size = new Size(424, 25);
        Controls.Add(_txtDireccion);
        y += 52;

        var btnCancelar = new Button { Text = "Cancelar", Size = new Size(100, 32), Location = new Point(272, y), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat };
        Controls.Add(btnCancelar);

        var btnGuardar = new Button
        {
            Text = "Guardar",
            Size = new Size(100, 32),
            Location = new Point(380, y),
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        Controls.Add(btnGuardar);
        CancelButton = btnCancelar;
        AcceptButton = btnGuardar;

        _lblMensaje.ForeColor = Color.Firebrick;
        _lblMensaje.AutoSize = true;
        _lblMensaje.Location = new Point(24, y + 6);
        Controls.Add(_lblMensaje);
    }

    private int AgregarCampo(int y, string etiqueta, Control control)
    {
        var lbl = new Label { Text = etiqueta, Location = new Point(24, y), AutoSize = true };
        control.Location = new Point(24, y + 22);
        control.Size = new Size(424, 25);
        Controls.Add(lbl);
        Controls.Add(control);
        return y + 40;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!_clienteId.HasValue)
        {
            await AsignarCodigoAsync();
            _cmbTipo.SelectedIndex = 0;
            return;
        }

        using var db = BaseDatos.Crear();
        var cliente = await db.Clientes.FindAsync(_clienteId.Value);
        if (cliente == null)
        {
            return;
        }

        _txtCodigo.Text = cliente.Codigo;
        _txtNombre.Text = cliente.Nombre;
        _txtDuiNit.Text = cliente.DuiNit;
        _txtTelefono.Text = cliente.Telefono;
        _txtCorreo.Text = cliente.Correo;
        _txtDireccion.Text = cliente.Direccion;
        var indiceTipo = _cmbTipo.Items.IndexOf(cliente.TipoCliente);
        _cmbTipo.SelectedIndex = indiceTipo >= 0 ? indiceTipo : 0;
    }

    private async Task AsignarCodigoAsync()
    {
        using var db = BaseDatos.Crear();
        var ultimo = await db.Clientes.OrderByDescending(c => c.Id).Select(c => c.Codigo).FirstOrDefaultAsync();
        var num = 1;
        if (!string.IsNullOrWhiteSpace(ultimo))
        {
            int.TryParse(ultimo.Split('-').LastOrDefault(), out num);
        }

        _txtCodigo.Text = $"CLI-{num:D3}";
    }

    private async Task GuardarAsync()
    {
        _lblMensaje.Text = "";
        var codigo = _txtCodigo.Text?.Trim().ToUpper() ?? "";
        var nombre = _txtNombre.Text?.Trim() ?? "";
        var duiNit = _txtDuiNit.Text?.Trim() ?? "";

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

        using var db = BaseDatos.Crear();
        if (await db.Clientes.AnyAsync(c => c.Nombre == nombre && c.Id != (_clienteId ?? 0)))
        {
            _lblMensaje.Text = "Ya existe un cliente con ese nombre.";
            _txtNombre.Focus();
            return;
        }

        if (!string.IsNullOrWhiteSpace(duiNit) && await db.Clientes.AnyAsync(c => c.DuiNit == duiNit && c.Id != (_clienteId ?? 0)))
        {
            _lblMensaje.Text = "Ya existe un cliente con ese DUI/NIT.";
            _txtDuiNit.Focus();
            return;
        }

        var tipo = _cmbTipo.SelectedItem?.ToString() ?? "Consumidor Final";

        if (_clienteId.HasValue)
        {
            var cliente = await db.Clientes.FindAsync(_clienteId.Value);
            if (cliente == null)
            {
                return;
            }

            cliente.Codigo = codigo;
            cliente.Nombre = nombre;
            cliente.DuiNit = duiNit;
            cliente.Telefono = _txtTelefono.Text?.Trim() ?? "";
            cliente.Correo = _txtCorreo.Text?.Trim() ?? "";
            cliente.Direccion = _txtDireccion.Text?.Trim() ?? "";
            cliente.TipoCliente = tipo;

            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Acciones", "Ventas", "Cliente", cliente.Id, $"Cliente '{cliente.Nombre}' actualizado.");
        }
        else
        {
            var cliente = new RPE.Web.Modelos.Entidades.Cliente
            {
                Codigo = codigo,
                Nombre = nombre,
                DuiNit = duiNit,
                Telefono = _txtTelefono.Text?.Trim() ?? "",
                Correo = _txtCorreo.Text?.Trim() ?? "",
                Direccion = _txtDireccion.Text?.Trim() ?? "",
                TipoCliente = tipo
            };

            db.Clientes.Add(cliente);
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Acciones", "Ventas", "Cliente", cliente.Id, $"Cliente '{cliente.Nombre}' creado.");
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}