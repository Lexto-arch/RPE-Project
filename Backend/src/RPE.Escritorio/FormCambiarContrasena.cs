using RPE.Escritorio.Servicios;

namespace RPE.Escritorio;

public sealed class FormCambiarContrasena : Form
{
    private readonly TextBox _txtActual = new();
    private readonly TextBox _txtNueva = new();
    private readonly TextBox _txtConfirmar = new();
    private readonly Label _lblMensaje = new();

    public FormCambiarContrasena()
    {
        Text = "Cambiar contraseña";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(430, 300);
        Font = new Font("Segoe UI", 9.5F);

        var lblTitulo = new Label
        {
            Text = "Por seguridad debe cambiar su contraseña antes de continuar.",
            Location = new Point(24, 16),
            Size = new Size(382, 34),
            ForeColor = Color.FromArgb(120, 80, 0)
        };
        Controls.Add(lblTitulo);

        var lblActual = new Label { Text = "Contraseña actual", Location = new Point(24, 62), AutoSize = true };
        Controls.Add(lblActual);

        _txtActual.Location = new Point(24, 86);
        _txtActual.Size = new Size(382, 25);
        _txtActual.UseSystemPasswordChar = true;
        Controls.Add(_txtActual);

        var lblNueva = new Label { Text = "Nueva contraseña", Location = new Point(24, 122), AutoSize = true };
        Controls.Add(lblNueva);

        _txtNueva.Location = new Point(24, 146);
        _txtNueva.Size = new Size(382, 25);
        _txtNueva.UseSystemPasswordChar = true;
        Controls.Add(_txtNueva);

        var lblConfirmar = new Label { Text = "Confirmar nueva contraseña", Location = new Point(24, 182), AutoSize = true };
        Controls.Add(lblConfirmar);

        _txtConfirmar.Location = new Point(24, 206);
        _txtConfirmar.Size = new Size(382, 25);
        _txtConfirmar.UseSystemPasswordChar = true;
        Controls.Add(_txtConfirmar);

        _lblMensaje.ForeColor = Color.Firebrick;
        _lblMensaje.AutoSize = true;
        _lblMensaje.Location = new Point(24, 238);
        Controls.Add(_lblMensaje);

        var btnAceptar = new Button
        {
            Text = "Aceptar",
            Size = new Size(120, 34),
            Location = new Point(286, 256),
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnAceptar.Click += async (_, _) => await AceptarAsync();
        Controls.Add(btnAceptar);
        AcceptButton = btnAceptar;

        Shown += (_, _) => _txtActual.Focus();
    }

    private async Task AceptarAsync()
    {
        _lblMensaje.Text = "";
        var actual = _txtActual.Text;
        var nueva = _txtNueva.Text;
        var confirmar = _txtConfirmar.Text;

        if (string.IsNullOrEmpty(actual))
        {
            _lblMensaje.Text = "Ingrese su contraseña actual.";
            _txtActual.Focus();
            return;
        }

        if (nueva.Length < 8)
        {
            _lblMensaje.Text = "La nueva contraseña debe tener al menos 8 caracteres.";
            _txtNueva.Focus();
            return;
        }

        if (nueva == actual)
        {
            _lblMensaje.Text = "La nueva contraseña debe ser distinta a la actual.";
            _txtNueva.Focus();
            return;
        }

        if (nueva != confirmar)
        {
            _lblMensaje.Text = "La confirmación no coincide con la nueva contraseña.";
            _txtConfirmar.Focus();
            return;
        }

        if (!await Autenticacion.CambiarContrasenaAsync(actual, nueva))
        {
            _lblMensaje.Text = "La contraseña actual es incorrecta.";
            _txtActual.SelectAll();
            _txtActual.Focus();
            return;
        }

        MessageBox.Show(this, "Contraseña actualizada correctamente.", "RPE", MessageBoxButtons.OK, MessageBoxIcon.Information);
        DialogResult = DialogResult.OK;
        Close();
    }
}