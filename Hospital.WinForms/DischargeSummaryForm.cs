namespace Hospital.WinForms;

/// <summary>Просмотр выписного эпикриза с возможностью сохранить его в текстовый файл.</summary>
public class DischargeSummaryForm : Form
{
    private readonly string _text;

    public DischargeSummaryForm(string summaryText, string suggestedFileName)
    {
        _text = summaryText;
        Text = "Выписной эпикриз";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(640, 560);

        var box = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10f),
            Dock = DockStyle.Fill,
            Text = summaryText
        };
        box.Select(0, 0);

        var save = new Button { Text = "Сохранить в файл...", Width = 150, Height = 30, Left = 10, Top = 8 };
        var close = new Button { Text = "Закрыть", Width = 90, Height = 30, Left = 170, Top = 8, DialogResult = DialogResult.OK };
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 46 };
        bottom.Controls.Add(save);
        bottom.Controls.Add(close);

        save.Click += (_, _) =>
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Текстовый файл (*.txt)|*.txt",
                FileName = suggestedFileName
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    File.WriteAllText(dialog.FileName, _text, System.Text.Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    UiHelper.ShowError(this, ex);
                }
            }
        };

        Controls.Add(box);
        Controls.Add(bottom);
        AcceptButton = close;
    }
}
