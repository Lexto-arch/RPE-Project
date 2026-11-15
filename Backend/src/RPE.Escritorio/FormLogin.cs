using RPE.Escritorio.Servicios;

namespace RPE.Escritorio;

public sealed class FormLogin : Form
{
    private readonly TextBox _txtUsuario = new();
    private readonly TextBox _txtContrasena = new();
    private readonly Label _lblMensaje = new();
    private readonly Button _btnIngresar = new();
    private readonly Button _btnSalir = new();

    public FormLogin()
    {
        Text = "Iniciar sesión — RPE";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(430, 280);
        AcceptButton = _btnIngresar;
        CancelButton = _btnSalir;
        Font = new Font("Segoe UI", 9.5F);

        var lblTitulo = new Label
        {
            Text = "RPE — Recursos, Personal y Empresa",
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(22, 18)
        };
        Controls.Add(lblTitulo);

        var lblSubtitulo = new Label
        {
            Text = "Ingrese sus credenciales para continuar.",
            ForeColor = Color.DimGray,
            AutoSize = true,
            Location = new Point(24, 48)
        };
        Controls.Add(lblSubtitulo);

        _lblMensaje.ForeColor = Color.Firebrick;
        _lblMensaje.AutoSize = true;
        _lblMensaje.Location = new Point(24, 222);
        Controls.Add(_lblMensaje);

        _txtUsuario.Location = new Point(24, 98);
        _txtUsuario.Size = new Size(382, 25);
        Controls.Add(_txtUsuario);

        var lblUsuario = new Label
        {
            Text = "Usuario o correo",
            Location = new Point(24, 74),
            AutoSize = true
        };
        Controls.Add(lblUsuario);

        _txtContrasena.Location = new Point(24, 156);
        _txtContrasena.Size = new Size(382, 25);
        _txtContrasena.UseSystemPasswordChar = true;
        Controls.Add(_txtContrasena);

        var lblContrasena = new Label
        {
            Text = "Contraseña",
            Location = new Point(24, 132),
            AutoSize = true
        };
        Controls.Add(lblContrasena);

        _btnIngresar.Text = "Ingresar";
        _btnIngresar.Size = new Size(120, 34);
        _btnIngresar.Location = new Point(286, 196);
        _btnIngresar.BackColor = Color.FromArgb(33, 150, 243);
        _btnIngresar.ForeColor = Color.White;
        _btnIngresar.FlatStyle = FlatStyle.Flat;
        _btnIngresar.Click += async (_, _) => await IngresarAsync();
        Controls.Add(_btnIngresar);

        _btnSalir.Text = "Salir";
        _btnSalir.Size = new Size(90, 34);
        _btnSalir.Location = new Point(190, 196);
        _btnSalir.FlatStyle = FlatStyle.Flat;
        _btnSalir.Click += (_, _) => Close();
        Controls.Add(_btnSalir);

        var lblAyuda = new Label
        {
            Text = "💡 Acceso inicial: Usuario: admin  |  Contraseña: Admin123!",
            ForeColor = Color.FromArgb(0, 102, 204),
            Font = new Font("Segoe UI", 8.5F),
            AutoSize = true,
            Location = new Point(24, 235)
        };
        Controls.Add(lblAyuda);

        _txtUsuario.Text = "admin";
        Shown += (_, _) => _txtContrasena.Focus();
    }

    private async Task IngresarAsync()
    {
        _lblMensaje.Text = "";
        _btnIngresar.Enabled = false;

        try
        {
            var resultado = await Autenticacion.IniciarSesionAsync(_txtUsuario.Text, _txtContrasena.Text);
            if (!resultado.Exitoso)
            {
                _lblMensaje.Text = resultado.Mensaje;
                _txtContrasena.SelectAll();
                _txtContrasena.Focus();
                return;
            }

            if (resultado.DebeCambiarContrasena)
            {
                using (var f = new FormCambiarContrasena())
                {
                    if (f.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }
                }
            }

            Hide();
            using (var principal = new FormPrincipal())
            {
                principal.ShowDialog(this);
            }

            await Autenticacion.RegistrarSesionCerradaAsync();
            Close();
        }
        finally
        {
            _btnIngresar.Enabled = true;
        }
    }
}