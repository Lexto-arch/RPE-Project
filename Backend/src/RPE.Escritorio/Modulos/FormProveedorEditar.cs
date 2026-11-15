using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;

namespace RPE.Escritorio.Modulos;

public sealed class FormProveedorEditar : Form
{
    private readonly int? _proveedorId;
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtEmpresa = new();
    private readonly TextBox _txtContacto = new();
    private readonly TextBox _txtNit = new();
    private readonly TextBox _txtTelefono = new();
    private readonly TextBox _txtCorreo = new();
    private readonly TextBox _txtDireccion = new();
    private readonly TextBox _txtCondiciones = new();
    private readonly Label _lblMensaje = new();

    public FormProveedorEditar(int? proveedorId)
    {
        _proveedorId = proveedorId;
        Text = proveedorId.HasValue ? "Editar proveedor" : "Nuevo proveedor";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(480, 400);
        Font = new Font("Segoe UI", 9.5F);

        var y = 20;
        y = AgregarCampo(y, "Código *", _txtCodigo);
        y = AgregarCampo(y, "Empresa *", _txtEmpresa);
        y = AgregarCampo(y, "Contacto", _txtContacto);
        y = AgregarCampo(y, "NIT", _txtNit);
        y = AgregarCampo(y, "Teléfono", _txtTelefono);
        y = AgregarCampo(y, "Correo", _txtCorreo);
        y = AgregarCampo(y, "Dirección", _txtDireccion);
        y = AgregarCampo(y, "Condiciones de pago", _txtCondiciones);

        var btnCancelar = new Button { Text = "Cancelar", Size = new Size(100, 32), Location = new Point(272, y + 4), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat };
        Controls.Add(btnCancelar);

        var btnGuardar = new Button
        {
            Text = "Guardar",
            Size = new Size(100, 32),
            Location = new Point(380, y + 4),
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
        _lblMensaje.Location = new Point(24, y + 10);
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
        if (!_proveedorId.HasValue)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        var proveedor = await db.Proveedores.FindAsync(_proveedorId.Value);
        if (proveedor == null)
        {
            return;
        }

        _txtCodigo.Text = proveedor.Codigo;
        _txtEmpresa.Text = proveedor.Empresa;
        _txtContacto.Text = proveedor.Contacto;
        _txtNit.Text = proveedor.NIT;
        _txtTelefono.Text = proveedor.Telefono;
        _txtCorreo.Text = proveedor.Correo;
        _txtDireccion.Text = proveedor.Direccion;
        _txtCondiciones.Text = proveedor.CondicionesPago;
    }

    private async Task GuardarAsync()
    {
        _lblMensaje.Text = "";
        var codigo = _txtCodigo.Text?.Trim().ToUpper() ?? "";
        var empresa = _txtEmpresa.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(codigo))
        {
            _lblMensaje.Text = "El código es obligatorio.";
            _txtCodigo.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(empresa))
        {
            _lblMensaje.Text = "La empresa es obligatoria.";
            _txtEmpresa.Focus();
            return;
        }

        using var db = BaseDatos.Crear();
        if (await db.Proveedores.AnyAsync(p => p.Empresa == empresa && p.Id != (_proveedorId ?? 0)))
        {
            _lblMensaje.Text = "Ya existe un proveedor con ese nombre.";
            _txtEmpresa.Focus();
            return;
        }

        if (_proveedorId.HasValue)
        {
            var proveedor = await db.Proveedores.FindAsync(_proveedorId.Value);
            if (proveedor == null)
            {
                return;
            }

            proveedor.Codigo = codigo;
            proveedor.Empresa = empresa;
            proveedor.Contacto = _txtContacto.Text?.Trim() ?? "";
            proveedor.NIT = _txtNit.Text?.Trim() ?? "";
            proveedor.Telefono = _txtTelefono.Text?.Trim() ?? "";
            proveedor.Correo = _txtCorreo.Text?.Trim() ?? "";
            proveedor.Direccion = _txtDireccion.Text?.Trim() ?? "";
            proveedor.CondicionesPago = _txtCondiciones.Text?.Trim() ?? "";
            await db.SaveChangesAsync();
        }
        else
        {
            db.Proveedores.Add(new RPE.Web.Modelos.Entidades.Proveedor
            {
                Codigo = codigo,
                Empresa = empresa,
                Contacto = _txtContacto.Text?.Trim() ?? "",
                NIT = _txtNit.Text?.Trim() ?? "",
                Telefono = _txtTelefono.Text?.Trim() ?? "",
                Correo = _txtCorreo.Text?.Trim() ?? "",
                Direccion = _txtDireccion.Text?.Trim() ?? "",
                CondicionesPago = _txtCondiciones.Text?.Trim() ?? ""
            });
            await db.SaveChangesAsync();
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}