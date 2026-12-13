using Hospital.BusinessObjects;

namespace Hospital.WinForms;

/// <summary>Общие вспомогательные методы интерфейса.</summary>
internal static class UiHelper
{
    public static void ShowError(IWin32Window? owner, Exception ex)
    {
        string text = ex switch
        {
            ValidationException or BusinessRuleViolationException => ex.Message,
            _ => "Непредвиденная ошибка: " + ex.Message
        };
        MessageBox.Show(owner, text, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    public static void ShowInfo(IWin32Window? owner, string text) =>
        MessageBox.Show(owner, text, "Больница", MessageBoxButtons.OK, MessageBoxIcon.Information);

    /// <summary>Небольшой диалог для ввода одной строки. Возвращает null при отмене.</summary>
    public static string? Prompt(IWin32Window? owner, string title, string label)
    {
        using var form = new Form
        {
            Text = title,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(380, 130)
        };
        var lbl = new Label { Text = label, Left = 12, Top = 12, Width = 356 };
        var box = new TextBox { Left = 12, Top = 38, Width = 356 };
        var ok = new Button { Text = "OK", Left = 212, Top = 85, Width = 75, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Отмена", Left = 293, Top = 85, Width = 75, DialogResult = DialogResult.Cancel };
        form.Controls.AddRange(new Control[] { lbl, box, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        return form.ShowDialog(owner) == DialogResult.OK ? box.Text.Trim() : null;
    }

    public static DataGridView CreateGrid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = SystemColors.Window
        };
    }
}
