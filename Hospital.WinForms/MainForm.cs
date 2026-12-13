using Hospital.BusinessObjects;
using Hospital.Services;

namespace Hospital.WinForms;

/// <summary>
/// Главное окно (уровень представления). Работает только с HospitalService,
/// к данным и бизнес-правилам напрямую не обращается.
/// </summary>
public class MainForm : Form
{
    private readonly HospitalService _service;

    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage _patientsTab = new("Пациенты");
    private readonly TabPage _admissionTab = new("Приём пациента");
    private readonly TabPage _treatmentTab = new("Лечение (ЭМК)");
    private readonly TabPage _staffTab = new("Персонал");

    // вкладка «Пациенты»
    private readonly DataGridView _patientsGrid = UiHelper.CreateGrid();

    // вкладка «Приём пациента»
    private readonly ComboBox _admPatient = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _admDoctor = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _admDepartment = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _admDiagnosis = new() { Multiline = true, Height = 70 };

    // вкладка «Лечение»
    private readonly CheckBox _showDischarged = new() { Text = "Показывать выписанных", AutoSize = true };
    private readonly DataGridView _emrGrid = UiHelper.CreateGrid();
    private readonly Label _emrInfo = new() { AutoSize = false, Height = 70, Dock = DockStyle.Top };
    private readonly ComboBox _attendingCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly Button _assignDoctorBtn = new() { Text = "Закрепить врача", AutoSize = true };
    private readonly DataGridView _appointmentsGrid = UiHelper.CreateGrid();
    private readonly Button _prescribeBtn = new() { Text = "Назначить лечение...", AutoSize = true };
    private readonly ComboBox _performerCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
    private readonly Button _completeBtn = new() { Text = "Отметить выполненным", AutoSize = true };
    private readonly Button _dischargeBtn = new() { Text = "Выписать пациента...", AutoSize = true };
    private readonly Button _summaryBtn = new() { Text = "Показать эпикриз", AutoSize = true };

    // вкладка «Персонал»
    private readonly DataGridView _staffGrid = UiHelper.CreateGrid();

    private Guid? _currentEmrId;
    private bool _loading;

    public MainForm(HospitalService service, string dataFolder)
    {
        _service = service;

        Text = "Больница";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 680);
        MinimumSize = new Size(900, 560);

        _tabs.TabPages.AddRange(new[] { _patientsTab, _admissionTab, _treatmentTab, _staffTab });
        Controls.Add(_tabs);

        var status = new StatusStrip();
        status.Items.Add(new ToolStripStatusLabel("Данные: " + dataFolder));
        Controls.Add(status);

        BuildPatientsTab();
        BuildAdmissionTab();
        BuildTreatmentTab();
        BuildStaffTab();

        _tabs.SelectedIndexChanged += (_, _) => RefreshCurrentTab();
        Load += (_, _) => RefreshAll();
    }

    // =====================================================================
    // Построение вкладок
    // =====================================================================

    private void BuildPatientsTab()
    {
        _patientsGrid.Columns.Add("name", "ФИО");
        _patientsGrid.Columns.Add("birth", "Дата рождения");
        _patientsGrid.Columns.Add("gender", "Пол");
        _patientsGrid.Columns.Add("phone", "Телефон");
        _patientsGrid.Columns.Add("address", "Адрес");
        _patientsGrid.CellDoubleClick += (_, _) => EditPatient();

        var add = new Button { Text = "Новый пациент...", AutoSize = true };
        var edit = new Button { Text = "Изменить...", AutoSize = true };
        var delete = new Button { Text = "Удалить", AutoSize = true };
        add.Click += (_, _) => AddPatient();
        edit.Click += (_, _) => EditPatient();
        delete.Click += (_, _) => DeletePatient();

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6) };
        buttons.Controls.Add(add);
        buttons.Controls.Add(edit);
        buttons.Controls.Add(delete);

        _patientsTab.Controls.Add(_patientsGrid);
        _patientsTab.Controls.Add(buttons);
    }

    private void BuildAdmissionTab()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(16)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 460));

        void Row(string caption, Control control)
        {
            table.Controls.Add(new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
            control.Width = 440;
            control.Margin = new Padding(3, 5, 3, 5);
            table.Controls.Add(control);
        }

        Row("Пациент", _admPatient);
        Row("Дежурный врач (первичный осмотр)", _admDoctor);
        Row("Диагноз при поступлении", _admDiagnosis);
        Row("Направить в отделение", _admDepartment);

        var admit = new Button { Text = "Создать ЭМК и госпитализировать", AutoSize = true };
        admit.Click += (_, _) => Admit();
        table.Controls.Add(new Label());
        table.Controls.Add(admit);

        var hint = new Label
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(16, 10, 16, 0),
            Text = "Дежурный врач осматривает пациента, создаёт электронную медицинскую карту " +
                   "и направляет пациента в отделение. Затем в отделении закрепляется лечащий врач (вкладка «Лечение»)."
        };

        _admissionTab.Controls.Add(table);
        _admissionTab.Controls.Add(hint);
        hint.BringToFront();
        table.BringToFront();
    }

    private void BuildTreatmentTab()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var leftPanel = new Panel { Dock = DockStyle.Fill };
        var rightPanel = new Panel { Dock = DockStyle.Fill };
        layout.Controls.Add(leftPanel, 0, 0);
        layout.Controls.Add(rightPanel, 1, 0);

        // ---- левая часть: список ЭМК ----
        _emrGrid.Columns.Add("patient", "Пациент");
        _emrGrid.Columns.Add("department", "Отделение");
        _emrGrid.Columns.Add("status", "Статус");
        _emrGrid.SelectionChanged += (_, _) => OnEmrSelected();

        var leftTop = new Panel { Dock = DockStyle.Top, Height = 32, Padding = new Padding(6, 6, 0, 0) };
        leftTop.Controls.Add(_showDischarged);
        _showDischarged.CheckedChanged += (_, _) => RefreshEmrList();

        leftPanel.Controls.Add(_emrGrid);
        leftPanel.Controls.Add(leftTop);

        // ---- правая часть: детали выбранной ЭМК ----
        _appointmentsGrid.Columns.Add("type", "Тип");
        _appointmentsGrid.Columns.Add("title", "Название");
        _appointmentsGrid.Columns.Add("details", "Параметры");
        _appointmentsGrid.Columns.Add("status", "Статус");
        _appointmentsGrid.Columns.Add("performer", "Исполнитель");
        _appointmentsGrid.Columns.Add("when", "Выполнено");
        _appointmentsGrid.SelectionChanged += (_, _) => UpdatePerformers();

        var doctorPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(4) };
        doctorPanel.Controls.Add(new Label { Text = "Лечащий врач:", AutoSize = true, Margin = new Padding(3, 7, 3, 3) });
        doctorPanel.Controls.Add(_attendingCombo);
        doctorPanel.Controls.Add(_assignDoctorBtn);

        var actionPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 80, Padding = new Padding(4) };
        actionPanel.Controls.Add(_prescribeBtn);
        actionPanel.Controls.Add(new Label { Text = "Исполнитель:", AutoSize = true, Margin = new Padding(15, 7, 3, 3) });
        actionPanel.Controls.Add(_performerCombo);
        actionPanel.Controls.Add(_completeBtn);
        actionPanel.Controls.Add(_dischargeBtn);
        actionPanel.Controls.Add(_summaryBtn);

        _assignDoctorBtn.Click += (_, _) => AssignDoctor();
        _prescribeBtn.Click += (_, _) => Prescribe();
        _completeBtn.Click += (_, _) => CompleteAppointment();
        _dischargeBtn.Click += (_, _) => Discharge();
        _summaryBtn.Click += (_, _) => ShowSummary();

        rightPanel.Controls.Add(_appointmentsGrid);
        rightPanel.Controls.Add(actionPanel);
        rightPanel.Controls.Add(doctorPanel);
        rightPanel.Controls.Add(_emrInfo);

        _treatmentTab.Controls.Add(layout);
    }

    private void BuildStaffTab()
    {
        _staffGrid.Columns.Add("position", "Должность");
        _staffGrid.Columns.Add("name", "ФИО");
        _staffGrid.Columns.Add("specialty", "Специальность");
        _staffGrid.Columns.Add("department", "Отделение");
        _staffTab.Controls.Add(_staffGrid);
    }

    // =====================================================================
    // Обновление данных
    // =====================================================================

    private void RefreshAll()
    {
        RefreshPatients();
        RefreshAdmission();
        RefreshEmrList();
        RefreshStaff();
    }

    private void RefreshCurrentTab()
    {
        if (_tabs.SelectedTab == _patientsTab) RefreshPatients();
        else if (_tabs.SelectedTab == _admissionTab) RefreshAdmission();
        else if (_tabs.SelectedTab == _treatmentTab) RefreshEmrList();
        else if (_tabs.SelectedTab == _staffTab) RefreshStaff();
    }

    private void RefreshPatients()
    {
        _patientsGrid.Rows.Clear();
        foreach (var p in _service.GetPatients())
        {
            int i = _patientsGrid.Rows.Add(p.FullName, p.BirthDate.ToString("dd.MM.yyyy"),
                p.Gender == Gender.Male ? "М" : "Ж", p.Phone, p.Address);
            _patientsGrid.Rows[i].Tag = p;
        }
    }

    private void RefreshAdmission()
    {
        FillCombo(_admPatient, _service.GetPatientsAvailableForAdmission().Cast<object>().ToList());
        FillCombo(_admDoctor, _service.GetDutyDoctors().Cast<object>().ToList());
        FillCombo(_admDepartment, _service.GetDepartments().Cast<object>().ToList());
    }

    private static void FillCombo(ComboBox combo, List<object> items)
    {
        object? selected = combo.SelectedItem;
        combo.Items.Clear();
        foreach (var item in items) combo.Items.Add(item);

        // сохраняем выбор по Id, объекты после перечитывания - новые
        if (selected is BusinessObject old)
        {
            var same = items.OfType<BusinessObject>().FirstOrDefault(x => x.Id == old.Id);
            if (same != null) combo.SelectedItem = same;
        }
        if (combo.SelectedIndex < 0 && combo.Items.Count > 0)
            combo.SelectedIndex = 0;
    }

    private void RefreshStaff()
    {
        _staffGrid.Rows.Clear();
        foreach (var s in _service.GetAllStaff())
        {
            string specialty = s is Doctor d ? (d.IsDutyDoctor ? d.Specialty + " (дежурный)" : d.Specialty) : "";
            Guid? dep = s switch { Doctor d2 => d2.DepartmentId, Nurse n => n.DepartmentId, _ => null };
            _staffGrid.Rows.Add(s.Position, s.FullName, specialty,
                dep == null ? "приёмное отделение" : _service.GetDepartmentName(dep));
        }
    }

    private void RefreshEmrList()
    {
        _loading = true;
        _emrGrid.Rows.Clear();
        foreach (var item in _service.GetEmrList(_showDischarged.Checked))
        {
            int i = _emrGrid.Rows.Add(item.PatientName, item.DepartmentName,
                item.Status == EmrStatus.Active ? "на лечении" : "выписан");
            _emrGrid.Rows[i].Tag = item.EmrId;
            if (_currentEmrId == item.EmrId)
                _emrGrid.Rows[i].Selected = true;
        }
        _loading = false;

        // DataGridView сам выделяет первую строку, если прежней ЭМК в списке нет
        _currentEmrId = _emrGrid.SelectedRows.Count > 0 ? _emrGrid.SelectedRows[0].Tag as Guid? : null;
        ShowEmrDetails();
    }

    private void OnEmrSelected()
    {
        if (_loading) return;
        _currentEmrId = _emrGrid.SelectedRows.Count > 0 ? _emrGrid.SelectedRows[0].Tag as Guid? : null;
        ShowEmrDetails();
    }

    /// <summary>Показывает карточку выбранной ЭМК и список назначений.</summary>
    private void ShowEmrDetails()
    {
        _appointmentsGrid.Rows.Clear();
        _attendingCombo.Items.Clear();
        _performerCombo.Items.Clear();

        if (_currentEmrId == null)
        {
            _emrInfo.Text = "Выберите ЭМК в списке слева.";
            SetActionsEnabled(false, false);
            return;
        }

        Emr emr;
        try
        {
            emr = _service.GetEmr(_currentEmrId.Value);
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
            return;
        }

        var patient = _service.GetPatient(emr.PatientId);
        _emrInfo.Text =
            $"Пациент: {patient?.FullName}  ({patient?.BirthDate:dd.MM.yyyy})\r\n" +
            $"Поступил: {emr.CreatedAt:dd.MM.yyyy HH:mm}, отделение: {_service.GetDepartmentName(emr.DepartmentId)}\r\n" +
            $"Диагноз при поступлении: {emr.InitialDiagnosis}\r\n" +
            (emr.Status == EmrStatus.Discharged ? $"Выписан: {emr.DischargedAt:dd.MM.yyyy HH:mm}" : "Статус: на лечении");

        foreach (var doctor in _service.GetDepartmentDoctors(emr.DepartmentId))
        {
            _attendingCombo.Items.Add(doctor);
            if (doctor.Id == emr.AttendingDoctorId)
                _attendingCombo.SelectedItem = doctor;
        }

        foreach (var a in emr.Appointments.OrderBy(a => a.PrescribedAt))
        {
            int i = _appointmentsGrid.Rows.Add(
                a.TypeName, a.Title, a.Details,
                a.Status == AppointmentStatus.Completed ? "выполнено" : "назначено",
                a.CompletedByName,
                a.CompletedAt?.ToString("dd.MM.yyyy HH:mm") ?? "");
            _appointmentsGrid.Rows[i].Tag = a.Id;
        }

        SetActionsEnabled(emr.Status == EmrStatus.Active, emr.Status == EmrStatus.Discharged);
        UpdatePerformers();
    }

    private void SetActionsEnabled(bool active, bool discharged)
    {
        _attendingCombo.Enabled = _assignDoctorBtn.Enabled = active;
        _prescribeBtn.Enabled = _performerCombo.Enabled = _completeBtn.Enabled = _dischargeBtn.Enabled = active;
        _summaryBtn.Enabled = discharged;
    }

    /// <summary>Для выбранного назначения подставляет тех, кто вправе его выполнить.</summary>
    private void UpdatePerformers()
    {
        _performerCombo.Items.Clear();
        if (_currentEmrId == null || _appointmentsGrid.SelectedRows.Count == 0) return;

        if (_appointmentsGrid.SelectedRows[0].Tag is not Guid appointmentId) return;
        try
        {
            foreach (var staff in _service.GetEligiblePerformers(_currentEmrId.Value, appointmentId))
                _performerCombo.Items.Add(staff);
            if (_performerCombo.Items.Count > 0)
                _performerCombo.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
        }
    }

    // =====================================================================
    // Действия пользователя
    // =====================================================================

    private void AddPatient()
    {
        using var form = new PatientForm(_service);
        if (form.ShowDialog(this) == DialogResult.OK)
            RefreshPatients();
    }

    private void EditPatient()
    {
        if (_patientsGrid.SelectedRows.Count == 0) return;
        var patient = (Patient)_patientsGrid.SelectedRows[0].Tag!;
        using var form = new PatientForm(_service, patient);
        if (form.ShowDialog(this) == DialogResult.OK)
            RefreshPatients();
    }

    private void DeletePatient()
    {
        if (_patientsGrid.SelectedRows.Count == 0)
        {
            UiHelper.ShowInfo(this, "Выберите пациента в таблице.");
            return;
        }
        var patient = (Patient)_patientsGrid.SelectedRows[0].Tag!;

        var answer = MessageBox.Show(this,
            $"Удалить пациента {patient.FullName}?\r\nВместе с ним будут удалены его выписанные ЭМК. Отменить это действие нельзя.",
            "Удаление пациента", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;

        try
        {
            _service.DeletePatient(patient.Id);
            RefreshPatients();
            RefreshAdmission();
            RefreshEmrList();
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
        }
    }

    private void Admit()
    {
        if (_admPatient.SelectedItem is not Patient patient)
        {
            UiHelper.ShowInfo(this, "Нет пациентов для госпитализации. Сначала добавьте пациента на вкладке «Пациенты».");
            return;
        }
        if (_admDoctor.SelectedItem is not Doctor doctor || _admDepartment.SelectedItem is not Department department)
        {
            UiHelper.ShowInfo(this, "Выберите дежурного врача и отделение.");
            return;
        }

        try
        {
            var emr = _service.AdmitPatient(patient.Id, doctor.Id, _admDiagnosis.Text, department.Id);
            _admDiagnosis.Clear();
            _currentEmrId = emr.Id;
            RefreshAdmission();
            _tabs.SelectedTab = _treatmentTab;   // событие обновит список ЭМК
            RefreshEmrList();
            UiHelper.ShowInfo(this, $"ЭМК создана. Пациент {patient.FullName} направлен в отделение «{department.Name}». " +
                                    "Закрепите за ним лечащего врача.");
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
        }
    }

    private void AssignDoctor()
    {
        if (_currentEmrId == null || _attendingCombo.SelectedItem is not Doctor doctor)
        {
            UiHelper.ShowInfo(this, "Выберите врача.");
            return;
        }
        try
        {
            _service.AssignAttendingDoctor(_currentEmrId.Value, doctor.Id);
            RefreshEmrList();
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
        }
    }

    private void Prescribe()
    {
        if (_currentEmrId == null) return;
        try
        {
            var emr = _service.GetEmr(_currentEmrId.Value);
            if (emr.AttendingDoctorId == null)
            {
                UiHelper.ShowInfo(this, "Сначала закрепите за пациентом лечащего врача.");
                return;
            }

            using var form = new AppointmentForm();
            if (form.ShowDialog(this) != DialogResult.OK || form.Result == null) return;

            _service.Prescribe(emr.Id, emr.AttendingDoctorId.Value, form.Result);
            ShowEmrDetails();
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
        }
    }

    private void CompleteAppointment()
    {
        if (_currentEmrId == null || _appointmentsGrid.SelectedRows.Count == 0)
        {
            UiHelper.ShowInfo(this, "Выберите назначение в таблице.");
            return;
        }
        if (_performerCombo.SelectedItem is not Staff performer)
        {
            UiHelper.ShowInfo(this, "Выберите исполнителя.");
            return;
        }

        var appointmentId = (Guid)_appointmentsGrid.SelectedRows[0].Tag!;
        try
        {
            _service.CompleteAppointment(_currentEmrId.Value, appointmentId, performer.Id);
            ShowEmrDetails();
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
        }
    }

    private void Discharge()
    {
        if (_currentEmrId == null) return;

        string? reason = UiHelper.Prompt(this, "Выписка пациента", "Причина выписки (например, «Выздоровление»):");
        if (reason == null) return;

        try
        {
            var summary = _service.DischargePatient(_currentEmrId.Value, reason);
            RefreshEmrList();
            ShowSummaryDialog(summary);
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
        }
    }

    private void ShowSummary()
    {
        if (_currentEmrId == null) return;
        try
        {
            ShowSummaryDialog(_service.GetDischargeSummary(_currentEmrId.Value));
        }
        catch (Exception ex)
        {
            UiHelper.ShowError(this, ex);
        }
    }

    private void ShowSummaryDialog(DischargeSummary summary)
    {
        string fileName = $"Эпикриз {summary.Patient.LastName} {summary.DischargedAt:yyyy-MM-dd}.txt";
        using var form = new DischargeSummaryForm(summary.ToText(), fileName);
        form.ShowDialog(this);
    }
}
