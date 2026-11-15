using Microsoft.EntityFrameworkCore;
using PosSystem.App.Data;
using PosSystem.App.Services;
using PosSystem.App.UI;

namespace PosSystem.App.Forms;

public class WeeklyReportForm : Form
{
    private DateTimePicker dtpWeekStart = null!;
    private DataGridView dgvDailyReport = null!;
    private DataGridView dgvDetailedInvoices = null!;
    private Button btnExportPdf = null!;
    private Button btnCurrentWeek = null!;
    private Label lblDateRange = null!;

    private Panel pnlKpiSales = null!;
    private Panel pnlKpiInvoices = null!;
    private Panel pnlKpiItems = null!;

    public WeeklyReportForm()
    {
        InitializeComponent();
        SetCurrentWeek();
        LoadReport();
        DataChangedBus.InvoicesChanged += OnInvoicesChanged;
    }

    private void SafeReload(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }

    private void OnInvoicesChanged(object? sender, EventArgs e) => SafeReload(LoadReport);

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        DataChangedBus.InvoicesChanged -= OnInvoicesChanged;
        base.OnFormClosed(e);
    }

    private void InitializeComponent()
    {
        this.BackColor = PosTheme.BackgroundLight;
        this.Padding = new Padding(15);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));  // Header & Controls
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 105)); // KPI Cards
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));  // Daily Totals Grid
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));  // Invoices Detail Grid

        // 1. Header & Controls Panel
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(15, 10, 15, 10)
        };
        var flowHeader = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        
        flowHeader.Controls.Add(new Label { Text = "Semana:", Font = PosTheme.BodyBoldFont, AutoSize = true, Margin = new Padding(0, 8, 10, 0) });
        dtpWeekStart = new DateTimePicker { Format = DateTimePickerFormat.Short, Font = PosTheme.BodyFont, Width = 120, Margin = new Padding(0, 4, 15, 0) };
        dtpWeekStart.ValueChanged += (_, _) => LoadReport();
        flowHeader.Controls.Add(dtpWeekStart);

        lblDateRange = new Label
        {
            Text = "Semana completa",
            Font = PosTheme.SubtitleFont,
            ForeColor = PosTheme.AccentGold,
            AutoSize = true,
            Margin = new Padding(0, 5, 20, 0)
        };
        flowHeader.Controls.Add(lblDateRange);

        btnCurrentWeek = PosTheme.CreateActionButton("📅 Semana Actual", PosTheme.HeaderDark, (_, _) => SetCurrentWeek(), 140, 36);
        flowHeader.Controls.Add(btnCurrentWeek);

        btnExportPdf = PosTheme.CreateActionButton("📄 Exportar Reporte PDF", PosTheme.InfoBlue, BtnExportPdf_Click, 190, 36);
        btnExportPdf.Margin = new Padding(20, 4, 0, 0);
        flowHeader.Controls.Add(btnExportPdf);

        pnlHeader.Controls.Add(flowHeader);
        mainLayout.Controls.Add(pnlHeader, 0, 0);

        // 2. KPI Cards Panel
        var pnlKpis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 5, 0, 5)
        };

        pnlKpiSales = PosTheme.CreateKpiCard("TOTAL GENERAL", "$0.00", PosTheme.SuccessGreen, "Ventas de la semana");
        pnlKpiInvoices = PosTheme.CreateKpiCard("TICKETS EMITIDOS", "0", PosTheme.InfoBlue, "Tickets de toda la semana");
        pnlKpiItems = PosTheme.CreateKpiCard("PRODUCTOS VENDIDOS", "0", PosTheme.AccentGold, "Unidades comercializadas");

        pnlKpis.Controls.Add(pnlKpiSales);
        pnlKpis.Controls.Add(pnlKpiInvoices);
        pnlKpis.Controls.Add(pnlKpiItems);
        mainLayout.Controls.Add(pnlKpis, 0, 1);

        // 3. Daily Totals DataGrid
        var grpDaily = new GroupBox
        {
            Text = "📊 Resumen Diario (Toda la semana)",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };
        dgvDailyReport = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        PosTheme.ApplyDataGridStyle(dgvDailyReport);
        grpDaily.Controls.Add(dgvDailyReport);
        mainLayout.Controls.Add(grpDaily, 0, 2);

        // 4. Detailed Invoices DataGrid
        var grpDetail = new GroupBox
        {
            Text = "📜 Detalle de Facturas Registradas en la Semana (Fecha, Hora, Cliente, Totales)",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };
        dgvDetailedInvoices = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        PosTheme.ApplyDataGridStyle(dgvDetailedInvoices);
        grpDetail.Controls.Add(dgvDetailedInvoices);
        mainLayout.Controls.Add(grpDetail, 0, 3);

        this.Controls.Add(mainLayout);
    }

    private void SetCurrentWeek()
    {
        var today = DateTime.Now;
        int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
        dtpWeekStart.Value = today.Date.AddDays(-diff);
    }

    private void LoadReport()
    {
        using var context = new AppDbContext();

        var weekStart = dtpWeekStart.Value.Date;
        var weekEnd = weekStart.AddDays(7); // Lunes a Domingo completo

        lblDateRange.Text = $"Del Lunes {weekStart:dd/MM/yyyy} al Domingo {weekStart.AddDays(6):dd/MM/yyyy}";

        var invoices = context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Items)
            .Where(i => i.Status != "Abierta" && i.Date >= weekStart && i.Date < weekEnd)
            .OrderBy(i => i.Date)
            .ToList();

        // 1. Update KPI Cards
        decimal totalSales = invoices.Sum(i => i.Total);
        int totalInvoices = invoices.Count;
        int totalProducts = invoices.Sum(i => i.Items.Sum(it => it.Quantity));

        UpdateKpiCardValue(pnlKpiSales, $"${totalSales:F2}");
        UpdateKpiCardValue(pnlKpiInvoices, totalInvoices.ToString());
        UpdateKpiCardValue(pnlKpiItems, totalProducts.ToString());

        // 2. Daily Data
        var dailyData = invoices
            .GroupBy(i => i.Date.Date)
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                Dia = g.Key.ToString("dddd dd/MM/yyyy"),
                Ventas = g.Count(),
                Total = g.Sum(i => i.Total),
                ProductosVendidos = g.Sum(i => i.Items.Sum(it => it.Quantity))
            }).ToList();

        dgvDailyReport.DataSource = dailyData;

        if (dgvDailyReport.Columns["Dia"] is DataGridViewColumn diaCol) diaCol.HeaderText = "Día de la Semana";
        if (dgvDailyReport.Columns["Ventas"] is DataGridViewColumn vCol) vCol.HeaderText = "No. Tickets";
        if (dgvDailyReport.Columns["ProductosVendidos"] is DataGridViewColumn pCol) pCol.HeaderText = "Productos Vendidos";

        if (dgvDailyReport.Columns["Total"] is DataGridViewColumn totalDiaryCol)
        {
            totalDiaryCol.DefaultCellStyle.Format = "C2";
            totalDiaryCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        // 3. Detailed Invoices list
        dgvDetailedInvoices.DataSource = invoices.Select(i => new
        {
            Folio = i.Folio,
            Fecha = i.Date.ToString("dd/MM/yyyy"),
            Hora = i.Date.ToString("HH:mm:ss"),
            Cliente = i.Customer?.Name ?? "Sin cliente",
            Total = i.Total,
            FormaPago = i.PaymentMethod
        }).ToList();

        if (dgvDetailedInvoices.Columns["Total"] is DataGridViewColumn totalCol)
        {
            totalCol.DefaultCellStyle.Format = "C2";
            totalCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
    }

    private void UpdateKpiCardValue(Panel card, string newValue)
    {
        foreach (Control c in card.Controls)
        {
            if (c is TableLayoutPanel tlp)
            {
                foreach (Control sub in tlp.Controls)
                {
                    if (sub is Label lbl && lbl.Font.Size >= 16)
                    {
                        lbl.Text = newValue;
                        return;
                    }
                }
            }
        }
    }

    private void BtnExportPdf_Click(object? sender, EventArgs e)
    {
        try
        {
            using var context = new AppDbContext();
            var weekStart = dtpWeekStart.Value.Date;
            var weekEnd = weekStart.AddDays(7);

            var invoices = context.Invoices
                .Include(i => i.Customer)
                .Include(i => i.Items)
                .Where(i => i.Date >= weekStart && i.Date < weekEnd)
                .OrderBy(i => i.Date)
                .ToList();

            if (invoices.Count == 0)
            {
                MessageBox.Show("No hay ventas registradas en esta semana para exportar.", "Sin Datos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var pdfService = new PdfService();
            var pdfBytes = pdfService.GenerateWeeklyReport(invoices, weekStart, weekEnd.AddDays(-1));

            var saveDialog = new SaveFileDialog
            {
                Filter = "PDF Files|*.pdf",
                FileName = $"Reporte_Semanal_{weekStart:yyyyMMdd}_al_{weekEnd.AddDays(-1):yyyyMMdd}.pdf"
            };

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                pdfService.SavePdf(pdfBytes, saveDialog.FileName);
                var result = MessageBox.Show($"Reporte PDF guardado exitosamente:\n{saveDialog.FileName}\n\n¿Desea abrir el archivo?", "Éxito",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information);

                if (result == DialogResult.Yes)
                {
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = saveDialog.FileName,
                        UseShellExecute = true
                    };
                    System.Diagnostics.Process.Start(psi);
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al exportar PDF: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
