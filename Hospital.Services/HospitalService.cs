using Hospital.BusinessObjects;
using Hospital.DataLayer;

namespace Hospital.Services;

/// <summary>
/// Уровень сервисов (паттерн «Фасад»). Единственная точка входа для уровня представления:
/// скрывает DAO и бизнес-правила, выполняет сценарии работы больницы.
/// </summary>
public class HospitalService
{
    private readonly IPatientDao _patients;
    private readonly IStaffDao _staff;
    private readonly IDepartmentDao _departments;
    private readonly IEmrDao _emrs;

    public HospitalService(IPatientDao patients, IStaffDao staff, IDepartmentDao departments, IEmrDao emrs)
    {
        _patients = patients;
        _staff = staff;
        _departments = departments;
        _emrs = emrs;
        SeedData.EnsureCreated(_departments, _staff);
    }

    /// <summary>Создаёт сервис с XML-хранилищем в указанной папке.</summary>
    public HospitalService(string dataFolder)
        : this(new PatientDao(dataFolder), new StaffDao(dataFolder),
               new DepartmentDao(dataFolder), new EmrDao(dataFolder))
    {
    }

    // ---------------- справочники ----------------

    public IReadOnlyList<Department> GetDepartments() =>
        _departments.GetAll().OrderBy(d => d.Name).ToList();

    public IReadOnlyList<Doctor> GetDutyDoctors() =>
        _staff.GetDoctors().Where(d => d.IsDutyDoctor).OrderBy(d => d.FullName).ToList();

    public IReadOnlyList<Doctor> GetDepartmentDoctors(Guid departmentId) =>
        _staff.GetDoctors()
            .Where(d => !d.IsDutyDoctor && d.DepartmentId == departmentId)
            .OrderBy(d => d.FullName).ToList();

    public IReadOnlyList<Nurse> GetDepartmentNurses(Guid departmentId) =>
        _staff.GetNurses().Where(n => n.DepartmentId == departmentId)
            .OrderBy(n => n.FullName).ToList();

    public IReadOnlyList<Staff> GetAllStaff() =>
        _staff.GetDoctors().Cast<Staff>().Concat(_staff.GetNurses())
            .OrderBy(s => s.Position).ThenBy(s => s.FullName).ToList();

    public string GetDepartmentName(Guid? departmentId) =>
        departmentId == null ? "" : _departments.GetById(departmentId.Value)?.Name ?? "";

    public string GetStaffName(Guid? staffId) =>
        staffId == null ? "" : _staff.GetById(staffId.Value)?.FullName ?? "";

    // ---------------- пациенты ----------------

    public IReadOnlyList<Patient> GetPatients() =>
        _patients.GetAll().OrderBy(p => p.FullName).ToList();

    public Patient? GetPatient(Guid id) => _patients.GetById(id);

    /// <summary>Пациенты, которые сейчас не госпитализированы (их можно положить в больницу).</summary>
    public IReadOnlyList<Patient> GetPatientsAvailableForAdmission()
    {
        var busy = _emrs.GetAll().Where(e => e.Status == EmrStatus.Active)
            .Select(e => e.PatientId).ToHashSet();
        return GetPatients().Where(p => !busy.Contains(p.Id)).ToList();
    }

    /// <summary>Сохраняет нового или изменённого пациента после проверки.</summary>
    public void SavePatient(Patient patient)
    {
        patient.EnsureValid();
        _patients.Save(patient);
    }

    /// <summary>
    /// Удаляет пациента вместе с его закрытыми ЭМК. Пациента, который сейчас на лечении, удалить нельзя.
    /// </summary>
    public void DeletePatient(Guid patientId)
    {
        var patient = _patients.GetById(patientId)
            ?? throw new BusinessRuleViolationException("Пациент не найден.");

        var emrs = _emrs.GetAll().Where(e => e.PatientId == patientId).ToList();
        if (emrs.Any(e => e.Status == EmrStatus.Active))
            throw new BusinessRuleViolationException(
                $"Пациент {patient.FullName} сейчас на лечении. Сначала выпишите его.");

        foreach (var emr in emrs)
            _emrs.Delete(emr.Id);
        _patients.Delete(patientId);
    }

    // ---------------- госпитализация ----------------

    /// <summary>
    /// Дежурный врач проводит первичный осмотр, создаёт ЭМК и направляет пациента в отделение.
    /// </summary>
    public Emr AdmitPatient(Guid patientId, Guid dutyDoctorId, string initialDiagnosis, Guid departmentId)
    {
        var patient = _patients.GetById(patientId)
            ?? throw new BusinessRuleViolationException("Пациент не найден.");
        var doctor = _staff.GetById(dutyDoctorId) as Doctor
            ?? throw new BusinessRuleViolationException("Врач не найден.");
        if (!doctor.IsDutyDoctor)
            throw new BusinessRuleViolationException("Первичный осмотр и создание ЭМК выполняет дежурный врач.");
        _ = _departments.GetById(departmentId)
            ?? throw new BusinessRuleViolationException("Отделение не найдено.");
        if (_emrs.GetActiveByPatient(patientId) != null)
            throw new BusinessRuleViolationException($"Пациент {patient.FullName} уже госпитализирован.");

        var emr = new Emr
        {
            PatientId = patientId,
            CreatedByDoctorId = dutyDoctorId,
            InitialDiagnosis = initialDiagnosis?.Trim() ?? "",
            DepartmentId = departmentId,
            CreatedAt = DateTime.Now
        };
        emr.EnsureValid();
        _emrs.Save(emr);
        return emr;
    }

    // ---------------- лечение ----------------

    public IReadOnlyList<EmrListItem> GetEmrList(bool includeDischarged)
    {
        return _emrs.GetAll()
            .Where(e => includeDischarged || e.Status == EmrStatus.Active)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new EmrListItem(
                e.Id,
                _patients.GetById(e.PatientId)?.FullName ?? "(пациент удалён)",
                GetDepartmentName(e.DepartmentId),
                GetStaffName(e.AttendingDoctorId),
                e.CreatedAt,
                e.Status))
            .ToList();
    }

    public Emr GetEmr(Guid emrId) =>
        _emrs.GetById(emrId) ?? throw new BusinessRuleViolationException("ЭМК не найдена.");

    /// <summary>В отделении за пациентом закрепляется врач.</summary>
    public void AssignAttendingDoctor(Guid emrId, Guid doctorId)
    {
        var emr = GetEmr(emrId);
        var doctor = _staff.GetById(doctorId) as Doctor
            ?? throw new BusinessRuleViolationException("Врач не найден.");
        emr.AssignAttendingDoctor(doctor);
        _emrs.Save(emr);
    }

    /// <summary>Врач назначает пациенту лечение.</summary>
    public void Prescribe(Guid emrId, Guid doctorId, Appointment appointment)
    {
        var emr = GetEmr(emrId);
        var doctor = _staff.GetById(doctorId) as Doctor
            ?? throw new BusinessRuleViolationException("Врач не найден.");
        emr.Prescribe(doctor, appointment);
        _emrs.Save(emr);
    }

    /// <summary>
    /// Сотрудники, которые могут выполнить данное назначение: медикаментозные - медсёстры отделения,
    /// остальные - врачи отделения.
    /// </summary>
    public IReadOnlyList<Staff> GetEligiblePerformers(Guid emrId, Guid appointmentId)
    {
        var emr = GetEmr(emrId);
        var appointment = emr.Appointments.FirstOrDefault(a => a.Id == appointmentId)
            ?? throw new BusinessRuleViolationException("Назначение не найдено.");

        return appointment.Category == AppointmentCategory.Medication
            ? GetDepartmentNurses(emr.DepartmentId).Cast<Staff>().ToList()
            : GetDepartmentDoctors(emr.DepartmentId).Cast<Staff>().ToList();
    }

    /// <summary>Выполнение назначения фиксируется в ЭМК.</summary>
    public void CompleteAppointment(Guid emrId, Guid appointmentId, Guid staffId)
    {
        var emr = GetEmr(emrId);
        var staff = _staff.GetById(staffId)
            ?? throw new BusinessRuleViolationException("Сотрудник не найден.");
        emr.CompleteAppointment(appointmentId, staff, DateTime.Now);
        _emrs.Save(emr);
    }

    // ---------------- выписка ----------------

    /// <summary>Выписывает пациента и формирует выписной эпикриз.</summary>
    public DischargeSummary DischargePatient(Guid emrId, string reason)
    {
        var emr = GetEmr(emrId);
        emr.Discharge(DateTime.Now, reason);
        _emrs.Save(emr);
        return BuildSummary(emr);
    }

    /// <summary>Эпикриз ранее выписанного пациента.</summary>
    public DischargeSummary GetDischargeSummary(Guid emrId) => BuildSummary(GetEmr(emrId));

    private DischargeSummary BuildSummary(Emr emr)
    {
        var patient = _patients.GetById(emr.PatientId)
            ?? throw new BusinessRuleViolationException("Пациент не найден.");
        var department = _departments.GetById(emr.DepartmentId)
            ?? throw new BusinessRuleViolationException("Отделение не найдено.");
        var doctor = emr.AttendingDoctorId == null
            ? null
            : _staff.GetById(emr.AttendingDoctorId.Value) as Doctor;
        return new DischargeSummary(patient, department, doctor, emr);
    }
}
