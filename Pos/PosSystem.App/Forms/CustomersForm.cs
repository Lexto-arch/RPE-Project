using Microsoft.EntityFrameworkCore;
using PosSystem.App.Data;
using PosSystem.App.Models;
using PosSystem.App.UI;

namespace PosSystem.App.Forms;

public class CustomersForm : Form
{
    private DataGridView dgvCustomers = null!;
    private DataGridView dgvCustomerHistory = null!;
    private TextBox txtSearch = null!;
    private TextBox txtName = null!;
    private TextBox txtPhone = null!;
    private TextBox txtNotes = null!;
    private Button btnSave = null!;
    private Button btnDelete = null!;
    private Button btnClear = null!;
    private Label lblEditing = null!;
    private Label lblCustomerHistoryTitle = null!;
    private int? editingId = null;

    public CustomersForm()
    {
        InitializeComponent();
        LoadCustomers();
    }

    private void InitializeComponent()
    {
        this.BackColor = PosTheme.BackgroundLight;
        this.Padding = new Padding(15);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55)); // Left: Form & Grid
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45)); // Right: Purchase History

        // Left Panel: CRUD Form + DataGrid
        var leftPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(15),
            Margin = new Padding(0, 0, 10, 0)
        };
        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 180)); // Form
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));  // Search
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grid

        // Form Group
        var grpForm = new GroupBox
        {
            Text = "📋 Agenda de Cliente (Agregar / Editar)",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };
        var formTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            ColumnCount = 4,
            RowCount = 3
        };
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 75));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 75));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        txtName = new TextBox { Font = PosTheme.BodyFont, Dock = DockStyle.Fill };
        txtPhone = new TextBox { Font = PosTheme.BodyFont, Dock = DockStyle.Fill };
        txtNotes = new TextBox { Font = PosTheme.BodyFont, Dock = DockStyle.Fill };
        lblEditing = new Label { Text = "", Font = PosTheme.SmallFont, ForeColor = PosTheme.TextSecondary, Dock = DockStyle.Fill };

        formTable.Controls.Add(new Label { Text = "Nombre:", Font = PosTheme.BodyFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 0);
        formTable.Controls.Add(txtName, 1, 0);
        formTable.Controls.Add(new Label { Text = "Teléfono:", Font = PosTheme.BodyFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 2, 0);
        formTable.Controls.Add(txtPhone, 3, 0);

        formTable.Controls.Add(new Label { Text = "Dirección:", Font = PosTheme.BodyFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 1);
        formTable.Controls.Add(txtNotes, 1, 1);
        formTable.SetColumnSpan(txtNotes, 3);

        var btnBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        btnSave = PosTheme.CreateActionButton("💾 Guardar", PosTheme.SuccessGreen, BtnSave_Click, 100, 38);
        btnDelete = PosTheme.CreateActionButton("🗑 Eliminar", PosTheme.DangerRed, BtnDelete_Click, 100, 38);
        btnDelete.Enabled = false;
        btnClear = PosTheme.CreateActionButton("📄 Nuevo", PosTheme.HeaderDark, (_, _) => ClearForm(), 100, 38);

        btnBar.Controls.Add(btnSave);
        btnBar.Controls.Add(btnDelete);
        btnBar.Controls.Add(btnClear);
        formTable.Controls.Add(lblEditing, 0, 2);
        formTable.SetColumnSpan(lblEditing, 2);
        formTable.Controls.Add(btnBar, 2, 2);
        formTable.SetColumnSpan(btnBar, 2);
        grpForm.Controls.Add(formTable);
        leftLayout.Controls.Add(grpForm, 0, 0);

        // Search Bar
        var pnlSearch = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };
        pnlSearch.Controls.Add(new Label { Text = "🔍 Buscar:", Font = PosTheme.BodyBoldFont, AutoSize = true, Margin = new Padding(0, 6, 10, 0) });
        txtSearch = new TextBox { Font = PosTheme.BodyFont, Width = 250 };
        txtSearch.TextChanged += (_, _) => LoadCustomers(txtSearch.Text);
        pnlSearch.Controls.Add(txtSearch);
        leftLayout.Controls.Add(pnlSearch, 0, 1);

        // Grid
        dgvCustomers = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        PosTheme.ApplyDataGridStyle(dgvCustomers);
        dgvCustomers.SelectionChanged += DgvCustomers_SelectionChanged;
        dgvCustomers.CellDoubleClick += DgvCustomers_CellDoubleClick;
        leftLayout.Controls.Add(dgvCustomers, 0, 2);

        leftPanel.Controls.Add(leftLayout);
        mainLayout.Controls.Add(leftPanel, 0, 0);

        // Right Panel: Customer Purchase History
        var rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(15)
        };
        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));  // Header title
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // History Grid

        lblCustomerHistoryTitle = new Label
        {
            Text = "📜 Historial de Compras del Cliente Seleccionado",
            Font = PosTheme.SubtitleFont,
            ForeColor = PosTheme.PrimaryDark,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        rightLayout.Controls.Add(lblCustomerHistoryTitle, 0, 0);

        dgvCustomerHistory = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        PosTheme.ApplyDataGridStyle(dgvCustomerHistory);
        rightLayout.Controls.Add(dgvCustomerHistory, 0, 1);

        rightPanel.Controls.Add(rightLayout);
        mainLayout.Controls.Add(rightPanel, 1, 0);

        this.Controls.Add(mainLayout);
    }

    private void LoadCustomers(string? search = null)
    {
        using var context = new AppDbContext();
        var query = context.Customers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || (c.Phone != null && c.Phone.Contains(search)));

        dgvCustomers.DataSource = query.OrderBy(c => c.Name).Select(c => new
        {
            c.Id,
            Nombre = c.Name,
            Telefono = c.Phone ?? "-",
            Dirección = c.Notes ?? "-",
            Registro = c.RegisteredDate.ToString("dd/MM/yyyy")
        }).ToList();

        if (dgvCustomers.Columns["Id"] is DataGridViewColumn idCol) idCol.Visible = false;
    }

    private void DgvCustomers_SelectionChanged(object? sender, EventArgs e)
    {
        var row = dgvCustomers.SelectedRows.Count > 0 ? dgvCustomers.SelectedRows[0] : dgvCustomers.CurrentRow;
        if (row == null) return;
        var idVal = row.Cells["Id"]?.Value;
        if (idVal == null || !int.TryParse(idVal.ToString(), out int customerId))
        {
            dgvCustomerHistory.DataSource = null;
            lblCustomerHistoryTitle.Text = "📜 Historial de Compras del Cliente Seleccionado";
            return;
        }
        LoadCustomerHistory(customerId);
    }

    private void LoadCustomerHistory(int customerId)
    {
        using var context = new AppDbContext();
        var customer = context.Customers.AsNoTracking().FirstOrDefault(c => c.Id == customerId);
        if (customer == null) return;

        lblCustomerHistoryTitle.Text = $"📜 Historial de Compras: {customer.Name}";

        var invoices = context.Invoices
            .AsNoTracking()
            .Where(i => i.CustomerId == customerId)
            .OrderByDescending(i => i.Date)
            .Select(i => new
            {
                Folio = i.Folio,
                Fecha = i.Date.ToString("dd/MM/yyyy HH:mm"),
                Pago = i.PaymentMethod,
                Total = i.Total
            }).ToList();

        dgvCustomerHistory.DataSource = null;
        dgvCustomerHistory.Columns.Clear();
        dgvCustomerHistory.DataSource = invoices;

        if (dgvCustomerHistory.Columns["Total"] is DataGridViewColumn totalCol)
        {
            totalCol.DefaultCellStyle.Format = "C2";
            totalCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
    }

    private void DgvCustomers_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;
        var row = dgvCustomers.Rows[e.RowIndex];
        var idCell = row.Cells["Id"];
        var nameCell = row.Cells["Nombre"];
        var phoneCell = row.Cells["Telefono"];
        var notesCell = row.Cells["Dirección"];
        if (idCell?.Value == null || nameCell?.Value == null) return;

        editingId = Convert.ToInt32(idCell.Value);
        txtName.Text = nameCell.Value.ToString() ?? "";
        txtPhone.Text = phoneCell?.Value?.ToString() == "-" ? "" : phoneCell?.Value?.ToString();
        txtNotes.Text = notesCell?.Value?.ToString() == "-" ? "" : notesCell?.Value?.ToString();
        lblEditing.Text = $"Editando ID: {editingId}";
        btnDelete.Enabled = true;
    }

    private void ClearForm()
    {
        editingId = null;
        txtName.Clear();
        txtPhone.Clear();
        txtNotes.Clear();
        lblEditing.Text = "";
        btnDelete.Enabled = false;
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            MessageBox.Show("El nombre del cliente es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var name = txtName.Text.Trim();
        var phone = string.IsNullOrWhiteSpace(txtPhone.Text) ? null : txtPhone.Text.Trim();
        var notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim();

        using var context = new AppDbContext();

        // Validar duplicados por nombre (case-insensitive)
        bool duplicate = context.Customers
            .Any(c => c.Name.ToLower() == name.ToLower() && c.Id != (editingId ?? 0));
        if (duplicate)
        {
            MessageBox.Show($"Ya existe un cliente con el nombre '{name}'.", "Duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (editingId.HasValue)
        {
            var customer = context.Customers.Find(editingId.Value);
            if (customer != null)
            {
                customer.Name = name;
                customer.Phone = phone;
                customer.Notes = notes;
                context.SaveChanges();
                MessageBox.Show("Cliente actualizado correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        else
        {
            var customer = new Customer
            {
                Name = name,
                Phone = phone,
                Notes = notes,
                RegisteredDate = DateTime.Now
            };
            context.Customers.Add(customer);
            context.SaveChanges();
            MessageBox.Show("Cliente agregado a la agenda.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        ClearForm();
        LoadCustomers(txtSearch.Text);

        // Notificar a las demas vistas (SalesForm, etc.) para que recarguen.
        DataChangedBus.RaiseCustomersChanged();
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (!editingId.HasValue) return;

        var result = MessageBox.Show("¿Está seguro de eliminar este cliente? Se eliminarán sus facturas asociadas.", "Confirmar",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (result == DialogResult.Yes)
        {
            using var context = new AppDbContext();
            var customer = context.Customers.Include(c => c.Invoices).FirstOrDefault(c => c.Id == editingId.Value);
            if (customer != null)
            {
                context.Customers.Remove(customer);
                context.SaveChanges();
                MessageBox.Show("Cliente eliminado.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            ClearForm();
            LoadCustomers(txtSearch.Text);

            // Limpiar historial y notificar a otras vistas
            lblCustomerHistoryTitle.Text = "📜 Historial de Compras del Cliente Seleccionado";
            dgvCustomerHistory.DataSource = null;
            DataChangedBus.RaiseCustomersChanged();
            DataChangedBus.RaiseInvoicesChanged();
        }
    }
}
