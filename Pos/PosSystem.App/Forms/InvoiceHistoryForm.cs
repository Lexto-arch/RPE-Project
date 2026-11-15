using Microsoft.EntityFrameworkCore;
using PosSystem.App.Data;
using PosSystem.App.Services;
using PosSystem.App.UI;

namespace PosSystem.App.Forms;

public class InvoiceHistoryForm : Form
{
    private DataGridView dgvInvoices = null!;
    private ComboBox cmbCustomer = null!;
    private DateTimePicker dtpFrom = null!;
    private DateTimePicker dtpTo = null!;
    private Button btnFilter = null!;
    private Button btnShowItems = null!;
    private Button btnDumpRecords = null!;
    private Button btnViewPdf = null!;
    private Label lblStats = null!;

    public InvoiceHistoryForm()
    {
        InitializeComponent();
        LoadCustomers();
        LoadInvoices();
    }

    private void InitializeComponent()
    {
        this.BackColor = PosTheme.BackgroundLight;
        this.Padding = new Padding(15);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));  // Filters
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grid
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));  // Actions & Stats

        // 1. Filter Panel
        var pnlFilter = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(15, 10, 15, 10)
        };
        var flowFilter = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };

        flowFilter.Controls.Add(new Label { Text = "Cliente:", Font = PosTheme.BodyBoldFont, AutoSize = true, Margin = new Padding(0, 8, 5, 0) });
        cmbCustomer = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = PosTheme.BodyFont, Width = 220, Margin = new Padding(0, 4, 15, 0) };
        flowFilter.Controls.Add(cmbCustomer);

        flowFilter.Controls.Add(new Label { Text = "Desde:", Font = PosTheme.BodyBoldFont, AutoSize = true, Margin = new Padding(0, 8, 5, 0) });
        dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Font = PosTheme.BodyFont, Width = 120, Value = DateTime.Now.AddDays(-30), Margin = new Padding(0, 4, 15, 0) };
        flowFilter.Controls.Add(dtpFrom);

        flowFilter.Controls.Add(new Label { Text = "Hasta:", Font = PosTheme.BodyBoldFont, AutoSize = true, Margin = new Padding(0, 8, 5, 0) });
        dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Font = PosTheme.BodyFont, Width = 120, Value = DateTime.Now, Margin = new Padding(0, 4, 15, 0) };
        flowFilter.Controls.Add(dtpTo);

        btnFilter = PosTheme.CreateActionButton("🔍 Filtrar Facturas", PosTheme.InfoBlue, (_, _) => LoadInvoices(), 140, 36);
        flowFilter.Controls.Add(btnFilter);

        pnlFilter.Controls.Add(flowFilter);
        mainLayout.Controls.Add(pnlFilter, 0, 0);

        // 2. DataGrid Panel
        var grpGrid = new GroupBox
        {
            Text = "📜 Historial de Facturas Emitidas",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };
        dgvInvoices = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        PosTheme.ApplyDataGridStyle(dgvInvoices);
        grpGrid.Controls.Add(dgvInvoices);
        mainLayout.Controls.Add(grpGrid, 0, 1);

        // 3. Bottom Stats & Actions Panel
        var pnlBottom = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(15, 10, 15, 10)
        };
        var bottomLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        lblStats = new Label
        {
            Text = "",
            Font = PosTheme.SubtitleFont,
            ForeColor = PosTheme.PrimaryDark,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var flowActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };
        btnShowItems = PosTheme.CreateActionButton("👁 Ver Detalle", PosTheme.HeaderDark, BtnShowItems_Click, 130, 42);
        btnDumpRecords = PosTheme.CreateActionButton("⚠️ VOLCAR TODO", PosTheme.DangerRed, BtnDumpRecords_Click, 160, 42);
        btnViewPdf = PosTheme.CreateActionButton("📄 Generar PDF", PosTheme.InfoBlue, BtnViewPdf_Click, 140, 42);

        flowActions.Controls.Add(btnViewPdf);
        flowActions.Controls.Add(btnDumpRecords);
        flowActions.Controls.Add(btnShowItems);

        bottomLayout.Controls.Add(lblStats, 0, 0);
        bottomLayout.Controls.Add(flowActions, 1, 0);

        pnlBottom.Controls.Add(bottomLayout);
        mainLayout.Controls.Add(pnlBottom, 0, 2);

        this.Controls.Add(mainLayout);
    }

    private void LoadCustomers()
    {
        // No modificamos la BD: solo construimos una lista local que incluye
        // un item "Todos" sin tocar la tabla Customers.
        var allOption = new CustomerFilter { Id = 0, Name = "--- TODOS LOS CLIENTES ---", IsAllOption = true };
        using var context = new AppDbContext();
        var customers = context.Customers.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerFilter { Id = c.Id, Name = c.Name, IsAllOption = false })
            .ToList();
        var combined = new List<CustomerFilter> { allOption };
        combined.AddRange(customers);

        cmbCustomer.DataSource = combined;
        cmbCustomer.DisplayMember = "Name";
        cmbCustomer.ValueMember = "Id";
        cmbCustomer.SelectedIndex = 0;
    }

    private class CustomerFilter
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public bool IsAllOption { get; set; }
    }

    private void LoadInvoices()
    {
        using var context = new AppDbContext();
        var query = context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Items)
            .Where(i => i.Status != "Abierta")
            .AsQueryable();

        if (cmbCustomer.SelectedItem is CustomerFilter customer && customer.Id > 0)
        {
            query = query.Where(i => i.CustomerId == customer.Id);
        }

        var from = dtpFrom.Value.Date;
        var to = dtpTo.Value.Date.AddDays(1);
        query = query.Where(i => i.Date >= from && i.Date < to);

        var invoices = query.OrderByDescending(i => i.Date).ToList();

        dgvInvoices.DataSource = invoices.Select(i => new
        {
            i.Id,
            Folio = i.Folio,
            Cliente = i.Customer != null ? i.Customer.Name : "Sin cliente",
            Fecha = i.Date.ToString("dd/MM/yyyy"),
            Hora = i.Date.ToString("HH:mm:ss"),
            Total = i.Total,
            FormaPago = i.PaymentMethod,
            Productos = i.Items.Sum(it => it.Quantity)
        }).ToList();

        if (dgvInvoices.Columns["Id"] is DataGridViewColumn idCol) idCol.Visible = false;

        if (dgvInvoices.Columns["Total"] is DataGridViewColumn totalCol)
        {
            totalCol.DefaultCellStyle.Format = "C2";
            totalCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        decimal totalGeneral = invoices.Sum(i => i.Total);
        lblStats.Text = $"Total Facturas: {invoices.Count}  |  TOTAL: ${totalGeneral:F2}";
    }

    private Models.Invoice? GetSelectedInvoice()
    {
        if (dgvInvoices.CurrentRow == null) return null;
        var idVal = dgvInvoices.CurrentRow.Cells["Id"]?.Value;
        if (idVal == null) return null;

        int invoiceId = Convert.ToInt32(idVal);
        using var context = new AppDbContext();
        return context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Items)
                .ThenInclude(it => it.Product)
            .FirstOrDefault(i => i.Id == invoiceId);
    }

    private void BtnShowItems_Click(object? sender, EventArgs e)
    {
        var invoice = GetSelectedInvoice();
        if (invoice == null)
        {
            MessageBox.Show("Seleccione una factura de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var details = string.Join(Environment.NewLine,
            invoice.Items.Select(it => $" - {it.Quantity} x {it.Product.Name}  @  ${it.UnitPrice:F2}  =  ${it.Subtotal:F2}"));

        var customerName = invoice.Customer?.Name ?? "Sin cliente";
        var subtotalLine = invoice.Discount > 0
            ? $"SUBTOTAL: ${invoice.Subtotal:F2}\nDESCUENTO: -${invoice.Discount:F2}\n"
            : "";
        var message = $"FOLIO: {invoice.Folio}\n" +
                      $"CLIENTE: {customerName}\n" +
                      $"FECHA Y HORA: {invoice.Date:dd/MM/yyyy HH:mm:ss}\n" +
                      $"FORMA DE PAGO: {invoice.PaymentMethod}\n" +
                      $"========================================\n" +
                      $"PRODUCTOS COMPRADOS:\n{details}\n" +
                      $"========================================\n" +
                      subtotalLine +
                      $"TOTAL: ${invoice.Total:F2}\n";

        MessageBox.Show(message, $"Detalle de Factura - {invoice.Folio}", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void BtnDumpRecords_Click(object? sender, EventArgs e)
    {
        var firstWarning = MessageBox.Show(
            "Esta acción eliminará todos los registros del historial de facturas. ¿Desea continuar?",
            "Advertencia",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (firstWarning != DialogResult.Yes)
            return;

        var secondWarning = MessageBox.Show(
            "¡ATENCIÓN! Esta operación es irreversible. Todos los tickets e ítems se perderán.",
            "Confirmación final",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Stop);

        if (secondWarning != DialogResult.Yes)
            return;

        try
        {
            using var context = new AppDbContext();
            var invoices = context.Invoices.ToList();
            context.Invoices.RemoveRange(invoices);
            context.SaveChanges();
            LoadInvoices();
            MessageBox.Show("Todos los registros fueron eliminados correctamente.", "Volcado completado", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al volcar registros: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnViewPdf_Click(object? sender, EventArgs e)
    {
        var invoice = GetSelectedInvoice();
        if (invoice == null)
        {
            MessageBox.Show("Seleccione una factura para generar el PDF.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var pdfService = new PdfService();
            var pdfBytes = pdfService.GenerateInvoicePdf(invoice);

            var saveDialog = new SaveFileDialog
            {
                Filter = "PDF Files|*.pdf",
                FileName = $"Factura_{invoice.Folio}.pdf"
            };

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                pdfService.SavePdf(pdfBytes, saveDialog.FileName);
                var result = MessageBox.Show($"Factura PDF guardada:\n{saveDialog.FileName}\n\n¿Desea abrirla?", "Éxito",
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
            MessageBox.Show($"Error al generar PDF: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
