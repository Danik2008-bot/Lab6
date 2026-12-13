using Hospital.BusinessObjects;
using Hospital.Services;

namespace Hospital.WinForms;

/// <summary>Форма ввода и редактирования данных пациента.</summary>
public class PatientForm : Form
{
    private readonly HospitalService _service;
    private readonly Patient? _existing;

    private readonly TextBox _lastName = new();
    private readonly TextBox _firstName = new();
    private readonly TextBox _middleName = new();
    private readonly DateTimePicker _birthDate = new() { Format = DateTimePickerFormat.Short };
    private readonly ComboBox _gender = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _phone = new();
    private readonly TextBox _address = new();

    public PatientForm(HospitalService service, Patient? existing = null)
    {
        _service = service;
        _existing = existing;

        Text = existing == null ? "Новый пациент" : "Данные пациента";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 300);

        _gender.Items.Add("Мужской");
        _gender.Items.Add("Женский");
        _birthDate.MaxDate = DateTime.Today;
        _birthDate.Value = new DateTime(1990, 1, 1);

        AddRow("Фамилия", _lastName, 15);
        AddRow("Имя", _firstName, 45);
        AddRow("Отчество", _middleName, 75);
        AddRow("Дата рождения", _birthDate, 105);
        AddRow("Пол", _gender, 135);
        AddRow("Телефон", _phone, 165);
        AddRow("Адрес", _address, 195);

        var ok = new Button { Text = "Сохранить", Left = 235, Top = 250, Width = 85 };
        var cancel = new Button { Text = "Отмена", Left = 326, Top = 250, Width = 85, DialogResult = DialogResult.Cancel };
        ok.Click += OnSave;
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;

        if (existing != null)
        {
            _lastName.Text = existing.LastName;
            _firstName.Text = existing.FirstName;
            _middleName.Text = existing.MiddleName;
            _birthDate.Value = existing.BirthDate < _birthDate.MinDate ? _birthDate.MinDate : existing.BirthDate;
            _gender.SelectedIndex = existing.Gender == Gender.Male ? 0 : 1;
            _phone.Text = existing.Phone;
            _address.Text = existing.Address;
        }
        else
        {
            _gender.SelectedIndex = 0;
        }
    }

    private void AddRow(string caption, Control editor, int top)
    {
        Controls.Add(new Label { Text = caption, Left = 12, Top = top + 4, Width = 110 });
        editor.Left = 130;
        editor.Top = top;
        editor.Width = 280;
        Controls.Add(editor);
    }

    private void OnSave(object? sender, EventArgs e)
    {
        // работаем с копией, чтобы при ошибке валидации исходный объект не изменился
        var patient = new Patient
        {
            Id = _existing?.Id ?? Guid.NewGuid(),
            LastName = _lastName.Text.Trim(),
            FirstName = _firstName.Text.Trim(),
            MiddleName = _middleName.Text.Trim(),
            BirthDate = _birthDate.Value.Date,
            Gender = _gender.SelectedIndex == 1 ? Gender.Female : Gender.Male,
            Phone = _phone.Text.Trim(),
            Address = _address.Text.Trim()
        };

        try
        {
            _service.SavePatient(patient);
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
