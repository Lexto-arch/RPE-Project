using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using PosSystem.App.Data;
using PosSystem.App.Models;
using PosSystem.App.Services;
using PosSystem.App.UI;

namespace PosSystem.App.Forms;

public class SalesForm : Form
{
    private TextBox txtProductSearch = null!;
    private FlowLayoutPanel pnlCategoriesBar = null!;
    private DataGridView dgvCart = null!;
    private Label lblSubtotal = null!;
    private Label lblTotal = null!;
    private Label lblItemCount = null!;
    private Button btnRemoveItem = null!;
    private Button btnPrintTicket = null!;
    private Button btnSaveOpenAccount = null!;
    private Button btnOpenAccounts = null!;
    private Button btnClear = null!;
    private ComboBox cmbPaymentMethod = null!;
    private NumericUpDown nudAmountPaid = null!;
    private NumericUpDown nudDiscount = null!;
    private Label lblChange = null!;
    private Button btnExactPay = null!;
    private FlowLayoutPanel pnlQuickProducts = null!;
    private Label lblEmptyState = null!;

    // Banner para cuenta abierta / apartado activo
    private Panel pnlActiveAccountBanner = null!;
    private Label lblActiveAccountInfo = null!;
    private Button btnExitActiveAccount = null!;

    private readonly List<SaleItem> _items = new();
    private List<Product> _allProducts = new();
    private string _selectedCategory = "TODAS";
    private bool _suppressReload;

    // Estado de cuenta abierta actual en edición (null si es venta nueva)
    private Invoice? _activeOpenInvoice;

    public class SaleItem
    {
        public int ProductId { get; set; }
        public string Code { get; set; } = "";
        public string ProductName { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Subtotal => Quantity * UnitPrice;
    }

    public SalesForm()
    {
        InitializeComponent();
        LoadProducts();
        UpdateTotals();
        UpdateOpenAccountsCount();

        // Suscribirse a cambios externos
        DataChangedBus.ProductsChanged += OnProductsChanged;
        DataChangedBus.InvoicesChanged += OnInvoicesChanged;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        DataChangedBus.ProductsChanged -= OnProductsChanged;
        DataChangedBus.InvoicesChanged -= OnInvoicesChanged;
        base.OnFormClosed(e);
    }

    private void OnProductsChanged(object? sender, EventArgs e) => SafeReload(LoadProducts);
    private void OnInvoicesChanged(object? sender, EventArgs e) => SafeReload(UpdateOpenAccountsCount);

    private void SafeReload(Action action)
    {
        if (_suppressReload || IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }

    private void InitializeComponent()
    {
        this.BackColor = PosTheme.BackgroundLight;
        this.Padding = new Padding(12);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43)); // Left: Catalog & Search
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57)); // Right: Cart, Payment & Actions

        // ==========================================
        // PANEL IZQUIERDO: Búsqueda, Categorías y Catálogo
        // ==========================================
        var leftPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 8, 0)
        };

        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));  // Búsqueda / Lector Código
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));  // Filtros de Categorías (Amplio y visible)
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Acceso Rápido Prendas
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));  // Método de Pago

        // 1. Selector de Producto / Lector Código
        var grpSearch = new GroupBox
        {
            Text = "🔍 Búsqueda / Lector de Código de Prenda",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };

        txtProductSearch = new TextBox
        {
            Font = new Font("Segoe UI", 11, FontStyle.Regular),
            Dock = DockStyle.Fill,
#if !NETFRAMEWORK
            PlaceholderText = "Escanear código (Enter) o buscar por nombre..."
#endif
        };
        txtProductSearch.TextChanged += (_, _) => FilterQuickProducts();
        txtProductSearch.KeyDown += TxtProductSearch_KeyDown;

        var pnlSearchWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 5, 8, 8) };
        pnlSearchWrap.Controls.Add(txtProductSearch);
        grpSearch.Controls.Add(pnlSearchWrap);
        leftLayout.Controls.Add(grpSearch, 0, 0);

        // 2. Barra de Categorías Rápidas
        pnlCategoriesBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(2, 4, 2, 4)
        };
        CreateCategoryButtons();
        leftLayout.Controls.Add(pnlCategoriesBar, 0, 1);

        // 3. Grid de Botones Rápidos de Prendas
        var grpQuick = new GroupBox
        {
            Text = "👕 Prendas y Artículos Registrados (Clic para agregar)",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };
        pnlQuickProducts = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(5)
        };
        lblEmptyState = new Label
        {
            Text = "No hay prendas registradas en esta categoría.\nVe a 'Inventario' (F2) para agregar prendas.",
            Font = PosTheme.BodyFont,
            ForeColor = PosTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill,
            Visible = false
        };
        pnlQuickProducts.Controls.Add(lblEmptyState);
        grpQuick.Controls.Add(pnlQuickProducts);
        leftLayout.Controls.Add(grpQuick, 0, 2);

        // 4. Método de Pago
        var grpPaymentMethod = new GroupBox
        {
            Text = "💳 Método de Pago",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };
        var pnlOpts = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(5, 0, 5, 0)
        };
        pnlOpts.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        pnlOpts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        cmbPaymentMethod = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = PosTheme.BodyBoldFont,
            Dock = DockStyle.Fill,
            Items = { "Efectivo", "Transferencia", "Tarjeta", "Crédito" }
        };
        cmbPaymentMethod.SelectedIndex = 0;
        cmbPaymentMethod.SelectedIndexChanged += (_, _) =>
        {
            if (cmbPaymentMethod.Text != "Efectivo")
            {
                decimal subtotal = _items.Sum(i => i.Subtotal);
                decimal discountAmount = CalculateDiscountAmount(subtotal);
                nudAmountPaid.Value = Math.Max(0, subtotal - discountAmount);
            }
            UpdateChange();
        };

        pnlOpts.Controls.Add(new Label { Text = "Forma:", Font = PosTheme.BodyBoldFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 0);
        pnlOpts.Controls.Add(cmbPaymentMethod, 1, 0);
        grpPaymentMethod.Controls.Add(pnlOpts);
        leftLayout.Controls.Add(grpPaymentMethod, 0, 3);

        leftPanel.Controls.Add(leftLayout);
        mainLayout.Controls.Add(leftPanel, 0, 0);

        // ==========================================
        // PANEL DERECHO: Carrito, Totales, Cambio y Acciones
        // ==========================================
        var rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(12),
            Margin = new Padding(0)
        };

        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));  // Barra superior (Apartados)
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));  // Contador prendas
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // DataGrid Carrito (Editable)
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 140)); // Totales y Vuelto Card
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));  // Botones de Acción (Responsive)

        // 0. Barra superior de apartados / cuentas
        var topBarLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 4)
        };
        topBarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        topBarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        btnOpenAccounts = PosTheme.CreateActionButton("📋 Apartados / Cuentas (0)", PosTheme.HeaderDark, BtnOpenAccounts_Click, 210, 36);
        btnOpenAccounts.Font = PosTheme.BodyBoldFont;
        topBarLayout.Controls.Add(btnOpenAccounts, 0, 0);

        pnlActiveAccountBanner = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(254, 243, 199),
            Visible = false,
            Padding = new Padding(4)
        };
        var bannerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        bannerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bannerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));

        lblActiveAccountInfo = new Label
        {
            Text = "📌 CUENTA / APARTADO ACTIVO",
            Font = PosTheme.BodyBoldFont,
            ForeColor = Color.FromArgb(146, 64, 14),
            TextAlign = ContentAlignment.MiddleLeft,
            Dock = DockStyle.Fill
        };
        btnExitActiveAccount = PosTheme.CreateActionButton("✖ Salir", PosTheme.DangerRed, (_, _) => ExitActiveAccountContext(), 90, 28);
        btnExitActiveAccount.Font = PosTheme.SmallFont;

        bannerLayout.Controls.Add(lblActiveAccountInfo, 0, 0);
        bannerLayout.Controls.Add(btnExitActiveAccount, 1, 0);
        pnlActiveAccountBanner.Controls.Add(bannerLayout);

        topBarLayout.Controls.Add(pnlActiveAccountBanner, 1, 0);
        rightLayout.Controls.Add(topBarLayout, 0, 0);

        // 1. Contador de prendas en carrito
        lblItemCount = new Label
        {
            Text = "🛒 0 prendas en el carrito",
            Font = PosTheme.SubtitleFont,
            ForeColor = PosTheme.PrimaryDark,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Color.FromArgb(241, 245, 249),
            Padding = new Padding(10, 0, 0, 0)
        };
        rightLayout.Controls.Add(lblItemCount, 0, 1);

        // 2. DataGrid Carrito (Permite editar Cantidad y Precio Unitario al instante)
        dgvCart = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EditMode = DataGridViewEditMode.EditOnEnter
        };
        PosTheme.ApplyDataGridStyle(dgvCart);
        dgvCart.CellValueChanged += DgvCart_CellValueChanged;
        dgvCart.CellValidating += DgvCart_CellValidating;
        dgvCart.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (dgvCart.IsCurrentCellDirty) dgvCart.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        rightLayout.Controls.Add(dgvCart, 0, 2);

        // 3. Card de Totales, Dinero Recibido y Cambio
        var totalsCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(241, 245, 249),
            Padding = new Padding(10, 6, 10, 6),
            Margin = new Padding(0, 4, 0, 4)
        };
        var totalsLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3
        };
        totalsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        totalsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        totalsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        totalsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        totalsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

        lblTotal = new Label
        {
            Text = "TOTAL: $0.00",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = PosTheme.SuccessGreen,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        btnRemoveItem = PosTheme.CreateActionButton("🗑 Quitar Selección", PosTheme.DangerRed, (_, _) => RemoveSelectedItem(), 150, 32);
        btnRemoveItem.Dock = DockStyle.Right;

        // Panel de Descuento
        var pnlDiscountRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };

        var lblDescuento = new Label
        {
            Text = "🏷️ Descuento (%):",
            Font = PosTheme.BodyBoldFont,
            ForeColor = PosTheme.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 6, 3, 0)
        };

        nudDiscount = new NumericUpDown
        {
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            DecimalPlaces = 0,
            Maximum = 100M,
            Minimum = 0M,
            Value = 0M,
            Width = 70,
            Height = 30,
            Margin = new Padding(0, 2, 5, 0)
        };
        nudDiscount.ValueChanged += (_, _) => UpdateTotals();
        nudDiscount.KeyUp += (_, _) => UpdateTotals();
        nudDiscount.Enter += (_, _) => nudDiscount.Select(0, nudDiscount.Text.Length);

        pnlDiscountRow.Controls.Add(lblDescuento);
        pnlDiscountRow.Controls.Add(nudDiscount);

        lblSubtotal = new Label
        {
            Text = "Subtotal: $0.00",
            Font = PosTheme.BodyBoldFont,
            ForeColor = PosTheme.TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 0, 4, 0)
        };

        // Panel Izquierdo de Efectivo Recibido
        var pnlPaymentRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };

        var lblRecibido = new Label
        {
            Text = "💵 Recibido: $",
            Font = PosTheme.BodyBoldFont,
            ForeColor = PosTheme.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 6, 3, 0)
        };

        nudAmountPaid = new NumericUpDown
        {
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            DecimalPlaces = 2,
            Maximum = 999999.99M,
            Minimum = 0M,
            Value = 0M,
            Width = 100,
            Height = 30,
            Margin = new Padding(0, 2, 5, 0)
        };
        nudAmountPaid.ValueChanged += (_, _) => UpdateChange();
        nudAmountPaid.KeyUp += (_, _) => UpdateChange();
        nudAmountPaid.Enter += (_, _) => nudAmountPaid.Select(0, nudAmountPaid.Text.Length);

        btnExactPay = new Button
        {
            Text = "Exacto",
            Font = PosTheme.SmallFont,
            BackColor = PosTheme.InfoBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Width = 75,
            Height = 28,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 2, 3, 0)
        };
        btnExactPay.FlatAppearance.BorderSize = 0;
        btnExactPay.Click += (_, _) => SetExactPayment();

        pnlPaymentRow.Controls.Add(lblRecibido);
        pnlPaymentRow.Controls.Add(nudAmountPaid);
        pnlPaymentRow.Controls.Add(btnExactPay);

        // Panel Derecho de Cambio / Vuelto
        var pnlChangeBox = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        lblChange = new Label
        {
            Text = "💰 VUELTO: $0.00",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = PosTheme.SuccessGreen,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            Margin = new Padding(0, 2, 0, 0)
        };
        pnlChangeBox.Controls.Add(lblChange);

        totalsLayout.Controls.Add(lblTotal, 0, 0);
        totalsLayout.Controls.Add(btnRemoveItem, 1, 0);
        totalsLayout.Controls.Add(pnlDiscountRow, 0, 1);
        totalsLayout.Controls.Add(lblSubtotal, 1, 1);
        totalsLayout.Controls.Add(pnlPaymentRow, 0, 2);
        totalsLayout.Controls.Add(pnlChangeBox, 1, 2);

        totalsCard.Controls.Add(totalsLayout);
        rightLayout.Controls.Add(totalsCard, 0, 3);

        // 4. Botones de Acción Principales (TableLayoutPanel Responsive para evitar recortes)
        var actionTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 3, 0, 0)
        };
        actionTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28)); // Nueva Venta
        actionTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36)); // Guardar Apartado (Azul)
        actionTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36)); // Imprimir / Cobrar (Oro)

        btnClear = PosTheme.CreateActionButton("🔄 NUEVA VENTA", PosTheme.HeaderDark, (_, _) => ClearSale());
        btnClear.Dock = DockStyle.Fill;
        btnClear.Margin = new Padding(2);

        btnSaveOpenAccount = PosTheme.CreateActionButton("📌 GUARDAR APARTADO", PosTheme.InfoBlue, BtnSaveOpenAccount_Click);
        btnSaveOpenAccount.Dock = DockStyle.Fill;
        btnSaveOpenAccount.Margin = new Padding(2);

        btnPrintTicket = PosTheme.CreateActionButton("🖨 COBRAR / TICKET", PosTheme.AccentGold, BtnPrintTicket_Click);
        btnPrintTicket.Dock = DockStyle.Fill;
        btnPrintTicket.Margin = new Padding(2);

        actionTable.Controls.Add(btnClear, 0, 0);
        actionTable.Controls.Add(btnSaveOpenAccount, 1, 0);
        actionTable.Controls.Add(btnPrintTicket, 2, 0);

        rightLayout.Controls.Add(actionTable, 0, 4);

        rightPanel.Controls.Add(rightLayout);
        mainLayout.Controls.Add(rightPanel, 1, 0);

        this.Controls.Add(mainLayout);
    }

    private void CreateCategoryButtons()
    {
        pnlCategoriesBar.Controls.Clear();
        string[] categories = new[] { "TODAS", "Ropa $1", "Ropa $2", "Ropa General", "Zapatos", "Bolsos", "Juguetes", "Accesorios" };

        foreach (var cat in categories)
        {
            var btn = new Button
            {
                Text = cat,
                AutoSize = true,
                Height = 34,
                Font = PosTheme.BodyBoldFont,
                FlatStyle = FlatStyle.Flat,
                BackColor = (_selectedCategory == cat) ? PosTheme.InfoBlue : Color.White,
                ForeColor = (_selectedCategory == cat) ? Color.White : PosTheme.TextPrimary,
                Cursor = Cursors.Hand,
                Margin = new Padding(2, 2, 4, 2),
                Padding = new Padding(8, 0, 8, 0)
            };
            btn.FlatAppearance.BorderColor = (_selectedCategory == cat) ? PosTheme.InfoBlue : PosTheme.BorderColor;
            btn.FlatAppearance.BorderSize = 1;

            var currentCat = cat;
            btn.Click += (_, _) =>
            {
                _selectedCategory = currentCat;
                CreateCategoryButtons();
                FilterQuickProducts();
            };
            pnlCategoriesBar.Controls.Add(btn);
        }
    }

    private void TxtProductSearch_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            string query = txtProductSearch.Text.Trim();
            if (string.IsNullOrEmpty(query)) return;

            // 1. Buscar coincidencia exacta por Código de prenda / barras
            var matchByCode = _allProducts.FirstOrDefault(p =>
                !string.IsNullOrEmpty(p.Code) && string.Equals(p.Code, query, StringComparison.OrdinalIgnoreCase));

            if (matchByCode != null)
            {
                AddProductToCart(matchByCode, 1);
                txtProductSearch.Clear();
                return;
            }

            // 2. Si no es exacto por código, buscar coincidencia por nombre o código parcial
            var match = _allProducts.FirstOrDefault(p =>
                (!string.IsNullOrEmpty(p.Code) && p.Code.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                p.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);

            if (match != null)
            {
                AddProductToCart(match, 1);
                txtProductSearch.Clear();
            }
            else
            {
                MessageBox.Show($"No se encontró ninguna prenda con el código o nombre '{query}'.", "Prenda no encontrada", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }

    public void LoadProducts()
    {
        try
        {
            _suppressReload = true;

            using var context = new AppDbContext();
            _allProducts.Clear();
            _allProducts.AddRange(context.Products.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Category).ThenBy(p => p.Name).ToList());

            FilterQuickProducts();
        }
        finally
        {
            _suppressReload = false;
        }
    }

    private void UpdateOpenAccountsCount()
    {
        try
        {
            using var context = new AppDbContext();
            int count = context.Invoices.Count(i => i.Status == "Abierta");
            btnOpenAccounts.Text = $"📋 Apartados / Cuentas ({count})";
            btnOpenAccounts.BackColor = count > 0 ? PosTheme.AccentGold : PosTheme.HeaderDark;
        }
        catch
        {
            // Ignorar errores al verificar conteo
        }
    }

    private void FilterQuickProducts()
    {
        var searchText = txtProductSearch.Text.Trim();
        var visibleProducts = _allProducts.AsEnumerable();

        if (_selectedCategory != "TODAS")
        {
            visibleProducts = visibleProducts.Where(p =>
                p.Category != null && p.Category.IndexOf(_selectedCategory, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            visibleProducts = visibleProducts.Where(p =>
                (!string.IsNullOrEmpty(p.Code) && p.Code.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0) ||
                p.Name.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (p.Category != null && p.Category.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0));
        }

        var list = visibleProducts.ToList();

        pnlQuickProducts.Controls.Clear();
        lblEmptyState.Visible = list.Count == 0;
        if (lblEmptyState.Parent != null) pnlQuickProducts.Controls.Add(lblEmptyState);

        foreach (var prod in list)
        {
            string codeTag = !string.IsNullOrEmpty(prod.Code) ? $"[{prod.Code}]\n" : "";
            var btn = new Button
            {
                Text = $"{codeTag}{prod.Name}\n${prod.Price:F2}\nStock: {prod.StockQuantity}",
                Width = 125,
                Height = 75,
                Font = PosTheme.BodyBoldFont,
                BackColor = PosTheme.BackgroundLight,
                ForeColor = PosTheme.PrimaryDark,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(3)
            };
            btn.FlatAppearance.BorderColor = PosTheme.BorderColor;
            var currentProd = prod;
            btn.Click += (_, _) =>
            {
                AddProductToCart(currentProd, 1);
            };
            pnlQuickProducts.Controls.Add(btn);
        }
    }

    private void AddProductToCart(Product product, int quantity)
    {
        int currentInCart = _items.Where(i => i.ProductId == product.Id).Sum(i => i.Quantity);
        int available = product.StockQuantity - currentInCart;

        if (_activeOpenInvoice != null)
        {
            int alreadyReservedInAccount = _activeOpenInvoice.Items
                .Where(it => it.ProductId == product.Id)
                .Sum(it => it.Quantity);
            available += alreadyReservedInAccount;
        }

        if (available < quantity)
        {
            MessageBox.Show($"Stock insuficiente para '{product.Name}'. Disponible: {available}.", "Inventario", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (product.StockQuantity <= product.MinimumStock)
        {
            MessageBox.Show($"Aviso: '{product.Name}' está en stock mínimo ({product.StockQuantity}).", "Stock mínimo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        var existing = _items.FirstOrDefault(i => i.ProductId == product.Id);
        if (existing != null)
        {
            existing.Quantity += quantity;
        }
        else
        {
            _items.Add(new SaleItem
            {
                ProductId = product.Id,
                Code = string.IsNullOrWhiteSpace(product.Code) ? $"PRD-{product.Id:D4}" : product.Code,
                ProductName = product.Name,
                Quantity = quantity,
                UnitPrice = product.Price
            });
        }

        RefreshCartGrid();
        UpdateTotals();
    }

    private void RemoveSelectedItem()
    {
        if (dgvCart.CurrentRow != null && dgvCart.CurrentRow.Index < _items.Count)
        {
            _items.RemoveAt(dgvCart.CurrentRow.Index);
            RefreshCartGrid();
            UpdateTotals();
        }
    }

    private BindingList<SaleItem> _cartBinding = null!;

    private void RefreshCartGrid()
    {
        dgvCart.DataSource = null;

        if (_cartBinding == null) _cartBinding = new BindingList<SaleItem>(_items);
        _cartBinding.RaiseListChangedEvents = true;
        dgvCart.DataSource = _cartBinding;

        if (dgvCart.Columns["Code"] is DataGridViewColumn cCol)
        {
            cCol.HeaderText = "Código";
            cCol.ReadOnly = true;
            cCol.Width = 75;
        }

        if (dgvCart.Columns["ProductName"] is DataGridViewColumn nCol)
        {
            nCol.HeaderText = "Prenda / Artículo";
            nCol.ReadOnly = true;
            nCol.FillWeight = 160;
        }

        if (dgvCart.Columns["Quantity"] is DataGridViewColumn qCol)
        {
            qCol.HeaderText = "Cant.";
            qCol.Width = 55;
            qCol.ReadOnly = false;
            qCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        // PRECIO EDITABLE DIRECTAMENTE EN EL CARRITO (Para zapatos, bolsos, juguetes, etc.)
        if (dgvCart.Columns["UnitPrice"] is DataGridViewColumn pCol)
        {
            pCol.HeaderText = "Precio Unit. (Editable)";
            pCol.ReadOnly = false;
            pCol.DefaultCellStyle.Format = "C2";
            pCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            pCol.FillWeight = 85;
        }

        if (dgvCart.Columns["Subtotal"] is DataGridViewColumn sCol)
        {
            sCol.HeaderText = "Subtotal";
            sCol.ReadOnly = true;
            sCol.DefaultCellStyle.Format = "C2";
            sCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            sCol.FillWeight = 85;
        }

        if (dgvCart.Columns["ProductId"] is DataGridViewColumn idCol) idCol.Visible = false;

        UpdateTotals();
    }

    private void DgvCart_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _items.Count) return;
        var colName = dgvCart.Columns[e.ColumnIndex].Name;

        var item = _items[e.RowIndex];

        if (colName == "Quantity")
        {
            if (item.Quantity < 1) item.Quantity = 1;

            using var context = new AppDbContext();
            var product = context.Products.FirstOrDefault(p => p.Id == item.ProductId);
            if (product != null)
            {
                int available = product.StockQuantity;
                if (_activeOpenInvoice != null)
                {
                    var prevItem = _activeOpenInvoice.Items.FirstOrDefault(it => it.ProductId == item.ProductId);
                    if (prevItem != null) available += prevItem.Quantity;
                }

                if (item.Quantity > available)
                {
                    item.Quantity = available;
                    MessageBox.Show($"La cantidad máxima disponible para '{product.Name}' es {available}.", "Inventario", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
        else if (colName == "UnitPrice")
        {
            if (item.UnitPrice < 0) item.UnitPrice = 0;
        }

        dgvCart.InvalidateRow(e.RowIndex);
        UpdateTotals();
    }

    private void DgvCart_CellValidating(object? sender, DataGridViewCellValidatingEventArgs e)
    {
        var colName = dgvCart.Columns[e.ColumnIndex].Name;
        string? rawValue = e.FormattedValue?.ToString()?.Replace("$", "").Trim();

        if (colName == "Quantity")
        {
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                if (e.RowIndex >= 0 && e.RowIndex < _items.Count)
                {
                    _items[e.RowIndex].Quantity = 1;
                    RefreshCartGrid();
                }
                return;
            }

            if (!int.TryParse(rawValue, out int qty) || qty < 1)
            {
                e.Cancel = true;
                MessageBox.Show("La cantidad debe ser un número entero mayor o igual a 1.",
                    "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        else if (colName == "UnitPrice")
        {
            if (!decimal.TryParse(rawValue, out decimal price) || price < 0)
            {
                e.Cancel = true;
                MessageBox.Show("El precio unitario debe ser un monto válido mayor o igual a 0.",
                    "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private decimal CalculateDiscountAmount(decimal subtotal)
    {
        if (subtotal <= 0 || nudDiscount.Value <= 0) return 0M;
        decimal percent = Math.Clamp(nudDiscount.Value, 0M, 100M);
        return Math.Round(subtotal * (percent / 100M), 2);
    }

    private void SetExactPayment()
    {
        decimal subtotal = _items.Sum(i => i.Subtotal);
        decimal discountAmount = CalculateDiscountAmount(subtotal);
        decimal total = Math.Max(0, subtotal - discountAmount);
        nudAmountPaid.Value = total;
        UpdateChange();
    }

    private void UpdateChange()
    {
        decimal subtotal = _items.Sum(i => i.Subtotal);
        decimal discountAmount = CalculateDiscountAmount(subtotal);
        decimal total = Math.Max(0, subtotal - discountAmount);
        decimal paid = nudAmountPaid.Value;

        if (paid == 0)
        {
            lblChange.Text = "💰 VUELTO: $0.00";
            lblChange.ForeColor = PosTheme.TextSecondary;
        }
        else if (paid >= total)
        {
            decimal change = paid - total;
            lblChange.Text = $"💰 VUELTO: ${change:F2}";
            lblChange.ForeColor = PosTheme.SuccessGreen;
        }
        else
        {
            decimal missing = total - paid;
            lblChange.Text = $"⚠️ FALTAN: ${missing:F2}";
            lblChange.ForeColor = PosTheme.DangerRed;
        }
    }

    private void UpdateTotals()
    {
        decimal subtotal = _items.Sum(i => i.Subtotal);
        decimal discountPercent = Math.Clamp(nudDiscount.Value, 0M, 100M);
        decimal discountAmount = CalculateDiscountAmount(subtotal);
        decimal total = Math.Max(0, subtotal - discountAmount);
        int totalQty = _items.Sum(i => i.Quantity);

        lblItemCount.Text = $"🛒 {totalQty} prenda/producto{(totalQty == 1 ? "" : "s")} en el carrito";
        lblSubtotal.Text = discountPercent > 0
            ? $"Subtotal: ${subtotal:F2}  (Desc {discountPercent:G29}%: -${discountAmount:F2})"
            : $"Subtotal: ${subtotal:F2}";
        lblTotal.Text = $"TOTAL: ${total:F2}";
        lblTotal.ForeColor = total > 0 ? PosTheme.SuccessGreen : PosTheme.TextSecondary;

        UpdateChange();
    }

    private void BtnOpenAccounts_Click(object? sender, EventArgs e)
    {
        using var openAccountsForm = new OpenAccountsForm();
        if (openAccountsForm.ShowDialog() == DialogResult.OK && openAccountsForm.SelectedInvoice != null)
        {
            LoadOpenInvoiceIntoCart(openAccountsForm.SelectedInvoice);
        }
        else
        {
            UpdateOpenAccountsCount();
        }
    }

    private void LoadOpenInvoiceIntoCart(Invoice invoice)
    {
        _activeOpenInvoice = invoice;

        _items.Clear();
        foreach (var item in invoice.Items)
        {
            _items.Add(new SaleItem
            {
                ProductId = item.ProductId,
                Code = string.IsNullOrWhiteSpace(item.Product?.Code) ? $"PRD-{item.ProductId:D4}" : item.Product.Code,
                ProductName = item.Product?.Name ?? "Prenda",
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            });
        }

        lblActiveAccountInfo.Text = $"📌 EDITANDO APARTADO: {invoice.AccountName} ({invoice.Folio})";
        pnlActiveAccountBanner.Visible = true;

        btnPrintTicket.Text = "🖨 CONCLUIR Y COBRAR";
        btnSaveOpenAccount.Text = "💾 GUARDAR CAMBIOS";

        if (!string.IsNullOrEmpty(invoice.PaymentMethod) && cmbPaymentMethod.Items.Contains(invoice.PaymentMethod))
        {
            cmbPaymentMethod.SelectedItem = invoice.PaymentMethod;
        }

        if (invoice.Subtotal > 0 && invoice.Discount > 0)
        {
            nudDiscount.Value = Math.Clamp(Math.Round((invoice.Discount / invoice.Subtotal) * 100M, 2), 0M, 100M);
        }
        else
        {
            nudDiscount.Value = 0;
        }

        RefreshCartGrid();
        UpdateTotals();
    }

    private void ExitActiveAccountContext()
    {
        _activeOpenInvoice = null;
        pnlActiveAccountBanner.Visible = false;
        btnPrintTicket.Text = "🖨 COBRAR / TICKET";
        btnSaveOpenAccount.Text = "📌 GUARDAR APARTADO";
        ClearSale();
    }

    private void BtnSaveOpenAccount_Click(object? sender, EventArgs e)
    {
        if (_items.Count == 0)
        {
            MessageBox.Show("Agregue al menos una prenda al carrito para guardar el apartado o cuenta pendiente.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            using var context = new AppDbContext();

            if (_activeOpenInvoice == null)
            {
                // ABRIR NUEVO APARTADO / CUENTA PENDIENTE
                int countOpen = context.Invoices.Count(i => i.Status == "Abierta") + 1;
                string defaultName = $"Apartado {countOpen}";

                string? accountName = PromptDialog.Show("Guardar Cuenta / Apartado", "Nombre del Cliente o Referencia de Apartado:", defaultName);
                if (string.IsNullOrWhiteSpace(accountName)) return;

                var lastInvoice = context.Invoices.OrderByDescending(i => i.Id).FirstOrDefault();
                int folioNum = (lastInvoice?.Id ?? 0) + 1;
                string folio = $"POS-{folioNum:D5}";

                decimal subtotal = _items.Sum(i => i.Subtotal);
                decimal discountAmount = CalculateDiscountAmount(subtotal);
                decimal total = Math.Max(0, subtotal - discountAmount);

                // Descontar inventario
                foreach (var item in _items)
                {
                    var product = context.Products.FirstOrDefault(p => p.Id == item.ProductId);
                    if (product != null)
                    {
                        if (product.StockQuantity < item.Quantity)
                            throw new InvalidOperationException($"Stock insuficiente para '{product.Name}'. Disponible: {product.StockQuantity}.");

                        product.StockQuantity -= item.Quantity;
                    }
                }

                var newInvoice = new Invoice
                {
                    Folio = folio,
                    AccountName = accountName,
                    Status = "Abierta",
                    Date = DateTime.Now,
                    Discount = discountAmount,
                    Subtotal = subtotal,
                    Total = total,
                    PaymentMethod = cmbPaymentMethod.Text
                };

                foreach (var item in _items)
                {
                    newInvoice.Items.Add(new InvoiceItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Subtotal = item.Subtotal
                    });
                }

                context.Invoices.Add(newInvoice);
                context.SaveChanges();

                MessageBox.Show($"Apartado '{accountName}' guardado correctamente.", "Apartado Registrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                // ACTUALIZAR APARTADO EXISTENTE
                var dbInvoice = context.Invoices
                    .Include(i => i.Items)
                    .FirstOrDefault(i => i.Id == _activeOpenInvoice.Id);

                if (dbInvoice == null)
                    throw new InvalidOperationException("El apartado seleccionado ya no existe.");

                // Ajustar stock (devolver lo anterior, descontar lo nuevo)
                foreach (var oldItem in dbInvoice.Items)
                {
                    var prod = context.Products.FirstOrDefault(p => p.Id == oldItem.ProductId);
                    if (prod != null)
                    {
                        prod.StockQuantity += oldItem.Quantity;
                    }
                }

                foreach (var newItem in _items)
                {
                    var prod = context.Products.FirstOrDefault(p => p.Id == newItem.ProductId);
                    if (prod != null)
                    {
                        if (prod.StockQuantity < newItem.Quantity)
                            throw new InvalidOperationException($"Stock insuficiente para '{prod.Name}'. Disponible: {prod.StockQuantity}.");

                        prod.StockQuantity -= newItem.Quantity;
                    }
                }

                context.InvoiceItems.RemoveRange(dbInvoice.Items);
                dbInvoice.Items.Clear();

                decimal subtotal = _items.Sum(i => i.Subtotal);
                decimal discountAmount = CalculateDiscountAmount(subtotal);
                decimal total = Math.Max(0, subtotal - discountAmount);

                dbInvoice.Discount = discountAmount;
                dbInvoice.Subtotal = subtotal;
                dbInvoice.Total = total;
                dbInvoice.PaymentMethod = cmbPaymentMethod.Text;
                dbInvoice.Status = "Abierta";

                foreach (var item in _items)
                {
                    dbInvoice.Items.Add(new InvoiceItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Subtotal = item.Subtotal
                    });
                }

                context.SaveChanges();
                MessageBox.Show($"Cambios guardados en el apartado '{dbInvoice.AccountName}'.", "Apartado Actualizado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            ExitActiveAccountContext();
            DataChangedBus.RaiseInvoicesChanged();
            DataChangedBus.RaiseProductsChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al guardar apartado: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Invoice SaveInvoice()
    {
        using var context = new AppDbContext();

        if (_activeOpenInvoice != null)
        {
            // Concluir cuenta/apartado existente
            var dbInvoice = context.Invoices
                .Include(i => i.Items)
                .FirstOrDefault(i => i.Id == _activeOpenInvoice.Id);

            if (dbInvoice == null)
                throw new InvalidOperationException("El apartado seleccionado ya no existe.");

            // Ajustar stock
            foreach (var oldItem in dbInvoice.Items)
            {
                var prod = context.Products.FirstOrDefault(p => p.Id == oldItem.ProductId);
                if (prod != null)
                {
                    prod.StockQuantity += oldItem.Quantity;
                }
            }

            foreach (var newItem in _items)
            {
                var prod = context.Products.FirstOrDefault(p => p.Id == newItem.ProductId);
                if (prod != null)
                {
                    if (prod.StockQuantity < newItem.Quantity)
                        throw new InvalidOperationException($"Stock insuficiente para '{prod.Name}'. Disponible: {prod.StockQuantity}.");

                    prod.StockQuantity -= newItem.Quantity;
                }
            }

            context.InvoiceItems.RemoveRange(dbInvoice.Items);
            dbInvoice.Items.Clear();

            decimal subtotal = _items.Sum(i => i.Subtotal);
            decimal discountAmount = CalculateDiscountAmount(subtotal);
            decimal total = Math.Max(0, subtotal - discountAmount);

            dbInvoice.Discount = discountAmount;
            dbInvoice.Subtotal = subtotal;
            dbInvoice.Total = total;
            dbInvoice.PaymentMethod = cmbPaymentMethod.Text;
            dbInvoice.Status = "Concluida";

            foreach (var item in _items)
            {
                dbInvoice.Items.Add(new InvoiceItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Subtotal = item.Subtotal
                });
            }

            context.SaveChanges();

            foreach (var item in dbInvoice.Items)
                context.Entry(item).Reference(it => it.Product).Load();

            return dbInvoice;
        }
        else
        {
            // Nueva venta concluida directamente
            var lastInvoice = context.Invoices.OrderByDescending(i => i.Id).FirstOrDefault();
            int folioNum = (lastInvoice?.Id ?? 0) + 1;
            string folio = $"POS-{folioNum:D5}";

            decimal subtotal = _items.Sum(i => i.Subtotal);
            decimal discountAmount = CalculateDiscountAmount(subtotal);
            decimal total = Math.Max(0, subtotal - discountAmount);

            foreach (var item in _items)
            {
                var product = context.Products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product == null)
                    throw new InvalidOperationException($"La prenda '{item.ProductName}' ya no existe en el catálogo.");

                if (product.StockQuantity < item.Quantity)
                    throw new InvalidOperationException($"Stock insuficiente para '{product.Name}'. Disponible: {product.StockQuantity}.");

                product.StockQuantity -= item.Quantity;
            }

            var invoice = new Invoice
            {
                Folio = folio,
                Date = DateTime.Now,
                Discount = discountAmount,
                Subtotal = subtotal,
                Total = total,
                PaymentMethod = cmbPaymentMethod.Text,
                Status = "Concluida"
            };

            foreach (var item in _items)
            {
                invoice.Items.Add(new InvoiceItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Subtotal = item.Subtotal
                });
            }

            context.Invoices.Add(invoice);
            context.SaveChanges();

            foreach (var item in invoice.Items)
                context.Entry(item).Reference(it => it.Product).Load();

            return invoice;
        }
    }

    private string BuildTicketHtml(Invoice invoice)
    {
        string payMethod = invoice.PaymentMethod ?? "Efectivo";
        string fecha = invoice.Date.ToString("dd/MM/yyyy HH:mm");
        string folio = invoice.Folio;
        string refTag = !string.IsNullOrWhiteSpace(invoice.AccountName) ? $"<div class='center'>Ref / Apartado: {System.Net.WebUtility.HtmlEncode(invoice.AccountName)}</div>" : "";
        var customerName = System.Net.WebUtility.HtmlEncode(invoice.Customer?.Name ?? "Público General");

        var rows = new System.Text.StringBuilder();
        foreach (var item in invoice.Items)
        {
            rows.Append($"<tr><td>{item.Quantity}</td><td>{System.Net.WebUtility.HtmlEncode(item.Product?.Name ?? "Prenda")}</td>" +
                        $"<td>${item.UnitPrice:F2}</td><td>${item.Subtotal:F2}</td></tr>");
        }

        decimal paidAmount = nudAmountPaid.Value;
        decimal changeAmount = paidAmount >= invoice.Total ? (paidAmount - invoice.Total) : 0M;

        string paymentBreakdownHtml = "";
        if (paidAmount > 0)
        {
            paymentBreakdownHtml = $@"
              <div class='separator'></div>
              <div class='info-row'><span>Dinero Recibido:</span><span>${paidAmount:F2}</span></div>
              <div class='info-row'><span><b>Cambio / Vuelto:</b></span><span><b>${changeAmount:F2}</b></span></div>";
        }

        string discountBreakdownHtml = "";
        if (invoice.Discount > 0)
        {
            decimal pct = invoice.Subtotal > 0 ? Math.Round((invoice.Discount / invoice.Subtotal) * 100M, 1) : 0M;
            string pctLabel = pct > 0 ? $"Descuento ({pct:G29}%):" : "Descuento:";
            discountBreakdownHtml = $@"
              <div class='info-row'><span>Subtotal:</span><span>${invoice.Subtotal:F2}</span></div>
              <div class='info-row'><span>{pctLabel}</span><span>-${invoice.Discount:F2}</span></div>";
        }

        return $@"<!DOCTYPE html>
            <html lang='es'>
            <head>
              <meta charset='UTF-8'>
              <title>Ticket {folio}</title>
              <style>
                * {{ margin:0; padding:0; box-sizing:border-box; }}
                body {{
                  font-family: 'Courier New', monospace;
                  font-size: 12px;
                  width: 80mm;
                  margin: 0 auto;
                  padding: 4mm;
                  color: #000;
                }}
                h2 {{ text-align:center; font-size:15px; margin-bottom:2px; font-weight:bold; }}
                .center {{ text-align:center; }}
                .subtitle {{ text-align:center; font-size:11px; margin-bottom:4px; font-style:italic; }}
                .separator {{ border-top: 1px dashed #000; margin: 4px 0; }}
                table {{ width:100%; border-collapse:collapse; }}
                th {{ font-weight:bold; border-bottom:1px solid #000; padding:2px 0; }}
                td {{ padding:2px 0; }}
                td:first-child {{ width:30px; }}
                td:last-child, th:last-child {{ text-align:right; }}
                td:nth-child(3), th:nth-child(3) {{ text-align:right; }}
                .total-row {{ font-size:15px; font-weight:bold; text-align:right; margin-top:4px; }}
                .info-row {{ display:flex; justify-content:space-between; margin-top:2px; font-size:12px; }}
                .thanks {{ text-align:center; margin-top:8px; font-weight:bold; }}
                .small-footer {{ text-align:center; font-size:10px; margin-top:3px; }}
                @media print {{
                  @page {{ margin:0; size:80mm auto; }}
                  body {{ width:80mm; }}
                }}
              </style>
            </head>
            <body>
              <h2>AMERICAN USA</h2>
              <div class='subtitle'>Av. Castro Moran Local 10 B</div>
              <div class='subtitle'>Moda &amp; Ropa Exclusiva</div>
              <div class='center'>Folio: {folio}</div>
              {refTag}
              <div class='center'>Fecha: {fecha}</div>
              <div class='center'>Cliente: {customerName}</div>
              <div class='center'>Forma de Pago: {payMethod}</div>
              <div class='separator'></div>
              <table>
                <thead><tr><th>Cant</th><th>Prenda</th><th>P.Unit</th><th>Total</th></tr></thead>
                <tbody>{rows}</tbody>
              </table>
              <div class='separator'></div>
              {(!string.IsNullOrEmpty(discountBreakdownHtml) ? discountBreakdownHtml : "")}
              <div class='total-row'>TOTAL: ${invoice.Total:F2}</div>
              {paymentBreakdownHtml}
              <div class='separator'></div>
              <div class='thanks'>Gracias por tu compra American USA</div>
              <div class='small-footer'>Vuelva pronto</div>
              <script>window.onload = function() {{ window.print(); }};</script>
            </body>
            </html>";
    }

    private void BtnPrintTicket_Click(object? sender, EventArgs e)
    {
        if (_items.Count == 0)
        {
            MessageBox.Show("Agregue al menos una prenda al carrito.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            decimal subtotal = _items.Sum(i => i.Subtotal);
            decimal discountAmount = CalculateDiscountAmount(subtotal);
            decimal total = Math.Max(0, subtotal - discountAmount);
            decimal paid = nudAmountPaid.Value;

            // No permitir cobro si el subtotal es $0.00
            if (subtotal == 0)
            {
                MessageBox.Show("El total de la venta es $0.00. Revise los precios de los artículos antes de cobrar.",
                    "Total en cero", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Si es efectivo y no se ingresó ningún monto, pedir confirmación o bloquear
            if (total > 0 && cmbPaymentMethod.Text == "Efectivo" && paid == 0)
            {
                MessageBox.Show("Ingrese el dinero recibido del cliente antes de cobrar.",
                    "Monto no ingresado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                nudAmountPaid.Focus();
                return;
            }

            if (total > 0 && cmbPaymentMethod.Text == "Efectivo" && paid < total)
            {
                var confirm = MessageBox.Show(
                    $"El dinero recibido (${paid:F2}) es menor al total a cobrar (${total:F2}).\n¿Desea continuar con el cobro?",
                    "Monto Recibido Menor",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (confirm != DialogResult.Yes) return;
            }

            string oldMesa = _activeOpenInvoice?.AccountName ?? "";
            var invoice = SaveInvoice();
            var html = BuildTicketHtml(invoice);
            var tempFile = Path.Combine(Path.GetTempPath(), $"ticket_{invoice.Folio}_{DateTime.Now:yyyyMMddHHmmss}.html");
            File.WriteAllText(tempFile, html, System.Text.Encoding.UTF8);

            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = tempFile,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);

            string changeMsg = "";
            if (paid >= invoice.Total && paid > 0)
            {
                decimal cambio = paid - invoice.Total;
                changeMsg = $"\n\n💵 Dinero Recibido: ${paid:F2}\n💰 Cambio / Vuelto: ${cambio:F2}";
            }

            string msg = !string.IsNullOrEmpty(oldMesa)
                ? $"Apartado '{oldMesa}' dado por CONCLUIDO y cobrado.\nFolio: {invoice.Folio}{changeMsg}"
                : $"Venta realizada correctamente.\nFolio: {invoice.Folio}{changeMsg}";

            MessageBox.Show(msg, "Venta Concluida", MessageBoxButtons.OK, MessageBoxIcon.Information);

            ExitActiveAccountContext();
            DataChangedBus.RaiseInvoicesChanged();
            DataChangedBus.RaiseProductsChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al concluir venta / ticket: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearSale()
    {
        _activeOpenInvoice = null;
        pnlActiveAccountBanner.Visible = false;
        btnPrintTicket.Text = "🖨 COBRAR / TICKET";
        btnSaveOpenAccount.Text = "📌 GUARDAR APARTADO";

        _items.Clear();
        txtProductSearch.Clear();
        nudDiscount.Value = 0;
        nudAmountPaid.Value = 0;
        RefreshCartGrid();
        UpdateTotals();
        LoadProducts();
        UpdateOpenAccountsCount();
    }
}
