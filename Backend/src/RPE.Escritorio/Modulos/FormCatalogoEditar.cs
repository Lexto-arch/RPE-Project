using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;

namespace RPE.Escritorio.Modulos;

public sealed class FormCatalogoEditar : Form
{
    private readonly TipoCatalogo _tipo;
    private readonly int? _id;
    private readonly TextBox _txtCodigo = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtDescripcion = new();
    private readonly Label _lblMensaje = new();

    public FormCatalogoEditar(TipoCatalogo tipo, int? id)
    {
        _tipo = tipo;
        _id = id;
        Text = id.HasValue ? $"Editar {NombreSingular(tipo)}" : $"Nueva {NombreSingular(tipo)}";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(480, 240);
        Font = new Font("Segoe UI", 9.5F);

        var y = 20;
        y = AgregarCampo(y, "Código *", _txtCodigo);
        y = AgregarCampo(y, "Nombre *", _txtNombre);
        var etiquetaDescripcion = _tipo == TipoCatalogo.UnidadMedida ? "Símbolo" : "Descripción";
        y = AgregarCampo(y, etiquetaDescripcion + (_tipo == TipoCatalogo.Marca ? " (no aplica)" : ""), _txtDescripcion,
            habilitar: _tipo != TipoCatalogo.Marca);

        var btnCancelar = new Button { Text = "Cancelar", Size = new Size(100, 32), Location = new Point(232, 180), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat };
        Controls.Add(btnCancelar);

        var btnGuardar = new Button
        {
            Text = "Guardar",
            Size = new Size(100, 32),
            Location = new Point(340, 180),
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
        _lblMensaje.Location = new Point(24, 188);
        Controls.Add(_lblMensaje);
    }

    private static string NombreSingular(TipoCatalogo tipo) => tipo switch
    {
        TipoCatalogo.Categoria => "categoría",
        TipoCatalogo.Marca => "marca",
        _ => "unidad de medida"
    };

    private int AgregarCampo(int y, string etiqueta, Control control, bool habilitar = true)
    {
        var lbl = new Label { Text = etiqueta, Location = new Point(24, y), AutoSize = true };
        control.Location = new Point(24, y + 22);
        control.Size = new Size(424, 25);
        control.Enabled = habilitar;
        Controls.Add(lbl);
        Controls.Add(control);
        return y + 40;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!_id.HasValue)
        {
            return;
        }

        using var db = BaseDatos.Crear();
        switch (_tipo)
        {
            case TipoCatalogo.Categoria:
                if (await db.Categorias.FindAsync(_id.Value) is { } c)
                {
                    _txtCodigo.Text = c.Codigo;
                    _txtNombre.Text = c.Nombre;
                    _txtDescripcion.Text = c.Descripcion;
                }
                break;
            case TipoCatalogo.Marca:
                if (await db.Marcas.FindAsync(_id.Value) is { } m)
                {
                    _txtCodigo.Text = m.Codigo;
                    _txtNombre.Text = m.Nombre;
                }
                break;
            default:
                if (await db.UnidadesMedida.FindAsync(_id.Value) is { } u)
                {
                    _txtCodigo.Text = u.Codigo;
                    _txtNombre.Text = u.Nombre;
                    _txtDescripcion.Text = u.Simbolo;
                }
                break;
        }
    }

    private async Task GuardarAsync()
    {
        _lblMensaje.Text = "";
        var codigo = _txtCodigo.Text?.Trim().ToUpper() ?? "";
        var nombre = _txtNombre.Text?.Trim() ?? "";
        var descripcion = _txtDescripcion.Text?.Trim() ?? "";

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
        bool nombreDuplicado = _tipo switch
        {
            TipoCatalogo.Categoria => await db.Categorias.AnyAsync(x => x.Nombre == nombre && x.Id != (_id ?? 0)),
            TipoCatalogo.Marca => await db.Marcas.AnyAsync(x => x.Nombre == nombre && x.Id != (_id ?? 0)),
            _ => await db.UnidadesMedida.AnyAsync(x => x.Nombre == nombre && x.Id != (_id ?? 0))
        };

        if (nombreDuplicado)
        {
            _lblMensaje.Text = $"Ya existe {NombreSingular(_tipo)} con ese nombre.";
            _txtNombre.Focus();
            return;
        }

        switch (_tipo)
        {
            case TipoCatalogo.Categoria:
                if (_id.HasValue)
                {
                    var c = await db.Categorias.FindAsync(_id.Value);
                    if (c == null)
                    {
                        return;
                    }

                    c.Codigo = codigo;
                    c.Nombre = nombre;
                    c.Descripcion = descripcion;
                }
                else
                {
                    db.Categorias.Add(new RPE.Web.Modelos.Entidades.Categoria { Codigo = codigo, Nombre = nombre, Descripcion = descripcion });
                }
                break;

            case TipoCatalogo.Marca:
                if (_id.HasValue)
                {
                    var m = await db.Marcas.FindAsync(_id.Value);
                    if (m == null)
                    {
                        return;
                    }

                    m.Codigo = codigo;
                    m.Nombre = nombre;
                }
                else
                {
                    db.Marcas.Add(new RPE.Web.Modelos.Entidades.Marca { Codigo = codigo, Nombre = nombre });
                }
                break;

            default:
                if (_id.HasValue)
                {
                    var u = await db.UnidadesMedida.FindAsync(_id.Value);
                    if (u == null)
                    {
                        return;
                    }

                    u.Codigo = codigo;
                    u.Nombre = nombre;
                    u.Simbolo = descripcion;
                }
                else
                {
                    db.UnidadesMedida.Add(new RPE.Web.Modelos.Entidades.UnidadMedida { Codigo = codigo, Nombre = nombre, Simbolo = descripcion });
                }
                break;
        }

        await db.SaveChangesAsync();
        DialogResult = DialogResult.OK;
        Close();
    }
}