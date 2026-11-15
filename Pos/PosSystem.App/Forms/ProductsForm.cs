using Microsoft.EntityFrameworkCore;
using PosSystem.App.Data;
using PosSystem.App.Models;
using PosSystem.App.UI;

namespace PosSystem.App.Forms;

public class ProductsForm : Form
{
    protected DataGridView dgvProducts = null!;
    private TextBox txtSearch = null!;
    private TextBox txtCode = null!;
    private TextBox txtName = null!;
    private ComboBox cmbCategory = null!;
    private Button btnAddCategory = null!;
    private NumericUpDown nudPrice = null!;
    private NumericUpDown nudStockQuantity = null!;
    private NumericUpDown nudMinimumStock = null!;
    private CheckBox chkActive = null!;
    private Button btnSave = null!;
    private Button btnDelete = null!;
    private Button btnClear = null!;
    private Label lblEditing = null!;
    private GroupBox grpForm = null!;
    private int? editingId = null;

    // Archivo donde se guardan categorías personalizadas
    private static readonly string CategoriesFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TiendaRopaPOS", "categorias.txt");

    private static readonly string[] DefaultCategories =
    {
        "Ropa Remate $1", "Ropa Remate $2", "Ropa General",
        "Zapatos", "Bolsos", "Juguetes", "Prendas Especiales", "Accesorios", "General"
    };

    private List<string> LoadCategories()
    {
        var list = new List<string>(DefaultCategories);
        try
        {
            if (File.Exists(CategoriesFile))
            {
                var custom = File.ReadAllLines(CategoriesFile)
                    .Select(l => l.Trim())
                    .Where(l => !string.IsNullOrEmpty(l) && !list.Contains(l, StringComparer.OrdinalIgnoreCase));
                list.AddRange(custom);
            }
        }
        catch { }
        return list;
    }

    private void SaveCustomCategory(string category)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CategoriesFile)!);
            // Guardar solo las que NO son default
            var existing = File.Exists(CategoriesFile)
                ? File.ReadAllLines(CategoriesFile).Select(l => l.Trim()).Where(l => !string.IsNullOrEmpty(l)).ToList()
                : new List<string>();
            if (!existing.Contains(category, StringComparer.OrdinalIgnoreCase))
            {
                existing.Add(category);
                File.WriteAllLines(CategoriesFile, existing);
            }
        }
        catch { }
    }

    private void BtnAddCategory_Click(object? sender, EventArgs e)
    {
        // Diálogo personalizado para nueva categoría
        using var dlg = new Form
        {
            Text = "Agregar Categoría",
            Width = 380,
            Height = 150,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = PosTheme.CardBackground
        };

        var lbl = new Label
        {
            Text = "Nombre de la nueva categoría:",
            Font = PosTheme.BodyBoldFont,
            ForeColor = PosTheme.TextPrimary,
            Left = 15, Top = 18, Width = 340, Height = 22
        };

        var txtNew = new TextBox
        {
            Font = PosTheme.BodyFont,
            Left = 15, Top = 45, Width = 340
        };

        var btnOk = new Button
        {
            Text = "Agregar",
            DialogResult = DialogResult.OK,
            Left = 175, Top = 78, Width = 90, Height = 30,
            BackColor = PosTheme.SuccessGreen,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnOk.FlatAppearance.BorderSize = 0;

        var btnCancel = new Button
        {
            Text = "Cancelar",
            DialogResult = DialogResult.Cancel,
            Left = 270, Top = 78, Width = 90, Height = 30,
            BackColor = Color.Gray,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnCancel.FlatAppearance.BorderSize = 0;

        dlg.Controls.AddRange(new Control[] { lbl, txtNew, btnOk, btnCancel });
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;

        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var cat = txtNew.Text.Trim();
        if (string.IsNullOrEmpty(cat)) return;

        // Si ya existe, solo la seleccionamos
        int existingIdx = cmbCategory.FindStringExact(cat);
        if (existingIdx >= 0)
        {
            cmbCategory.SelectedIndex = existingIdx;
            return;
        }

        cmbCategory.Items.Add(cat);
        cmbCategory.Text = cat;
        SaveCustomCategory(cat);
    }


    public ProductsForm()
    {
        // Garantizar que el esquema esté actualizado (columna Code, etc.)
        Data.DbInitializer.Initialize();
        InitializeComponent();
        LoadProducts();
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
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 270)); // Formulario superior
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));  // Barra de búsqueda
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grilla de prendas

        // 1. Panel de Formulario Superior
        var pnlForm = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(15)
        };

        grpForm = new GroupBox
        {
            Text = "📦 Inventario de Prendas y Artículos (Ropa, Zapatos, Bolsos, Juguetes)",
            Font = PosTheme.SectionFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Fill
        };

        var formTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            ColumnCount = 4,
            RowCount = 5
        };
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        formTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        formTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        formTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        formTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        formTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));

        txtCode = new TextBox { Font = PosTheme.BodyFont, Dock = DockStyle.Fill };
        txtName = new TextBox { Font = PosTheme.BodyFont, Dock = DockStyle.Fill };

        // ComboBox de categorías: DropDown permite tipear y también elegir de lista
        cmbCategory = new ComboBox
        {
            Font = PosTheme.BodyFont,
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems,
            Dock = DockStyle.Fill
        };
        var cats = LoadCategories();
        cmbCategory.Items.AddRange(cats.Cast<object>().ToArray());
        cmbCategory.SelectedIndex = 0;

        // Botón "+" para agregar categoría personalizada
        btnAddCategory = new Button
        {
            Text = "+ Cat.",
            Font = PosTheme.SmallFont,
            BackColor = PosTheme.AccentGold,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Width = 65,
            Dock = DockStyle.Right,
            Cursor = Cursors.Hand
        };
        btnAddCategory.FlatAppearance.BorderSize = 0;
        btnAddCategory.Click += BtnAddCategory_Click;

        // Panel contenedor para ComboBox + botón
        var pnlCategory = new Panel { Dock = DockStyle.Fill };
        pnlCategory.Controls.Add(cmbCategory);
        pnlCategory.Controls.Add(btnAddCategory);

        nudPrice = new NumericUpDown
        {
            Font = PosTheme.BodyBoldFont,
            DecimalPlaces = 2,
            Maximum = 99999.99M,
            Minimum = 0.01M,
            Value = 1.00M,
            Dock = DockStyle.Fill
        };

        nudStockQuantity = new NumericUpDown
        {
            Font = PosTheme.BodyBoldFont,
            DecimalPlaces = 0,
            Maximum = 999999,
            Minimum = 0,
            Value = 10,
            Dock = DockStyle.Fill
        };

        nudMinimumStock = new NumericUpDown
        {
            Font = PosTheme.BodyBoldFont,
            DecimalPlaces = 0,
            Maximum = 999999,
            Minimum = 0,
            Value = 3,
            Dock = DockStyle.Fill
        };

        chkActive = new CheckBox
        {
            Text = "🟢 Disponible para Venta",
            Checked = true,
            Font = PosTheme.BodyBoldFont,
            ForeColor = PosTheme.SuccessGreen,
            Dock = DockStyle.Fill
        };

        lblEditing = new Label { Text = "", Font = PosTheme.SmallFont, ForeColor = PosTheme.TextSecondary, Dock = DockStyle.Fill };

        // Fila 0: Código y Nombre
        formTable.Controls.Add(new Label { Text = "Código / Barra:", Font = PosTheme.BodyBoldFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 0);
        formTable.Controls.Add(txtCode, 1, 0);
        formTable.Controls.Add(new Label { Text = "Nombre / Prenda:", Font = PosTheme.BodyBoldFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 2, 0);
        formTable.Controls.Add(txtName, 3, 0);

        // Fila 1: Categoría y Precio
        formTable.Controls.Add(new Label { Text = "Categoría:", Font = PosTheme.BodyFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 1);
        formTable.Controls.Add(pnlCategory, 1, 1);
        formTable.Controls.Add(new Label { Text = "Precio $:", Font = PosTheme.BodyBoldFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 2, 1);
        formTable.Controls.Add(nudPrice, 3, 1);

        // Fila 2: Stock y Stock Mínimo
        formTable.Controls.Add(new Label { Text = "Stock Actual:", Font = PosTheme.BodyFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 2);
        formTable.Controls.Add(nudStockQuantity, 1, 2);
        formTable.Controls.Add(new Label { Text = "Stock Mínimo:", Font = PosTheme.BodyFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 2, 2);
        formTable.Controls.Add(nudMinimumStock, 3, 2);

        // Fila 3: Estado
        formTable.Controls.Add(new Label { Text = "Estado:", Font = PosTheme.BodyFont, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, 3);
        formTable.Controls.Add(chkActive, 1, 3);

        // Fila 4: Botones
        var btnBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        btnSave = PosTheme.CreateActionButton("💾 Guardar Prenda", PosTheme.SuccessGreen, BtnSave_Click, 160, 36);
        btnDelete = PosTheme.CreateActionButton("🗑 Eliminar", PosTheme.DangerRed, BtnDelete_Click, 130, 36);
        btnDelete.Enabled = false;
        btnClear = PosTheme.CreateActionButton("📄 Nueva", PosTheme.HeaderDark, (_, _) => ClearForm(), 100, 36);

        btnBar.Controls.Add(btnSave);
        btnBar.Controls.Add(btnDelete);
        btnBar.Controls.Add(btnClear);

        formTable.Controls.Add(lblEditing, 0, 4);
        formTable.SetColumnSpan(lblEditing, 2);
        formTable.Controls.Add(btnBar, 2, 4);
        formTable.SetColumnSpan(btnBar, 2);

        grpForm.Controls.Add(formTable);
        pnlForm.Controls.Add(grpForm);
        mainLayout.Controls.Add(pnlForm, 0, 0);

        // 2. Barra de Búsqueda
        var pnlSearch = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(15, 8, 15, 8),
            Margin = new Padding(0, 5, 0, 5)
        };
        var searchLayout = new FlowLayoutPanel { Dock = DockStyle.Fill };
        searchLayout.Controls.Add(new Label { Text = "🔍 Buscar por Código, Nombre o Categoría:", Font = PosTheme.BodyBoldFont, AutoSize = true, Margin = new Padding(0, 6, 10, 0) });
        txtSearch = new TextBox { Font = PosTheme.BodyFont, Width = 350 };
        txtSearch.TextChanged += (_, _) => LoadProducts(txtSearch.Text);
        searchLayout.Controls.Add(txtSearch);
        pnlSearch.Controls.Add(searchLayout);
        mainLayout.Controls.Add(pnlSearch, 0, 1);

        // 3. Grilla de Productos
        var pnlGrid = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PosTheme.CardBackground,
            Padding = new Padding(15)
        };
        dgvProducts = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        PosTheme.ApplyDataGridStyle(dgvProducts);
        dgvProducts.CellDoubleClick += DgvProducts_CellDoubleClick;
        pnlGrid.Controls.Add(dgvProducts);
        mainLayout.Controls.Add(pnlGrid, 0, 2);

        this.Controls.Add(mainLayout);
    }

    public void LoadProducts(string? search = null)
    {
        using var context = new AppDbContext();
        var query = context.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(p =>
                (p.Code != null && p.Code.ToLower().Contains(term)) ||
                p.Name.ToLower().Contains(term) ||
                (p.Category != null && p.Category.ToLower().Contains(term)));
        }

        var list = query.OrderBy(p => p.Category).ThenBy(p => p.Name).Select(p => new
        {
            p.Id,
            Codigo = string.IsNullOrWhiteSpace(p.Code) ? $"PRD-{p.Id:D4}" : p.Code,
            Nombre = p.Name,
            Categoria = p.Category ?? "General",
            Precio = p.Price,
            Stock = p.StockQuantity,
            Minimo = p.MinimumStock,
            Estado = p.IsActive ? "🟢 Activo" : "🔴 Inactivo"
        }).ToList();

        dgvProducts.DataSource = list;

        if (dgvProducts.Columns["Id"] is DataGridViewColumn idCol) idCol.Visible = false;

        if (dgvProducts.Columns["Codigo"] is DataGridViewColumn codeCol)
        {
            codeCol.HeaderText = "Código / Barra";
            codeCol.FillWeight = 80;
        }

        if (dgvProducts.Columns["Nombre"] is DataGridViewColumn nameCol)
        {
            nameCol.HeaderText = "Prenda / Artículo";
            nameCol.FillWeight = 160;
        }

        if (dgvProducts.Columns["Categoria"] is DataGridViewColumn catCol)
        {
            catCol.HeaderText = "Categoría";
            catCol.FillWeight = 90;
        }

        if (dgvProducts.Columns["Precio"] is DataGridViewColumn priceCol)
        {
            priceCol.HeaderText = "Precio Unit.";
            priceCol.DefaultCellStyle.Format = "C2";
            priceCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            priceCol.FillWeight = 70;
        }

        if (dgvProducts.Columns["Stock"] is DataGridViewColumn stockCol)
        {
            stockCol.HeaderText = "Stock";
            stockCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            stockCol.FillWeight = 50;
        }

        if (dgvProducts.Columns["Minimo"] is DataGridViewColumn minCol)
        {
            minCol.HeaderText = "Mínimo";
            minCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            minCol.FillWeight = 50;
        }

        if (dgvProducts.Columns["Estado"] is DataGridViewColumn stateCol)
        {
            stateCol.HeaderText = "Estado";
            stateCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            stateCol.FillWeight = 60;
        }

        // Resaltar stock bajo
        foreach (DataGridViewRow row in dgvProducts.Rows)
        {
            var stockVal = row.Cells["Stock"]?.Value;
            var minVal = row.Cells["Minimo"]?.Value;
            if (stockVal != null && minVal != null && Convert.ToInt32(stockVal) <= Convert.ToInt32(minVal))
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(254, 243, 199);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(146, 64, 14);
            }
        }
    }

    private void DgvProducts_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;
        var row = dgvProducts.Rows[e.RowIndex];
        var idCell = row.Cells["Id"];
        var codeCell = row.Cells["Codigo"];
        var nameCell = row.Cells["Nombre"];
        var catCell = row.Cells["Categoria"];
        var priceCell = row.Cells["Precio"];
        var stockCell = row.Cells["Stock"];
        var minCell = row.Cells["Minimo"];
        var stateCell = row.Cells["Estado"];

        if (idCell?.Value == null) return;

        editingId = Convert.ToInt32(idCell.Value);
        txtCode.Text = codeCell?.Value?.ToString() ?? "";
        txtName.Text = nameCell?.Value?.ToString() ?? "";
        cmbCategory.Text = catCell?.Value?.ToString() ?? "General";
        nudPrice.Value = priceCell?.Value != null ? Convert.ToDecimal(priceCell.Value) : 1.00M;
        nudStockQuantity.Value = stockCell?.Value != null ? Convert.ToDecimal(stockCell.Value) : 0;
        nudMinimumStock.Value = minCell?.Value != null ? Convert.ToDecimal(minCell.Value) : 3;
        chkActive.Checked = stateCell?.Value?.ToString()?.Contains("Activo") == true;

        lblEditing.Text = $"✏️ Editando: {txtName.Text} (ID: {editingId})";
        btnDelete.Enabled = true;
    }

    private void ClearForm()
    {
        editingId = null;
        txtCode.Clear();
        txtName.Clear();
        cmbCategory.SelectedIndex = 0;
        nudPrice.Value = 1.00M;
        nudStockQuantity.Value = 10;
        nudMinimumStock.Value = 3;
        chkActive.Checked = true;
        lblEditing.Text = "";
        btnDelete.Enabled = false;
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            MessageBox.Show("El nombre de la prenda o artículo es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var code = txtCode.Text.Trim();
        var name = txtName.Text.Trim();
        var price = nudPrice.Value;
        var category = string.IsNullOrWhiteSpace(cmbCategory.Text) ? "General" : cmbCategory.Text.Trim();
        var stockQty = (int)nudStockQuantity.Value;
        var minStock = (int)nudMinimumStock.Value;

        try
        {
            using var context = new AppDbContext();

            // Si se ingresó código, validar que sea único
            if (!string.IsNullOrEmpty(code))
            {
                bool duplicateCode = context.Products
                    .Any(p => p.Code != null && p.Code.ToLower() == code.ToLower() && p.Id != (editingId ?? 0));
                if (duplicateCode)
                {
                    MessageBox.Show($"Ya existe una prenda con el código '{code}'. Utilice un código diferente.", "Código Duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            if (editingId.HasValue)
            {
                var product = context.Products.Find(editingId.Value);
                if (product != null)
                {
                    product.Code = string.IsNullOrEmpty(code) ? $"PRD-{product.Id:D4}" : code;
                    product.Name = name;
                    product.Price = price;
                    product.Category = category;
                    product.IsActive = chkActive.Checked;
                    product.IsInventoryItem = true;
                    product.StockQuantity = stockQty;
                    product.MinimumStock = minStock;
                    context.SaveChanges();
                    MessageBox.Show("Prenda actualizada correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                // Generar código temporal antes del primer guardado para evitar doble SaveChanges
                // Usamos un GUID corto como marcador; se reemplazará después si se prefiere ID-based
                var tempCode = string.IsNullOrEmpty(code)
                    ? $"PRD-{Guid.NewGuid().ToString()[..4].ToUpper()}"
                    : code;

                var product = new Product
                {
                    Code = tempCode,
                    Name = name,
                    Price = price,
                    Category = category,
                    IsActive = chkActive.Checked,
                    IsInventoryItem = true,
                    StockQuantity = stockQty,
                    MinimumStock = minStock
                };
                context.Products.Add(product);
                context.SaveChanges();

                // Ahora que tenemos el Id, reemplazar código temporal con PRD-XXXX si no se ingresó uno
                if (string.IsNullOrEmpty(code))
                {
                    product.Code = $"PRD-{product.Id:D4}";
                    context.SaveChanges();
                }

                MessageBox.Show($"Prenda guardada en inventario con código '{product.Code}'.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            ClearForm();
            LoadProducts(txtSearch.Text);

            // Notificar a SalesForm y demás formularios
            DataChangedBus.RaiseProductsChanged();
        }
        catch (Exception ex)
        {
            var inner = ex.InnerException?.Message ?? "(sin detalles adicionales)";
            MessageBox.Show(
                $"Error al guardar la prenda:\n\n{ex.Message}\n\nDetalle: {inner}\n\n" +
                $"Si el error persiste, intente cerrar y abrir la aplicación nuevamente.",
                "Error al Guardar",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (!editingId.HasValue) return;

        try
        {
            using var context = new AppDbContext();
            var product = context.Products.Find(editingId.Value);
            if (product == null) return;

            bool inUse = context.InvoiceItems.Any(it => it.ProductId == product.Id);
            if (inUse)
            {
                MessageBox.Show(
                    $"La prenda '{product.Name}' está registrada en facturas existentes. Si ya no la vendes, desmárcala como 'Disponible para Venta' en lugar de eliminarla.",
                    "Prenda en uso",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var result = MessageBox.Show($"¿Desea eliminar '{product.Name}' del inventario? Esta acción no se puede deshacer.", "Confirmar eliminación",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result != DialogResult.Yes) return;

            context.Products.Remove(product);
            context.SaveChanges();
            MessageBox.Show("Prenda eliminada del inventario.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);

            ClearForm();
            LoadProducts(txtSearch.Text);
            DataChangedBus.RaiseProductsChanged();
        }
        catch (Exception ex)
        {
            var inner = ex.InnerException?.Message ?? "(sin detalles adicionales)";
            MessageBox.Show(
                $"Error al eliminar la prenda:\n\n{ex.Message}\n\nDetalle: {inner}",
                "Error al Eliminar",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
