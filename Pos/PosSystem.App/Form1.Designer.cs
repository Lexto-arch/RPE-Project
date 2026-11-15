using System.Drawing;
using System.Windows.Forms;
using PosSystem.App.Forms;
using PosSystem.App.UI;

namespace PosSystem.App;

partial class Form1
{
    private System.ComponentModel.IContainer components = null;

    private Button btnSales = null!;
    private Button btnProducts = null!;
    private Button btnWeekly = null!;
    private Button btnHistory = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.Text = "Sistema POS - American USA";
        this.Size = new Size(1366, 768);
        this.MinimumSize = new Size(1024, 650);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.WindowState = FormWindowState.Maximized;
        this.BackColor = PosTheme.BackgroundLight;

        // Header Panel
        headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 65,
            BackColor = PosTheme.PrimaryDark,
            Padding = new Padding(15, 0, 15, 0)
        };

        var titleBox = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 12, 0, 0)
        };

        var lblAppTitle = new Label
        {
            Text = "👕 AMERICAN USA",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            ForeColor = PosTheme.AccentGold,
            AutoSize = true,
            Margin = new Padding(0, 0, 15, 0)
        };

        lblCurrentView = new Label
        {
            Text = "🛒  Venta / Facturación",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 3, 0, 0)
        };

        titleBox.Controls.Add(lblAppTitle);
        titleBox.Controls.Add(lblCurrentView);
        headerPanel.Controls.Add(titleBox);

        var rightBox = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 15, 0, 0)
        };

        lblClock = new Label
        {
            Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(226, 232, 240),
            AutoSize = true,
            Margin = new Padding(15, 4, 0, 0)
        };

        var lblDbStatus = new Label
        {
            Text = "🟢 SQLite Conectado (Local)",
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            ForeColor = Color.FromArgb(74, 222, 128),
            AutoSize = true,
            Margin = new Padding(0, 5, 0, 0)
        };

        rightBox.Controls.Add(lblClock);
        rightBox.Controls.Add(lblDbStatus);
        headerPanel.Controls.Add(rightBox);

        // Sidebar Panel
        sidebarPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 240,
            BackColor = PosTheme.SidebarDark,
            Padding = new Padding(10, 15, 10, 15)
        };

        var navLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        btnSales = CreateNavButton("🛒  Venta / Factura (F1)", () => NavigateTo<SalesForm>("🛒  Venta / Facturación (F1)", btnSales));
        btnProducts = CreateNavButton("📦  Inventario Prendas (F2)", () => NavigateTo<ProductsForm>("📦  Inventario de Prendas (F2)", btnProducts));
        btnWeekly = CreateNavButton("📊  Reporte Semanal (F3)", () => NavigateTo<WeeklyReportForm>("📊  Reporte Semanal (F3)", btnWeekly));
        btnHistory = CreateNavButton("📜  Historial Facturas (F4)", () => NavigateTo<InvoiceHistoryForm>("📜  Historial de Facturas (F4)", btnHistory));

        navLayout.Controls.Add(btnSales);
        navLayout.Controls.Add(btnProducts);
        navLayout.Controls.Add(btnWeekly);
        navLayout.Controls.Add(btnHistory);

        var lblFooter = new Label
        {
            Text = "Sistema POS v2.0\nAmerican USA\nModo Local (SQLite)",
            Font = PosTheme.SmallFont,
            ForeColor = Color.FromArgb(148, 163, 184),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Bottom,
            Height = 60
        };

        sidebarPanel.Controls.Add(navLayout);
        sidebarPanel.Controls.Add(lblFooter);

        // Main Content Container
        contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.BackgroundLight,
            Padding = new Padding(10)
        };

        this.Controls.Add(contentPanel);
        this.Controls.Add(sidebarPanel);
        this.Controls.Add(headerPanel);

        // Timer for clock
        clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        clockTimer.Tick += (_, _) => lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
        clockTimer.Start();
    }

    private Button CreateNavButton(string text, Action onClick)
    {
        var btn = new Button
        {
            Text = text,
            Width = 220,
            Height = 50,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            BackColor = PosTheme.SidebarDark,
            ForeColor = Color.FromArgb(203, 213, 225),
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(15, 0, 0, 0),
            Margin = new Padding(0, 0, 0, 10)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (_, _) => onClick();
        return btn;
    }
}
