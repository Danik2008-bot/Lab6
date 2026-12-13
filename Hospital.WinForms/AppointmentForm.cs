using Hospital.BusinessObjects;

namespace Hospital.WinForms;

/// <summary>Форма назначения врача: тип назначения и его параметры.</summary>
public class AppointmentForm : Form
{
    private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _titleLabel = new() { Text = "Препарат" };
    private readonly TextBox _title = new();
    private readonly Label _countLabel = new() { Text = "Количество инъекций" };
    private readonly NumericUpDown _count = new() { Minimum = 1, Maximum = 100, Value = 1 };
    private readonly Label _dosageLabel = new() { Text = "Дозировка" };
    private readonly TextBox _dosage = new();
    private readonly Label _daysLabel = new() { Text = "Дней приёма" };
    private readonly NumericUpDown _days = new() { Minimum = 1, Maximum = 365, Value = 7 };

    /// <summary>Созданное назначение (после нажатия «Назначить»).</summary>
    public Appointment? Result { get; private set; }

    public AppointmentForm()
    {
        Text = "Новое назначение";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 250);

        _type.Items.AddRange(new object[]
        {
            "Инъекция", "Таблетки", "Диагностика (анализ, УЗИ, КТ, ФГДС...)", "Профилактика (массаж, ЛФК...)"
        });

        Controls.Add(new Label { Text = "Тип назначения", Left = 12, Top = 19, Width = 130 });
        _type.SetBounds(150, 15, 260, 24);
        Controls.Add(_type);

        PlaceRow(_titleLabel, _title, 55);
        PlaceRow(_countLabel, _count, 90);
        PlaceRow(_dosageLabel, _dosage, 90);
        PlaceRow(_daysLabel, _days, 125);

        var ok = new Button { Text = "Назначить", Left = 235, Top = 205, Width = 85 };
        var cancel = new Button { Text = "Отмена", Left = 326, Top = 205, Width = 85, DialogResult = DialogResult.Cancel };
        ok.Click += OnOk;
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;

        _type.SelectedIndexChanged += (_, _) => UpdateVisibleFields();
        _type.SelectedIndex = 0;
    }

    private void PlaceRow(Label label, Control editor, int top)
    {
        label.SetBounds(12, top + 4, 135, 20);
        editor.SetBounds(150, top, 260, 24);
        Controls.Add(label);
        Controls.Add(editor);
    }

    private void UpdateVisibleFields()
    {
        bool injection = _type.SelectedIndex == 0;
        bool tablet = _type.SelectedIndex == 1;

        _titleLabel.Text = injection || tablet ? "Препарат" : "Процедура";
        _countLabel.Visible = _count.Visible = injection;
        _dosageLabel.Visible = _dosage.Visible = tablet;
        _daysLabel.Visible = _days.Visible = tablet;
    }

    private void OnOk(object? sender, EventArgs e)
    {
        Appointment appointment = _type.SelectedIndex switch
        {
            0 => new InjectionAppointment { Count = (int)_count.Value },
            1 => new TabletAppointment { Dosage = _dosage.Text.Trim(), Days = (int)_days.Value },
            2 => new DiagnosticAppointment(),
            _ => new PreventiveAppointment()
        };
        appointment.Title = _title.Text.Trim();

        if (!appointment.IsValid)
        {
            UiHelper.ShowError(this, new ValidationException(appointment.BrokenRules));
            return;
        }
        Result = appointment;
        DialogResult = DialogResult.OK;
        Close();
    }
}
