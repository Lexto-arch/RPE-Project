using System.Text;
using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormReportes : Form
{
    private readonly ComboBox _cmbTipoReporte = new();
    private readonly DateTimePicker _dtpDesde = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-30) };
    private readonly DateTimePicker _dtpHasta = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
    private readonly DataGridView _grid = new();
    private readonly Label _lblResumen = new();

    public FormReportes()
    {
        Text = "Centro de Reportes y Estadísticas Empresariales — RPE";
        Width = 1100;
        Height = 650;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        var toolbar = new ToolStrip();

        _cmbTipoReporte.Width = 280;
        _cmbTipoReporte.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTipoReporte.Items.AddRange(new object[]
        {
            "💰 Ventas — Ventas por Período",
            "💰 Ventas — Ventas por Producto",
            "💰 Ventas — Ventas por Categoría",
            "💰 Ventas — Ventas por Método de Pago",
            "💰 Ventas — Ventas por Vendedor",
            "📦 Inventario — Existencias y Valorización",
            "📦 Inventario — Productos con Stock Bajo / Crítico",
            "📦 Inventario — Productos Sin Existencia",
            "📦 Inventario — Movimientos (Kardex General)",
            "📦 Inventario — Productos Más Vendidos",
            "👥 RRHH — Asistencia y Retrasos",
            "👥 RRHH — Permisos y Ausencias",
            "👥 RRHH — Solicitudes de Vacaciones",
            "👥 RRHH — Nómina de Salarios por Departamento",
            "💵 Caja — Historial de Aperturas y Cierres",
            "💵 Caja — Diferencias y Arqueos",
            "📊 POS — Reporte Semanal de Ventas"
        });
        _cmbTipoReporte.SelectedIndex = 0;

        toolbar.Items.Add(new ToolStripLabel("Reporte:"));
        toolbar.Items.Add(new ToolStripControlHost(_cmbTipoReporte));

        toolbar.Items.Add(new ToolStripLabel("Desde:"));
        toolbar.Items.Add(new ToolStripControlHost(_dtpDesde));

        toolbar.Items.Add(new ToolStripLabel("Hasta:"));
        toolbar.Items.Add(new ToolStripControlHost(_dtpHasta));

        var btnGenerar = new ToolStripButton("📊 Generar Reporte");
        btnGenerar.Click += async (_, _) => await GenerarReporteAsync();
        toolbar.Items.Add(btnGenerar);

        toolbar.Items.Add(new ToolStripSeparator());

        var btnExportar = new ToolStripButton("📥 Exportar a Excel (CSV)");
        btnExportar.Click += (_, _) => ExportarExcel();
        toolbar.Items.Add(btnExportar);

        var btnPdfSemanal = new ToolStripButton("🗓️ PDF Semanal");
        btnPdfSemanal.Click += async (_, _) => await ExportarPdfSemanalAsync();
        toolbar.Items.Add(btnPdfSemanal);

        toolbar.Dock = DockStyle.Top;
        Controls.Add(toolbar);

        var pnlResumen = new Panel { Dock = DockStyle.Bottom, Height = 36, Padding = new Padding(8), BackColor = Color.FromArgb(245, 247, 250) };
        _lblResumen.Dock = DockStyle.Fill;
        _lblResumen.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _lblResumen.ForeColor = Color.FromArgb(21, 101, 192);
        _lblResumen.TextAlign = ContentAlignment.MiddleLeft;
        pnlResumen.Controls.Add(_lblResumen);
        Controls.Add(pnlResumen);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Color.White;
        Controls.Add(_grid);

        Shown += async (_, _) => await GenerarReporteAsync();
    }

    private async Task GenerarReporteAsync()
    {
        try
        {
            using var db = BaseDatos.Crear();
            var desde = _dtpDesde.Value.Date;
            var hasta = _dtpHasta.Value.Date.AddDays(1);
            var desdeDateOnly = DateOnly.FromDateTime(desde);
            var hastaDateOnly = DateOnly.FromDateTime(hasta);
            var reporteIndex = _cmbTipoReporte.SelectedIndex;

            _grid.DataSource = null;
            _lblResumen.Text = "Generando reporte...";

            switch (reporteIndex)
            {
                case 0: // Ventas por Período
                {
                    var datos = await db.Ventas
                        .Include(v => v.Cliente)
                        .Include(v => v.Usuario)
                        .Where(v => v.Fecha >= desde && v.Fecha < hasta && v.Estado == EstadoDocumento.Completada)
                        .OrderByDescending(v => v.Fecha)
                        .Select(v => new
                        {
                            Fecha = v.Fecha.ToString("dd/MM/yyyy HH:mm"),
                            Documento = v.Codigo,
                            Cliente = v.Cliente != null ? v.Cliente.Nombre : "Consumidor Final",
                            MetodoPago = v.MetodoPago.ToString(),
                            Subtotal = v.Subtotal,
                            Descuento = v.Descuento,
                            Impuesto = v.Impuesto,
                            Total = v.Total,
                            Vendedor = v.Usuario != null ? v.Usuario.NombreUsuario : ""
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    var total = datos.Sum(x => x.Total);
                    _lblResumen.Text = $"Total Ventas Período: ${total:N2} | Registros: {datos.Count:N0}";
                    break;
                }

                case 1: // Ventas por Producto
                {
                    var datos = await db.DetallesVenta
                        .Include(d => d.Producto)
                        .Include(d => d.Venta)
                        .Where(d => d.Venta.Fecha >= desde && d.Venta.Fecha < hasta && d.Venta.Estado == EstadoDocumento.Completada)
                        .GroupBy(d => new { d.ProductoId, d.Producto.Codigo, d.Producto.Nombre })
                        .Select(g => new
                        {
                            Codigo = g.Key.Codigo,
                            Producto = g.Key.Nombre,
                            CantidadVendida = g.Sum(x => x.Cantidad),
                            TotalVendido = g.Sum(x => x.TotalLinea)
                        })
                        .OrderByDescending(x => x.TotalVendido)
                        .ToListAsync();

                    _grid.DataSource = datos;
                    var total = datos.Sum(x => x.TotalVendido);
                    var cant = datos.Sum(x => x.CantidadVendida);
                    _lblResumen.Text = $"Total Facturado: ${total:N2} | Total Unidades: {cant:N0} | Productos distintos: {datos.Count}";
                    break;
                }

                case 2: // Ventas por Categoría
                {
                    var datos = await db.DetallesVenta
                        .Include(d => d.Producto).ThenInclude(p => p.Categoria)
                        .Include(d => d.Venta)
                        .Where(d => d.Venta.Fecha >= desde && d.Venta.Fecha < hasta && d.Venta.Estado == EstadoDocumento.Completada)
                        .GroupBy(d => d.Producto.Categoria != null ? d.Producto.Categoria.Nombre : "Sin Categoría")
                        .Select(g => new
                        {
                            Categoria = g.Key,
                            CantidadVendida = g.Sum(x => x.Cantidad),
                            TotalVendido = g.Sum(x => x.TotalLinea)
                        })
                        .OrderByDescending(x => x.TotalVendido)
                        .ToListAsync();

                    _grid.DataSource = datos;
                    var total = datos.Sum(x => x.TotalVendido);
                    _lblResumen.Text = $"Total Facturado por Categorías: ${total:N2}";
                    break;
                }

                case 3: // Ventas por Método de Pago
                {
                    var datos = await db.Ventas
                        .Where(v => v.Fecha >= desde && v.Fecha < hasta && v.Estado == EstadoDocumento.Completada)
                        .GroupBy(v => v.MetodoPago)
                        .Select(g => new
                        {
                            MetodoPago = g.Key.ToString(),
                            Transacciones = g.Count(),
                            Total = g.Sum(x => x.Total)
                        })
                        .OrderByDescending(x => x.Total)
                        .ToListAsync();

                    _grid.DataSource = datos;
                    var total = datos.Sum(x => x.Total);
                    _lblResumen.Text = $"Total Facturado: ${total:N2} en {datos.Sum(x => x.Transacciones)} transacciones";
                    break;
                }

                case 4: // Ventas por Vendedor
                {
                    var datos = await db.Ventas
                        .Include(v => v.Usuario)
                        .Where(v => v.Fecha >= desde && v.Fecha < hasta && v.Estado == EstadoDocumento.Completada)
                        .GroupBy(v => v.Usuario != null ? $"{v.Usuario.Nombres} {v.Usuario.Apellidos} ({v.Usuario.NombreUsuario})" : "Sistema")
                        .Select(g => new
                        {
                            Vendedor = g.Key,
                            VentasRealizadas = g.Count(),
                            TotalVendido = g.Sum(x => x.Total)
                        })
                        .OrderByDescending(x => x.TotalVendido)
                        .ToListAsync();

                    _grid.DataSource = datos;
                    var total = datos.Sum(x => x.TotalVendido);
                    _lblResumen.Text = $"Total Ventas por Equipo: ${total:N2}";
                    break;
                }

                case 5: // Existencias y Valorización
                {
                    var datos = await db.Productos
                        .Include(p => p.Categoria)
                        .Where(p => p.Estado == EstadoRegistro.Activo)
                        .OrderBy(p => p.Nombre)
                        .Select(p => new
                        {
                            Codigo = p.Codigo,
                            Nombre = p.Nombre,
                            Categoria = p.Categoria != null ? p.Categoria.Nombre : "",
                            Existencia = p.Existencia,
                            PrecioCompra = p.PrecioCompra,
                            PrecioVenta = p.PrecioVenta,
                            ValorizadoCosto = p.Existencia * p.PrecioCompra,
                            ValorizadoVenta = p.Existencia * p.PrecioVenta
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    var totalCosto = datos.Sum(x => x.ValorizadoCosto);
                    var totalVenta = datos.Sum(x => x.ValorizadoVenta);
                    _lblResumen.Text = $"Valor Total en Inventario (Costo): ${totalCosto:N2} | Valor Proyectado (Venta): ${totalVenta:N2}";
                    break;
                }

                case 6: // Stock Bajo / Crítico
                {
                    var datos = await db.Productos
                        .Include(p => p.Categoria)
                        .Where(p => p.Estado == EstadoRegistro.Activo && p.Existencia <= p.StockMinimo)
                        .OrderBy(p => p.Existencia)
                        .Select(p => new
                        {
                            Codigo = p.Codigo,
                            Nombre = p.Nombre,
                            Categoria = p.Categoria != null ? p.Categoria.Nombre : "",
                            Existencia = p.Existencia,
                            StockMinimo = p.StockMinimo,
                            Deficit = p.StockMinimo - p.Existencia,
                            Estado = p.Existencia <= 0 ? "SIN EXISTENCIA" : (p.Existencia <= p.StockMinimo / 2 ? "CRÍTICO" : "BAJO")
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Productos con Stock Bajo o Crítico: {datos.Count:N0}";
                    break;
                }

                case 7: // Productos Sin Existencia
                {
                    var datos = await db.Productos
                        .Include(p => p.Categoria)
                        .Where(p => p.Estado == EstadoRegistro.Activo && p.Existencia <= 0)
                        .OrderBy(p => p.Nombre)
                        .Select(p => new
                        {
                            Codigo = p.Codigo,
                            Nombre = p.Nombre,
                            Categoria = p.Categoria != null ? p.Categoria.Nombre : "",
                            Existencia = p.Existencia,
                            StockMinimo = p.StockMinimo
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Productos Agotados / Sin Existencia: {datos.Count:N0}";
                    break;
                }

                case 8: // Kardex General
                {
                    var datos = await db.MovimientosInventario
                        .Include(m => m.Producto)
                        .Include(m => m.Usuario)
                        .Where(m => m.Fecha >= desde && m.Fecha < hasta)
                        .OrderByDescending(m => m.Fecha)
                        .Take(500)
                        .Select(m => new
                        {
                            Fecha = m.Fecha.ToString("dd/MM/yyyy HH:mm"),
                            Producto = m.Producto.Nombre,
                            Tipo = m.Tipo.ToString(),
                            Anterior = m.ExistenciaAnterior,
                            Cantidad = m.Cantidad,
                            Nuevo = m.ExistenciaPosterior,
                            Motivo = m.Motivo,
                            Usuario = m.Usuario != null ? m.Usuario.NombreUsuario : ""
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Total Movimientos Registrados: {datos.Count:N0}";
                    break;
                }

                case 9: // Productos más vendidos
                {
                    var datos = await db.DetallesVenta
                        .Include(d => d.Producto)
                        .Include(d => d.Venta)
                        .Where(d => d.Venta.Fecha >= desde && d.Venta.Fecha < hasta && d.Venta.Estado == EstadoDocumento.Completada)
                        .GroupBy(d => new { d.ProductoId, d.Producto.Codigo, d.Producto.Nombre })
                        .Select(g => new
                        {
                            Codigo = g.Key.Codigo,
                            Producto = g.Key.Nombre,
                            UnidadesVendidas = g.Sum(x => x.Cantidad),
                            TotalIngreso = g.Sum(x => x.TotalLinea)
                        })
                        .OrderByDescending(x => x.UnidadesVendidas)
                        .Take(50)
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Top 50 Productos Más Vendidos";
                    break;
                }

                case 10: // Asistencia y Retrasos
                {
                    var datos = await db.Asistencias
                        .Include(a => a.Empleado)
                        .Where(a => a.Fecha >= desdeDateOnly && a.Fecha < hastaDateOnly)
                        .OrderByDescending(a => a.Fecha)
                        .Select(a => new
                        {
                            Fecha = a.Fecha.ToString("dd/MM/yyyy"),
                            Empleado = a.Empleado != null ? $"{a.Empleado.Nombres} {a.Empleado.Apellidos}" : "",
                            Entrada = a.Entrada.HasValue ? a.Entrada.Value.ToString("HH:mm") : "-",
                            Salida = a.Salida.HasValue ? a.Salida.Value.ToString("HH:mm") : "-",
                            HorasTrabajadas = a.HorasTrabajadas,
                            MinutosRetraso = a.MinutosRetraso,
                            HorasExtras = a.HorasExtras,
                            Metodo = a.Metodo
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Registros de Asistencia: {datos.Count:N0} | Minutos Retraso Totales: {datos.Sum(x => x.MinutosRetraso):N0}";
                    break;
                }

                case 11: // Permisos y Ausencias
                {
                    var datos = await db.PermisosEmpleados
                        .Include(p => p.Empleado)
                        .Where(p => p.Fecha >= desde && p.Fecha < hasta)
                        .OrderByDescending(p => p.Fecha)
                        .Select(p => new
                        {
                            Fecha = p.Fecha.ToString("dd/MM/yyyy"),
                            Empleado = p.Empleado != null ? $"{p.Empleado.Nombres} {p.Empleado.Apellidos}" : "",
                            Tipo = p.Tipo.ToString(),
                            Motivo = p.Motivo,
                            Estado = p.Estado.ToString()
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Permisos Registrados: {datos.Count:N0}";
                    break;
                }

                case 12: // Solicitudes de Vacaciones
                {
                    var datos = await db.SolicitudesVacaciones
                        .Include(v => v.Empleado)
                        .Where(v => v.FechaCreacion >= desde && v.FechaCreacion < hasta)
                        .OrderByDescending(v => v.FechaCreacion)
                        .Select(v => new
                        {
                            FechaSolicitud = v.FechaCreacion.ToString("dd/MM/yyyy"),
                            Empleado = v.Empleado != null ? $"{v.Empleado.Nombres} {v.Empleado.Apellidos}" : "",
                            Inicio = v.FechaInicio.ToString("dd/MM/yyyy"),
                            Fin = v.FechaFin.ToString("dd/MM/yyyy"),
                            Dias = v.DiasSolicitados,
                            Estado = v.Estado.ToString(),
                            Observaciones = v.Observaciones
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Solicitudes de Vacaciones: {datos.Count:N0} ({datos.Sum(x => x.Dias)} días solicitados)";
                    break;
                }

                case 13: // Nómina de Salarios
                {
                    var datos = await db.Empleados
                        .Include(e => e.Departamento)
                        .Include(e => e.Puesto)
                        .Where(e => e.Estado == EstadoEmpleado.Activo && e.EstadoRegistro == EstadoRegistro.Activo)
                        .OrderBy(e => e.Departamento != null ? e.Departamento.Nombre : "")
                        .Select(e => new
                        {
                            Codigo = e.Codigo,
                            NombreCompleto = $"{e.Nombres} {e.Apellidos}",
                            DUI = e.Dui,
                            Departamento = e.Departamento != null ? e.Departamento.Nombre : "",
                            Puesto = e.Puesto != null ? e.Puesto.Nombre : "",
                            SalarioBase = e.SalarioBase,
                            FechaContratacion = e.FechaContratacion.ToString("dd/MM/yyyy")
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    var totalNomina = datos.Sum(x => x.SalarioBase);
                    _lblResumen.Text = $"Total Nómina Base Mensual: ${totalNomina:N2} | Empleados Activos: {datos.Count:N0}";
                    break;
                }

                case 14: // Cajas Aperturas y Cierres
                {
                    var datos = await db.Cajas
                        .Include(c => c.Usuario)
                        .Where(c => c.FechaApertura >= desde && c.FechaApertura < hasta)
                        .OrderByDescending(c => c.FechaApertura)
                        .Select(c => new
                        {
                            Apertura = c.FechaApertura.ToString("dd/MM/yyyy HH:mm"),
                            Cierre = c.FechaCierre.HasValue ? c.FechaCierre.Value.ToString("dd/MM/yyyy HH:mm") : "(Abierta)",
                            Cajero = c.Usuario != null ? c.Usuario.NombreUsuario : "",
                            FondoInicial = c.FondoInicial,
                            Ventas = c.TotalVentas,
                            Esperado = c.EfectivoEsperado,
                            Real = c.EfectivoContado,
                            Diferencia = c.Diferencia,
                            Estado = c.Estado.ToString()
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Cajas Registradas: {datos.Count:N0} | Total Ventas Efectivo: ${datos.Sum(x => x.Ventas):N2}";
                    break;
                }

                case 15: // Diferencias de Caja
                {
                    var datos = await db.Cajas
                        .Include(c => c.Usuario)
                        .Where(c => c.FechaApertura >= desde && c.FechaApertura < hasta && c.Estado == EstadoCaja.Cerrada && c.Diferencia != 0)
                        .OrderByDescending(c => c.FechaApertura)
                        .Select(c => new
                        {
                            FechaCierre = c.FechaCierre.HasValue ? c.FechaCierre.Value.ToString("dd/MM/yyyy HH:mm") : "",
                            Cajero = c.Usuario != null ? c.Usuario.NombreUsuario : "",
                            Esperado = c.EfectivoEsperado,
                            Real = c.EfectivoContado,
                            Diferencia = c.Diferencia,
                            Observaciones = c.Observaciones
                        })
                        .ToListAsync();

                    _grid.DataSource = datos;
                    _lblResumen.Text = $"Cierres con Descuadre: {datos.Count:N0} | Diferencia Neta: ${datos.Sum(x => x.Diferencia):N2}";
                    break;
                }

                case 16: // Reporte Semanal POS
                {
                    var datos = await db.Ventas
                        .Where(v => v.Fecha >= desde && v.Fecha < hasta && v.Estado == EstadoDocumento.Completada)
                        .GroupBy(v => v.Fecha.Date)
                        .Select(g => new
                        {
                            Dia = g.Key.ToString("dd/MM/yyyy"),
                            NumVentas = g.Count(),
                            TotalEfectivo = g.Where(x => x.MetodoPago == MetodoPago.Efectivo).Sum(x => x.Total),
                            TotalTarjeta = g.Where(x => x.MetodoPago == MetodoPago.Tarjeta).Sum(x => x.Total),
                            TotalTransferencia = g.Where(x => x.MetodoPago == MetodoPago.Transferencia).Sum(x => x.Total),
                            TotalDia = g.Sum(x => x.Total)
                        })
                        .OrderBy(x => x.Dia)
                        .ToListAsync();

                    _grid.DataSource = datos;
                    var gran = datos.Sum(x => x.TotalDia);
                    var numVentas = datos.Sum(x => x.NumVentas);
                    _lblResumen.Text = $"Reporte Semanal: {datos.Count} días | {numVentas} ventas | Total: ${gran:N2}";
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al generar reporte: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportarExcel()
    {
        if (_grid.Rows.Count == 0)
        {
            MessageBox.Show("No hay datos cargados para exportar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "Archivo CSV compatible con Excel (*.csv)|*.csv",
            FileName = $"Reporte_RPE_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (sfd.ShowDialog(this) == DialogResult.OK)
        {
            var sb = new StringBuilder();

            // Encabezados
            var headers = new List<string>();
            for (int i = 0; i < _grid.Columns.Count; i++)
            {
                headers.Add($"\"{_grid.Columns[i].HeaderText}\"");
            }
            sb.AppendLine(string.Join(",", headers));

            // Filas
            for (int r = 0; r < _grid.Rows.Count; r++)
            {
                var fila = new List<string>();
                for (int c = 0; c < _grid.Columns.Count; c++)
                {
                    var val = _grid.Rows[r].Cells[c].Value?.ToString() ?? "";
                    val = val.Replace("\"", "\"\"");
                    fila.Add($"\"{val}\"");
                }
                sb.AppendLine(string.Join(",", fila));
            }

            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("Reporte exportado exitosamente a CSV/Excel.", "Exportación Completa", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    /// <summary>Genera el PDF del Reporte Semanal de Ventas y lo abre con el visor del sistema.</summary>
    private async Task ExportarPdfSemanalAsync()
    {
        try
        {
            using var db = BaseDatos.Crear();
            var desde = _dtpDesde.Value.Date;
            var hasta = _dtpHasta.Value.Date.AddDays(1);

            var ventas = await db.Ventas
                .Include(v => v.Detalles).ThenInclude(d => d.Producto)
                .Where(v => v.Fecha >= desde && v.Fecha < hasta && v.Estado == EstadoDocumento.Completada)
                .OrderBy(v => v.Fecha)
                .ToListAsync();

            if (ventas.Count == 0)
            {
                MessageBox.Show("No hay ventas completadas en el período seleccionado.", "Sin datos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ServicioPdf.GenerarYAbrirReporteSemanal(ventas, _dtpDesde.Value.Date, _dtpHasta.Value.Date, this);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al generar PDF semanal: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
