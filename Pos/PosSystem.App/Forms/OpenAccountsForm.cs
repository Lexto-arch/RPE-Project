using System.Data;
using Microsoft.EntityFrameworkCore;
using PosSystem.App.Data;
using PosSystem.App.Models;
using PosSystem.App.UI;

namespace PosSystem.App.Forms;

public class OpenAccountsForm : Form
{
    private DataGridView dgvAccounts = null!;
    private Button btnLoad = null!;
    private Button btnPreTicket = null!;
    private Button btnCancelAccount = null!;
    private Button btnClose = null!;
    private Label lblSummary = null!;

    public Invoice? SelectedInvoice { get; private set; }

    public OpenAccountsForm()
    {
        InitializeComponent();
        LoadOpenAccounts();
    }

    private void InitializeComponent()
    {
        this.Text = "📋 Cuentas y Apartados Pendientes";
        this.Size = new Size(950, 560);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.BackColor = PosTheme.BackgroundLight;
        this.Padding = new Padding(15);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));  // Header
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grid
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));  // Action Buttons

        // 1. Header
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.SidebarDark,
            Padding = new Padding(10)
        };
        var lblHeader = new Label
        {
            Text = "📋 CUENTAS Y APARTADOS PENDIENTES",
            Font = PosTheme.SubtitleFont,
            ForeColor = Color.White,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        pnlHeader.Controls.Add(lblHeader);
        mainLayout.Controls.Add(pnlHeader, 0, 0);

        // 2. DataGrid
        var grpGrid = new GroupBox
        {
            Text = "Cuentas y apartados pendientes (Selecciona para continuar o cobrar)",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };

        dgvAccounts = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        PosTheme.ApplyDataGridStyle(dgvAccounts);
        dgvAccounts.CellDoubleClick += (_, _) => SelectAndClose();

        grpGrid.Controls.Add(dgvAccounts);
        mainLayout.Controls.Add(grpGrid, 0, 1);

        // 3. Actions Panel
        var pnlActions = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(5)
        };

        var actionsLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        actionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        actionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));

        lblSummary = new Label
        {
            Text = "Total cuentas abiertas: 0",
            Font = PosTheme.BodyBoldFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var flowActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        btnClose = PosTheme.CreateActionButton("Cerrar", PosTheme.HeaderDark, (_, _) => { this.DialogResult = DialogResult.Cancel; this.Close(); }, 95, 42);
        btnCancelAccount = PosTheme.CreateActionButton("❌ Cancelar Cuenta", PosTheme.DangerRed, BtnCancelAccount_Click, 155, 42);
        btnPreTicket = PosTheme.CreateActionButton("🧾 Pre-Cuenta (Imprimir)", PosTheme.InfoBlue, BtnPreTicket_Click, 185, 42);
        btnLoad = PosTheme.CreateActionButton("✏️ Cargar / Agregar Pedido", PosTheme.SuccessGreen, (_, _) => SelectAndClose(), 210, 42);

        flowActions.Controls.Add(btnClose);
        flowActions.Controls.Add(btnCancelAccount);
        flowActions.Controls.Add(btnPreTicket);
        flowActions.Controls.Add(btnLoad);

        actionsLayout.Controls.Add(lblSummary, 0, 0);
        actionsLayout.Controls.Add(flowActions, 1, 0);

        pnlActions.Controls.Add(actionsLayout);
        mainLayout.Controls.Add(pnlActions, 0, 2);

        this.Controls.Add(mainLayout);
    }

    public void LoadOpenAccounts()
    {
        using var context = new AppDbContext();
        var openAccounts = context.Invoices
            .Include(i => i.Items)
                .ThenInclude(it => it.Product)
            .Include(i => i.Customer)
            .Where(i => i.Status == "Abierta")
            .OrderByDescending(i => i.Date)
            .ToList();

        dgvAccounts.DataSource = openAccounts.Select(i => new
        {
            i.Id,
            MesaOCliente = string.IsNullOrWhiteSpace(i.AccountName) ? "Sin Nombre" : i.AccountName,
            Folio = i.Folio,
            Apertura = i.Date.ToString("dd/MM/yyyy HH:mm"),
            CantProductos = i.Items.Sum(it => it.Quantity),
            Total = i.Total
        }).ToList();

        if (dgvAccounts.Columns["Id"] is DataGridViewColumn idCol) idCol.Visible = false;

        if (dgvAccounts.Columns["MesaOCliente"] is DataGridViewColumn nameCol)
        {
            nameCol.HeaderText = "Cliente / Apartado";
            nameCol.FillWeight = 150;
        }

        if (dgvAccounts.Columns["Folio"] is DataGridViewColumn fCol) fCol.HeaderText = "Folio";
        if (dgvAccounts.Columns["Apertura"] is DataGridViewColumn aCol) aCol.HeaderText = "Hora Apertura";
        if (dgvAccounts.Columns["CantProductos"] is DataGridViewColumn cCol)
        {
            cCol.HeaderText = "No. Productos";
            cCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        if (dgvAccounts.Columns["Total"] is DataGridViewColumn tCol)
        {
            tCol.HeaderText = "Total Acumulado";
            tCol.DefaultCellStyle.Format = "C2";
            tCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        decimal sumTotal = openAccounts.Sum(i => i.Total);
        lblSummary.Text = $"Cuentas abiertas: {openAccounts.Count}  |  Total acumulado: ${sumTotal:F2}";
    }

    private Invoice? GetSelectedInvoiceEntity()
    {
        if (dgvAccounts.CurrentRow == null) return null;
        var idVal = dgvAccounts.CurrentRow.Cells["Id"]?.Value;
        if (idVal == null) return null;

        int invoiceId = Convert.ToInt32(idVal);
        using var context = new AppDbContext();
        return context.Invoices
            .Include(i => i.Items)
                .ThenInclude(it => it.Product)
            .Include(i => i.Customer)
            .FirstOrDefault(i => i.Id == invoiceId);
    }

    private void SelectAndClose()
    {
        var inv = GetSelectedInvoiceEntity();
        if (inv == null)
        {
            MessageBox.Show("Seleccione una cuenta abierta de la lista.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SelectedInvoice = inv;
        this.DialogResult = DialogResult.OK;
        this.Close();
    }

    private void BtnPreTicket_Click(object? sender, EventArgs e)
    {
        var invoice = GetSelectedInvoiceEntity();
        if (invoice == null)
        {
            MessageBox.Show("Seleccione una cuenta abierta para generar la pre-cuenta.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            string fecha = invoice.Date.ToString("dd/MM/yyyy HH:mm");
            string folio = invoice.Folio;
            string accountName = System.Net.WebUtility.HtmlEncode(invoice.AccountName ?? "Sin Mesa");

            var rows = new System.Text.StringBuilder();
            foreach (var item in invoice.Items)
            {
                rows.Append($"<tr><td>{item.Quantity}</td><td>{System.Net.WebUtility.HtmlEncode(item.Product?.Name ?? "Producto")}</td>" +
                            $"<td>${item.UnitPrice:F2}</td><td>${item.Subtotal:F2}</td></tr>");
            }

            string html = $@"<!DOCTYPE html>
                <html lang='es'>
                <head>
                  <meta charset='UTF-8'>
                  <title>NOTA {accountName}</title>
                  <style>
                    * {{ margin:0; padding:0; box-sizing:border-box; }}
                    body {{ font-family: 'Courier New', monospace; font-size: 12px; width: 80mm; margin: 0 auto; padding: 4mm; color: #000; }}
                    h2 {{ text-align:center; font-size:14px; margin-bottom:2px; }}
                    .center {{ text-align:center; }}
                    .tag {{ text-align:center; font-weight:bold; background:#eee; padding:2px; margin:4px 0; border:1px solid #000; }}
                    .separator {{ border-top: 1px dashed #000; margin: 4px 0; }}
                    table {{ width:100%; border-collapse:collapse; }}
                    th {{ font-weight:bold; border-bottom:1px solid #000; padding:2px 0; }}
                    td {{ padding:2px 0; }}
                    td:first-child {{ width:30px; }}
                    td:last-child, th:last-child {{ text-align:right; }}
                    td:nth-child(3), th:nth-child(3) {{ text-align:right; }}
                    .total-row {{ font-size:15px; font-weight:bold; text-align:right; margin-top:4px; }}
                    .footer {{ text-align:center; margin-top:6px; font-style:italic; }}
                    @media print {{ @page {{ margin:0; size:80mm auto; }} body {{ width:80mm; }} }}
                  </style>
                </head>
                <body>
                  <h2>AMERICAN USA</h2>
                  <div class='tag'>*** NOTA DE APARTADO / CUENTA PENDIENTE ***</div>
                  <div class='center'>Cliente/Ref: {accountName}</div>
                  <div class='center'>Folio: {folio}</div>
                  <div class='center'>{fecha}</div>
                  <div class='separator'></div>
                  <table>
                    <thead><tr><th>Cant</th><th>Prenda/Producto</th><th>P.Unit</th><th>Total</th></tr></thead>
                    <tbody>{rows}</tbody>
                  </table>
                  <div class='separator'></div>
                  <div class='total-row'>SUBTOTAL: ${invoice.Total:F2}</div>
                  <div class='separator'></div>
                  <div class='footer'>Nota informativa de apartado - American USA</div>
                  <script>window.onload = function() {{ window.print(); }};</script>
                </body>
                </html>";

            var tempFile = Path.Combine(Path.GetTempPath(), $"precuenta_{invoice.Folio}_{DateTime.Now:yyyyMMddHHmmss}.html");
            File.WriteAllText(tempFile, html, System.Text.Encoding.UTF8);

            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = tempFile,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al generar pre-cuenta: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnCancelAccount_Click(object? sender, EventArgs e)
    {
        var invoice = GetSelectedInvoiceEntity();
        if (invoice == null)
        {
            MessageBox.Show("Seleccione una cuenta abierta para cancelar.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show($"¿Está seguro de cancelar la cuenta '{invoice.AccountName}' (Folio: {invoice.Folio})?\nLos productos regresarán al inventario.",
            "Confirmar cancelación", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        try
        {
            using var context = new AppDbContext();
            var dbInvoice = context.Invoices
                .Include(i => i.Items)
                .FirstOrDefault(i => i.Id == invoice.Id);

            if (dbInvoice != null)
            {
                // Devolver stock
                foreach (var item in dbInvoice.Items)
                {
                    var prod = context.Products.FirstOrDefault(p => p.Id == item.ProductId);
                    if (prod != null && prod.IsInventoryItem)
                    {
                        prod.StockQuantity += item.Quantity;
                    }
                }

                context.Invoices.Remove(dbInvoice);
                context.SaveChanges();
            }

            MessageBox.Show("Cuenta abierta cancelada exitosamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadOpenAccounts();
            DataChangedBus.RaiseInvoicesChanged();
            DataChangedBus.RaiseProductsChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cancelar la cuenta: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
