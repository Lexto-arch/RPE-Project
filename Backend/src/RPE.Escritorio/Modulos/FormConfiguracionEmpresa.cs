using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Entidades;

namespace RPE.Escritorio.Modulos;

public sealed class FormConfiguracionEmpresa : Form
{
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtNIT = new();
    private readonly TextBox _txtTelefono = new();
    private readonly TextBox _txtCorreo = new();
    private readonly TextBox _txtDireccion = new();
    private readonly TextBox _txtMoneda = new();
    private readonly TextBox _txtSimboloMoneda = new();
    private readonly NumericUpDown _numImpuesto = new() { Minimum = 0, Maximum = 100, DecimalPlaces = 2, Value = 13m };
    private readonly TextBox _txtPrefijoFactura = new();
    private readonly NumericUpDown _numCorrelativoFactura = new() { Minimum = 1, Maximum = 9999999, Value = 1 };
    private readonly TextBox _txtPrefijoTicket = new();
    private readonly NumericUpDown _numCorrelativoTicket = new() { Minimum = 1, Maximum = 9999999, Value = 1 };
    private readonly Label _lblEstado = new();

    public FormConfiguracionEmpresa()
    {
        Text = "Configuración Empresarial — RPE";
        Width = 650;
        Height = 580;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 9.5F);

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 12,
            Padding = new Padding(16)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AgregarFila(string etiqueta, Control control)
        {
            var lbl = new Label { Text = etiqueta, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 0, 6) };
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 4, 0, 4);
            panel.Controls.Add(lbl);
            panel.Controls.Add(control);
        }

        AgregarFila("Nombre de la Empresa *:", _txtNombre);
        AgregarFila("NIT / Identificación Fiscal:", _txtNIT);
        AgregarFila("Teléfono de Contacto:", _txtTelefono);
        AgregarFila("Correo de la Empresa:", _txtCorreo);
        AgregarFila("Dirección Comercial:", _txtDireccion);
        AgregarFila("Código de Moneda (ej. USD):", _txtMoneda);
        AgregarFila("Símbolo de Moneda (ej. $):", _txtSimboloMoneda);
        AgregarFila("Tasa IVA / Impuesto (%):", _numImpuesto);
        AgregarFila("Prefijo de Facturas:", _txtPrefijoFactura);
        AgregarFila("Correlativo Siguiente Factura:", _numCorrelativoFactura);
        AgregarFila("Prefijo de Tickets:", _txtPrefijoTicket);
        AgregarFila("Correlativo Siguiente Ticket:", _numCorrelativoTicket);

        _lblEstado.ForeColor = Color.DarkGreen;
        _lblEstado.AutoSize = true;
        _lblEstado.Dock = DockStyle.Bottom;
        Controls.Add(_lblEstado);

        var pnlBotones = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 46,
            Padding = new Padding(8)
        };
        var btnGuardar = new Button
        {
            Text = "💾 Guardar Configuración",
            Size = new Size(180, 32),
            BackColor = Color.FromArgb(33, 150, 243),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCerrar = new Button { Text = "Cerrar", Size = new Size(90, 32), DialogResult = DialogResult.Cancel };
        pnlBotones.Controls.Add(btnCerrar);
        pnlBotones.Controls.Add(btnGuardar);

        Controls.Add(panel);
        Controls.Add(pnlBotones);

        Shown += async (_, _) => await CargarAsync();
    }

    private async Task CargarAsync()
    {
        try
        {
            using var db = BaseDatos.Crear();
            var emp = await db.Empresa.FirstOrDefaultAsync();
            if (emp != null)
            {
                _txtNombre.Text = emp.Nombre;
                _txtNIT.Text = emp.NIT;
                _txtTelefono.Text = emp.Telefono;
                _txtCorreo.Text = emp.Correo;
                _txtDireccion.Text = emp.Direccion;
                _txtMoneda.Text = emp.Moneda;
                _txtSimboloMoneda.Text = emp.SimboloMoneda;
                _numImpuesto.Value = emp.ImpuestoPorcentaje;
                _txtPrefijoFactura.Text = emp.PrefijoFactura;
                _numCorrelativoFactura.Value = emp.CorrelativoFactura;
                _txtPrefijoTicket.Text = emp.PrefijoTicket;
                _numCorrelativoTicket.Value = emp.CorrelativoTicket;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cargar configuración: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task GuardarAsync()
    {
        var nombre = _txtNombre.Text.Trim();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            MessageBox.Show("El nombre de la empresa es obligatorio.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            using var db = BaseDatos.Crear();
            var emp = await db.Empresa.FirstOrDefaultAsync();
            if (emp == null)
            {
                emp = new Empresa { Nombre = nombre };
                db.Empresa.Add(emp);
            }

            emp.Nombre = nombre;
            emp.NIT = _txtNIT.Text.Trim();
            emp.Telefono = _txtTelefono.Text.Trim();
            emp.Correo = _txtCorreo.Text.Trim();
            emp.Direccion = _txtDireccion.Text.Trim();
            emp.Moneda = _txtMoneda.Text.Trim();
            emp.SimboloMoneda = _txtSimboloMoneda.Text.Trim();
            emp.ImpuestoPorcentaje = _numImpuesto.Value;
            emp.PrefijoFactura = _txtPrefijoFactura.Text.Trim();
            emp.CorrelativoFactura = (int)_numCorrelativoFactura.Value;
            emp.PrefijoTicket = _txtPrefijoTicket.Text.Trim();
            emp.CorrelativoTicket = (int)_numCorrelativoTicket.Value;

            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Configuración", "Empresa", "Empresa", emp.Id, $"Actualizó configuración de la empresa '{emp.Nombre}'.");

            _lblEstado.Text = "✅ ¡Configuración guardada exitosamente!";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al guardar configuración: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
