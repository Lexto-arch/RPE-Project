using System.Drawing;
using System.Windows.Forms;
using PosSystem.App.Forms;
using PosSystem.App.UI;

namespace PosSystem.App;

public partial class Form1 : Form
{
    private Panel sidebarPanel = null!;
    private Panel contentPanel = null!;
    private Panel headerPanel = null!;
    private Label lblClock = null!;
    private Label lblCurrentView = null!;
    private System.Windows.Forms.Timer clockTimer = null!;
    private Button? currentNavButton = null;

    private readonly Dictionary<string, Form> _activeForms = new();
    private Form? _currentForm;

    public Form1()
    {
        InitializeComponent();
        SetupShortcuts();
        // Load default view (Sales)
        NavigateTo<SalesForm>("🛒  Venta / Facturación (F1)", btnSales);
    }

    private void SetupShortcuts()
    {
        this.KeyPreview = true;
        this.KeyDown += (sender, e) =>
        {
            if (e.KeyCode == Keys.F1) NavigateTo<SalesForm>("🛒  Venta / Facturación (F1)", btnSales);
            else if (e.KeyCode == Keys.F2) NavigateTo<ProductsForm>("📦  Inventario de Prendas (F2)", btnProducts);
            else if (e.KeyCode == Keys.F3) NavigateTo<WeeklyReportForm>("📊  Reporte Semanal (F3)", btnWeekly);
            else if (e.KeyCode == Keys.F4) NavigateTo<InvoiceHistoryForm>("📜  Historial de Facturas (F4)", btnHistory);
        };
    }

    private void NavigateTo<T>(string title, Button navBtn) where T : Form, new()
    {
        string key = typeof(T).Name;

        if (currentNavButton != null)
        {
            currentNavButton.BackColor = PosTheme.SidebarDark;
            currentNavButton.ForeColor = Color.FromArgb(203, 213, 225); // Slate 300
        }

        currentNavButton = navBtn;
        currentNavButton.BackColor = PosTheme.AccentGold;
        currentNavButton.ForeColor = Color.White;

        lblCurrentView.Text = title;

        // Si navegamos de vuelta a la misma vista, refrescar sus datos
        // en lugar de solo "traerla al frente" (que es lo que causaba
        // que clientes/productos recien agregados no aparecieran).
        if (_currentForm is T sameView)
        {
            RefreshIfSupported(sameView);
            sameView.BringToFront();
            return;
        }

        // Limpiar contenido anterior (descartando el form viejo para evitar leaks)
        contentPanel.Controls.Clear();
        if (_currentForm != null && !_currentForm.IsDisposed)
        {
            _currentForm.Dispose();
        }

        if (!_activeForms.TryGetValue(key, out var form) || form.IsDisposed)
        {
            form = new T();
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Dock = DockStyle.Fill;
            _activeForms[key] = form;
        }

        contentPanel.Controls.Add(form);
        form.Show();
        form.BringToFront();
        _currentForm = form;

        // Refrescar inmediatamente para que la vista muestre datos actualizados
        RefreshIfSupported(form);
    }

    private static void RefreshIfSupported(Form form)
    {
        // Si el formulario expone LoadCustomers/LoadProducts (u otro metodo de
        // refresco), los invocamos para que re-lean la BD al entrar a la vista.
        if (form is SalesForm sales)
        {
            sales.LoadProducts();
        }
        else if (form is ProductsForm prod)
        {
            var m = typeof(ProductsForm).GetMethod("LoadProducts", new Type[] { });
            m?.Invoke(prod, null);
        }
        else if (form is InvoiceHistoryForm inv)
        {
            // Recargar el combo de clientes y la grilla de facturas
            var m1 = typeof(InvoiceHistoryForm).GetMethod("LoadCustomers", new Type[] { });
            var m2 = typeof(InvoiceHistoryForm).GetMethod("LoadInvoices", new Type[] { });
            m1?.Invoke(inv, null);
            m2?.Invoke(inv, null);
        }
    }
}
