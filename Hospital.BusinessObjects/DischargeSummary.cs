using System.Text;

namespace Hospital.BusinessObjects;

/// <summary>
/// Выписной эпикриз: персональные данные пациента, период пребывания, диагноз при поступлении
/// и перечень выполненных назначений.
/// </summary>
public class DischargeSummary
{
    public Patient Patient { get; }
    public Department Department { get; }
    public Doctor? AttendingDoctor { get; }
    public Emr Emr { get; }

    public DischargeSummary(Patient patient, Department department, Doctor? attendingDoctor, Emr emr)
    {
        if (emr.Status != EmrStatus.Discharged || emr.DischargedAt == null)
            throw new BusinessRuleViolationException("Эпикриз формируется только для выписанного пациента.");
        Patient = patient;
        Department = department;
        AttendingDoctor = attendingDoctor;
        Emr = emr;
    }

    public DateTime AdmittedAt => Emr.CreatedAt;
    public DateTime DischargedAt => Emr.DischargedAt!.Value;

    /// <summary>Длительность пребывания в календарных днях (день поступления и день выписки считаются).</summary>
    public int DaysInHospital => (DischargedAt.Date - AdmittedAt.Date).Days + 1;

    public IEnumerable<Appointment> CompletedAppointments(AppointmentCategory category) =>
        Emr.Appointments
            .Where(a => a.Status == AppointmentStatus.Completed && a.Category == category)
            .OrderBy(a => a.CompletedAt);

    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine("ВЫПИСНОЙ ЭПИКРИЗ");
        sb.AppendLine(new string('=', 60));
        sb.AppendLine();
        sb.AppendLine("Пациент");
        sb.AppendLine($"  ФИО: {Patient.FullName}");
        sb.AppendLine($"  Дата рождения: {Patient.BirthDate:dd.MM.yyyy}");
        sb.AppendLine($"  Пол: {(Patient.Gender == Gender.Male ? "мужской" : "женский")}");
        sb.AppendLine($"  Адрес: {Patient.Address}");
        if (!string.IsNullOrWhiteSpace(Patient.Phone))
            sb.AppendLine($"  Телефон: {Patient.Phone}");
        sb.AppendLine();
        sb.AppendLine("Пребывание в стационаре");
        sb.AppendLine($"  Поступил: {AdmittedAt:dd.MM.yyyy HH:mm}");
        sb.AppendLine($"  Выписан: {DischargedAt:dd.MM.yyyy HH:mm}");
        sb.AppendLine($"  Дней в стационаре: {DaysInHospital}");
        sb.AppendLine($"  Отделение: {Department.Name}");
        if (AttendingDoctor != null)
            sb.AppendLine($"  Лечащий врач: {AttendingDoctor.FullName} ({AttendingDoctor.Specialty})");
        if (!string.IsNullOrWhiteSpace(Emr.DischargeReason))
            sb.AppendLine($"  Причина выписки: {Emr.DischargeReason}");
        sb.AppendLine();
        sb.AppendLine($"Диагноз при поступлении: {Emr.InitialDiagnosis}");

        AppendSection(sb, "Выполненные медикаментозные назначения", AppointmentCategory.Medication);
        AppendSection(sb, "Выполненные диагностические назначения", AppointmentCategory.Diagnostic);
        AppendSection(sb, "Выполненные профилактические назначения", AppointmentCategory.Preventive);
        return sb.ToString();
    }

    private void AppendSection(StringBuilder sb, string title, AppointmentCategory category)
    {
        sb.AppendLine();
        sb.AppendLine(title);
        var items = CompletedAppointments(category).ToList();
        if (items.Count == 0)
        {
            sb.AppendLine("  нет");
            return;
        }
        foreach (var a in items)
        {
            string details = string.IsNullOrEmpty(a.Details) ? "" : $" ({a.Details})";
            sb.AppendLine($"  - {a.TypeName}: {a.Title}{details}; выполнил(а) {a.CompletedByName}, {a.CompletedAt:dd.MM.yyyy HH:mm}");
        }
    }
}
