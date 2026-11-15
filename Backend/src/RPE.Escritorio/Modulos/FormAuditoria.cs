using System.Text;
using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;

namespace RPE.Escritorio.Modulos;

public sealed class FormAuditoria : Form
{
    private readonly DateTimePicker _dtpDesde = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-7) };
    private readonly DateTimePicker _dtpHasta = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
    private readonly ToolStripTextBox _txtBuscar = new();
    private readonly ToolStripComboBox _cmbModulo = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _txtDetalle = new();

    private sealed class Fila
    {
        public int Id { get; set; }
        public string Fecha { get; set; } = "";
        public string Usuario { get; set; } = "";
        public string Accion { get; set; } = "";
        public string Modulo { get; set; } = "";
        public string Entidad { get; set; } = "";
        public string RegistroId { get; set; } = "";
        public string IP { get; set; } = "";
        public string Detalle { get; set; } = "";
        public string ValorAnterior { get; set; } = "";
        public string ValorNuevo { get; set; } = "";
    }

    public FormAuditoria()
    {
        Text = "Registro de Auditoría y Trazabilidad del Sistema";
        Width = 1050;
        Height = 600;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        var toolbar = new ToolStrip();

        toolbar.Items.Add(new ToolStripLabel("Desde:"));
        toolbar.Items.Add(new ToolStripControlHost(_dtpDesde));

        toolbar.Items.Add(new ToolStripLabel("Hasta:"));
        toolbar.Items.Add(new ToolStripControlHost(_dtpHasta));

        _cmbModulo.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbModulo.Items.AddRange(new object[] { "Todos los módulos", "Seguridad", "Ventas", "Inventario", "Compras", "RRHH", "Caja", "Configuración" });
        _cmbModulo.SelectedIndex = 0;
        toolbar.Items.Add(new ToolStripLabel("Módulo:"));
        toolbar.Items.Add(_cmbModulo);

        _txtBuscar.Width = 180;
        _txtBuscar.ToolTipText = "Buscar por usuario o detalle...";
        toolbar.Items.Add(_txtBuscar);

        var btnBuscar = new ToolStripButton("🔍 Consultar");
        btnBuscar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnBuscar);

        var btnRefrescar = new ToolStripButton("🔄 Refrescar");
        btnRefrescar.Click += async (_, _) => await CargarAsync();
        toolbar.Items.Add(btnRefrescar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnExportar = new ToolStripButton("📥 Exportar a CSV");
        btnExportar.Click += (_, _) => ExportarCsv();
        toolbar.Items.Add(btnExportar);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 400
        };

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Color.White;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha / Hora", DataPropertyName = "Fecha", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Usuario", DataPropertyName = "Usuario", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Acción", DataPropertyName = "Accion", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Módulo", DataPropertyName = "Modulo", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Entidad", DataPropertyName = "Entidad", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Reg. ID", DataPropertyName = "RegistroId", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "IP", DataPropertyName = "IP", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Detalle", DataPropertyName = "Detalle", FillWeight = 28 });

        _grid.SelectionChanged += (_, _) => MostrarDetalleSeleccionado();

        split.Panel1.Controls.Add(_grid);

        var pnlInferior = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6) };
        var lblDetalle = new Label { Text = "Detalle completo de la operación / Registro de Cambios:", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        _txtDetalle.Dock = DockStyle.Fill;
        _txtDetalle.Multiline = true;
        _txtDetalle.ReadOnly = true;
        _txtDetalle.ScrollBars = ScrollBars.Vertical;
        _txtDetalle.Font = new Font("Consolas", 9F);
        pnlInferior.Controls.Add(_txtDetalle);
        pnlInferior.Controls.Add(lblDetalle);
        split.Panel2.Controls.Add(pnlInferior);

        Controls.Add(split);

        Shown += async (_, _) => await CargarAsync();
    }

    private async Task CargarAsync()
    {
        try
        {
            using var db = BaseDatos.Crear();
            var desde = _dtpDesde.Value.Date;
            var hasta = _dtpHasta.Value.Date.AddDays(1);

            var q = db.Auditorias.Where(a => a.Fecha >= desde && a.Fecha < hasta);

            var moduloSel = _cmbModulo.SelectedItem?.ToString();
            if (!string.IsNullOrWhiteSpace(moduloSel) && moduloSel != "Todos los módulos")
            {
                q = q.Where(a => a.Modulo == moduloSel);
            }

            var texto = _txtBuscar.Text.Trim();
            if (!string.IsNullOrWhiteSpace(texto))
            {
                q = q.Where(a => a.NombreUsuario.Contains(texto) ||
                                 a.Detalle.Contains(texto) ||
                                 a.Accion.Contains(texto) ||
                                 a.Entidad.Contains(texto));
            }

            var lista = await q.OrderByDescending(a => a.Fecha)
                .Take(500)
                .Select(a => new Fila
                {
                    Id = a.Id,
                    Fecha = a.Fecha.ToString("dd/MM/yyyy HH:mm:ss"),
                    Usuario = a.NombreUsuario,
                    Accion = a.Accion,
                    Modulo = a.Modulo,
                    Entidad = a.Entidad,
                    RegistroId = a.RegistroId.HasValue ? a.RegistroId.Value.ToString() : "-",
                    IP = a.IP,
                    Detalle = a.Detalle,
                    ValorAnterior = a.ValorAnterior,
                    ValorNuevo = a.ValorNuevo
                })
                .ToListAsync();

            _grid.DataSource = lista;
            MostrarDetalleSeleccionado();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al consultar auditoría: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void MostrarDetalleSeleccionado()
    {
        if (_grid.CurrentRow?.DataBoundItem is Fila f)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[AUDITORÍA #{f.Id}]");
            sb.AppendLine($"Fecha/Hora: {f.Fecha} | Usuario: {f.Usuario} | IP: {f.IP}");
            sb.AppendLine($"Módulo: {f.Modulo} | Entidad: {f.Entidad} | Registro ID: {f.RegistroId} | Acción: {f.Accion}");
            sb.AppendLine(new string('-', 70));
            sb.AppendLine($"Descripción: {f.Detalle}");
            if (!string.IsNullOrWhiteSpace(f.ValorAnterior))
            {
                sb.AppendLine($"Valor Anterior: {f.ValorAnterior}");
            }
            if (!string.IsNullOrWhiteSpace(f.ValorNuevo))
            {
                sb.AppendLine($"Valor Nuevo: {f.ValorNuevo}");
            }
            _txtDetalle.Text = sb.ToString();
        }
        else
        {
            _txtDetalle.Text = "";
        }
    }

    private void ExportarCsv()
    {
        if (_grid.DataSource is not List<Fila> lista || lista.Count == 0)
        {
            MessageBox.Show("No hay datos para exportar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "Archivo CSV (*.csv)|*.csv",
            FileName = $"Auditoria_RPE_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (sfd.ShowDialog(this) == DialogResult.OK)
        {
            var sb = new StringBuilder();
            sb.AppendLine("ID,Fecha,Usuario,Acción,Módulo,Entidad,RegistroId,IP,Detalle");
            foreach (var f in lista)
            {
                var det = f.Detalle.Replace("\"", "\"\"");
                sb.AppendLine($"{f.Id},\"{f.Fecha}\",\"{f.Usuario}\",\"{f.Accion}\",\"{f.Modulo}\",\"{f.Entidad}\",\"{f.RegistroId}\",\"{f.IP}\",\"{det}\"");
            }
            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("Reporte de auditoría exportado exitosamente.", "Exportación", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
