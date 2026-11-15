using System.Drawing;
using System.Windows.Forms;

namespace PosSystem.App.UI;

public static class PosTheme
{
    // Color Palette
    public static readonly Color PrimaryDark = Color.FromArgb(15, 23, 42);      // Slate 900
    public static readonly Color SidebarDark = Color.FromArgb(30, 41, 59);      // Slate 800
    public static readonly Color HeaderDark = Color.FromArgb(51, 65, 85);       // Slate 700
    public static readonly Color BackgroundLight = Color.FromArgb(248, 250, 252);// Slate 50
    public static readonly Color CardBackground = Color.White;
    
    public static readonly Color AccentGold = Color.FromArgb(217, 119, 6);     // Amber 600
    public static readonly Color AccentGoldHover = Color.FromArgb(180, 83, 9);  // Amber 700
    
    public static readonly Color SuccessGreen = Color.FromArgb(22, 163, 74);    // Green 600
    public static readonly Color SuccessGreenHover = Color.FromArgb(21, 128, 61);// Green 700
    
    public static readonly Color InfoBlue = Color.FromArgb(37, 99, 235);       // Blue 600
    public static readonly Color InfoBlueHover = Color.FromArgb(29, 78, 216);   // Blue 700
    
    public static readonly Color DangerRed = Color.FromArgb(220, 38, 38);      // Red 600
    public static readonly Color DangerRedHover = Color.FromArgb(185, 28, 28);  // Red 700

    public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
    public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    public static readonly Color BorderColor = Color.FromArgb(226, 232, 240);

    // Fonts
    public static readonly Font TitleFont = new Font("Segoe UI", 16, FontStyle.Bold);
    public static readonly Font SubtitleFont = new Font("Segoe UI", 12, FontStyle.Bold);
    public static readonly Font SectionFont = new Font("Segoe UI", 11, FontStyle.Bold);
    public static readonly Font BodyFont = new Font("Segoe UI", 10, FontStyle.Regular);
    public static readonly Font BodyBoldFont = new Font("Segoe UI", 10, FontStyle.Bold);
    public static readonly Font SmallFont = new Font("Segoe UI", 9, FontStyle.Regular);
    public static readonly Font KpiValueFont = new Font("Segoe UI", 18, FontStyle.Bold);

    public static void ApplyDataGridStyle(DataGridView dgv)
    {
        dgv.BackgroundColor = CardBackground;
        dgv.BorderStyle = BorderStyle.None;
        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dgv.GridColor = BorderColor;
        dgv.RowHeadersVisible = false;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgv.MultiSelect = false;
        dgv.AllowUserToResizeRows = false;
        dgv.RowTemplate.Height = 38;
        dgv.Font = BodyFont;

        // Header style
        dgv.EnableHeadersVisualStyles = false;
        dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dgv.ColumnHeadersHeight = 40;
        dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        
        dgv.ColumnHeadersDefaultCellStyle.BackColor = SidebarDark;
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgv.ColumnHeadersDefaultCellStyle.Font = BodyBoldFont;
        dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);

        // Row styles
        dgv.DefaultCellStyle.BackColor = Color.White;
        dgv.DefaultCellStyle.ForeColor = TextPrimary;
        dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254); // Light Sky Blue
        dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(12, 74, 110);
        dgv.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);

        dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        dgv.AlternatingRowsDefaultCellStyle.ForeColor = TextPrimary;
        dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254);
        dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.FromArgb(12, 74, 110);
    }

    public static Button CreateActionButton(string text, Color backColor, EventHandler onClick, int width = 140, int height = 45)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            BackColor = backColor,
            ForeColor = Color.White,
            Font = BodyBoldFont,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Margin = new Padding(4)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += onClick;
        return btn;
    }

    public static Panel CreateKpiCard(string title, string value, Color accentColor, string subtitle = "")
    {
        var card = new Panel
        {
            BackColor = CardBackground,
            Margin = new Padding(6),
            Padding = new Padding(12),
            Size = new Size(240, 90)
        };
        
        // Left accent strip
        var strip = new Panel
        {
            BackColor = accentColor,
            Width = 5,
            Dock = DockStyle.Left
        };
        card.Controls.Add(strip);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8, 0, 0, 0)
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));

        var lblTitle = new Label
        {
            Text = title.ToUpper(),
            Font = SmallFont,
            ForeColor = TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var lblVal = new Label
        {
            Text = value,
            Font = KpiValueFont,
            ForeColor = TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var lblSub = new Label
        {
            Text = subtitle,
            Font = SmallFont,
            ForeColor = TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        content.Controls.Add(lblTitle, 0, 0);
        content.Controls.Add(lblVal, 0, 1);
        content.Controls.Add(lblSub, 0, 2);

        card.Controls.Add(content);
        return card;
    }
}
