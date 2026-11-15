using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

/// <summary>
/// Formulario para gestionar cuentas abiertas / apartados pendientes de cobro.
/// Permite ver, continuar o cancelar ventas en estado Pendiente.
/// </summary>
public sealed class FormCuentasAbiertas : Form
{
    private readonly DataGridView _grid = new();
    private readonly Label _lblResumen = new();

    // Resultado: venta seleccionada para continuar cobro en POS
    public int? VentaSeleccionadaId { get; private set; }

    private sealed class FilaCuenta
    {
        public int    Id          { get; set; }
        public string Folio       { get; set; } = "";
        public string Fecha       { get; set; } = "";
        public string Cliente     { get; set; } = "";
        public decimal Subtotal   { get; set; }
        public decimal Descuento  { get; set; }
        public decimal Total      { get; set; }
        public int NumArticulos   { get; set; }
        public string Usuario     { get; set; } = "";
        public string Observaciones { get; set; } = "";
    }

    public FormCuentasAbiertas()
    {
        Text = "Cuentas Abiertas y Apartados Pendientes  RPE";
        Width = 960;
        Height = 560;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        // Toolbar
        var toolbar = new ToolStrip();

        var btnRefrescar = new ToolStripButton("?? Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnContinuar = new ToolStripButton("? Continuar Cobro")
        {
            BackColor = Color.FromArgb(22, 163, 74),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };
        btnContinuar.Click += (_, _) => ContinuarCobro();
        toolbar.Items.Add(btnContinuar);

        var btnCancelar = new ToolStripButton("? Cancelar Apartado")
        {
            Enabled = Sesion.TienePermiso("ventas.anular")
        };
        btnCancelar.Click += async (_, _) => await CancelarApartadoAsync();
        toolbar.Items.Add(btnCancelar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnVerPdf = new ToolStripButton("?? Ver PDF de Factura");
        btnVerPdf.Click += async (_, _) => await VerPdfAsync();
        toolbar.Items.Add(btnVerPdf);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        // Grid
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.RowTemplate.Height = 34;

        // Estilo cabecera
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _grid.ColumnHeadersHeight = 38;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Folio",       DataPropertyName = "Folio",       FillWeight = 13 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha",       DataPropertyName = "Fecha",       FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cliente",     DataPropertyName = "Cliente",     FillWeight = 26 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Artículos",   DataPropertyName = "NumArticulos", FillWeight = 8,  DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Subtotal",   DataPropertyName = "Subtotal",    FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Descuento",  DataPropertyName = "Descuento",   FillWeight = 10, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total",      DataPropertyName = "Total",       FillWeight = 11, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Cajero",     DataPropertyName = "Usuario",     FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Observaciones", DataPropertyName = "Observaciones", FillWeight = 20 });

        // Colorear filas
        _grid.RowPrePaint += (_, e) =>
        {
            if (e.RowIndex >= 0)
                _grid.Rows[e.RowIndex].DefaultCellStyle.BackColor =
                    e.RowIndex % 2 == 0 ? Color.White : Color.FromArgb(241, 245, 249);
        };

        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ContinuarCobro(); };

        Controls.Add(_grid);

        // Panel resumen inferior
        var pnlResumen = new Panel { Dock = DockStyle.Bottom, Height = 38, BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(10, 8, 10, 0) };
        _lblResumen.Dock = DockStyle.Fill;
        _lblResumen.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _lblResumen.ForeColor = Color.FromArgb(21, 101, 192);
        _lblResumen.TextAlign = ContentAlignment.MiddleLeft;
        pnlResumen.Controls.Add(_lblResumen);
        Controls.Add(pnlResumen);

        Controls.Add(toolbar);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        using var db = BaseDatos.Crear();
        var ventas = await db.Ventas
            .Include(v => v.Cliente)
            .Include(v => v.Usuario)
            .Include(v => v.Detalles)
            .Where(v => v.Estado == EstadoDocumento.Pendiente)
            .OrderByDescending(v => v.Fecha)
            .ToListAsync();

        var filas = ventas.Select(v => new FilaCuenta
        {
            Id           = v.Id,
            Folio        = v.Codigo,
            Fecha        = v.Fecha.ToString("dd/MM/yyyy HH:mm"),
            Cliente      = v.Cliente?.Nombre ?? "Consumidor Final",
            Subtotal     = v.Subtotal,
            Descuento    = v.Descuento,
            Total        = v.Total,
            NumArticulos = v.Detalles.Count,
            Usuario      = v.Usuario?.NombreUsuario ?? "-",
            Observaciones = v.Observaciones
        }).ToList();

        _grid.DataSource = filas;

        var totalPendiente = ventas.Sum(v => v.Total);
        _lblResumen.Text = $"Total de apartados pendientes: {ventas.Count}   |   Monto total pendiente de cobro: ${totalPendiente:N2}";
    }

    private void ContinuarCobro()
    {
        if (_grid.CurrentRow?.DataBoundItem is not FilaCuenta fila) return;
        VentaSeleccionadaId = fila.Id;
        DialogResult = DialogResult.OK;
        Close();
    }

    private async Task CancelarApartadoAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not FilaCuenta fila) return;

        var confirmar = MessageBox.Show(
            $"¿Desea cancelar el apartado {fila.Folio} de {fila.Cliente} por ${fila.Total:N2}?\n\nSe restaurará el inventario de los artículos reservados.",
            "Confirmar Cancelación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirmar != DialogResult.Yes) return;

        try
        {
            using var db = BaseDatos.Crear();
            var venta = await db.Ventas
                .Include(v => v.Detalles)
                .FirstOrDefaultAsync(v => v.Id == fila.Id);
            if (venta == null) return;

            // Restaurar inventario
            foreach (var det in venta.Detalles)
            {
                var prod = await db.Productos.FindAsync(det.ProductoId);
                if (prod != null)
                {
                    var stockAnt = prod.Existencia;
                    prod.Existencia += det.Cantidad;
                    db.MovimientosInventario.Add(new Web.Modelos.Entidades.MovimientoInventario
                    {
                        ProductoId          = prod.Id,
                        Tipo                = Web.Modelos.Enumerados.TipoMovimientoInventario.Entrada,
                        Cantidad            = det.Cantidad,
                        ExistenciaAnterior  = stockAnt,
                        ExistenciaPosterior = prod.Existencia,
                        Fecha               = DateTime.Now,
                        UsuarioId           = Sesion.UsuarioId,
                        Motivo              = $"Cancelación de apartado #{venta.Codigo}",
                        DocumentoRelacionado = venta.Codigo
                    });
                }
            }

            venta.Estado          = EstadoDocumento.Anulada;
            venta.FechaAnulacion  = DateTime.Now;
            venta.AnuladaPorId    = Sesion.UsuarioId;
            venta.MotivoAnulacion = "Apartado cancelado manualmente desde gestión de cuentas.";

            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("Ventas", "Ventas", "Cancelar", venta.Id,
                $"Canceló apartado '{venta.Codigo}' de {fila.Cliente} por ${venta.Total:N2}.");

            MessageBox.Show($"Apartado {fila.Folio} cancelado exitosamente. El inventario fue restaurado.", "Cancelado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cancelar apartado: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task VerPdfAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not FilaCuenta fila) return;
        try
        {
            using var db = BaseDatos.Crear();
            var venta = await db.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Include(v => v.Detalles).ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(v => v.Id == fila.Id);
            if (venta == null) return;
            ServicioPdf.GenerarYAbrirFactura(venta, this);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al generar PDF: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
