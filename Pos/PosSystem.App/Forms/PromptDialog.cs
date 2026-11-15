using PosSystem.App.UI;

namespace PosSystem.App.Forms;

public static class PromptDialog
{
    public static string? Show(string title, string promptText, string defaultValue = "")
    {
        using var form = new Form();
        form.Text = title;
        form.Size = new Size(420, 200);
        form.StartPosition = FormStartPosition.CenterParent;
        form.FormBorderStyle = FormBorderStyle.FixedDialog;
        form.MaximizeBox = false;
        form.MinimizeBox = false;
        form.BackColor = PosTheme.BackgroundLight;
        form.Padding = new Padding(15);

        var lblPrompt = new Label
        {
            Text = promptText,
            Font = PosTheme.BodyBoldFont,
            ForeColor = PosTheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 30
        };

        var txtInput = new TextBox
        {
            Text = defaultValue,
            Font = PosTheme.SubtitleFont,
            Dock = DockStyle.Top,
            Height = 35
        };

        var pnlButtons = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 45
        };

        var btnOk = PosTheme.CreateActionButton("Guardar", PosTheme.SuccessGreen, (_, _) => { form.DialogResult = DialogResult.OK; form.Close(); }, 110, 40);
        btnOk.Dock = DockStyle.Right;

        var btnCancel = PosTheme.CreateActionButton("Cancelar", PosTheme.HeaderDark, (_, _) => { form.DialogResult = DialogResult.Cancel; form.Close(); }, 110, 40);
        btnCancel.Dock = DockStyle.Left;

        pnlButtons.Controls.Add(btnOk);
        pnlButtons.Controls.Add(btnCancel);

        form.Controls.Add(pnlButtons);
        form.Controls.Add(txtInput);
        form.Controls.Add(lblPrompt);

        txtInput.SelectAll();
        form.AcceptButton = btnOk;
        form.CancelButton = btnCancel;

        return form.ShowDialog() == DialogResult.OK ? txtInput.Text.Trim() : null;
    }
}
