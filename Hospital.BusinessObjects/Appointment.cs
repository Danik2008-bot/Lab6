namespace Hospital.BusinessObjects;

/// <summary>
/// Назначение врача. Наследники определяют вид назначения, его параметры
/// и то, кто имеет право его выполнить.
/// </summary>
public abstract class Appointment : BusinessObject
{
    /// <summary>Название: препарат или процедура.</summary>
    public string Title { get; set; } = "";

    public DateTime PrescribedAt { get; set; } = DateTime.Now;
    public Guid PrescribedByDoctorId { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Prescribed;
    public DateTime? CompletedAt { get; set; }
    public Guid? CompletedByStaffId { get; set; }

    /// <summary>ФИО исполнителя сохраняется в записи, чтобы эпикриз не зависел от справочника персонала.</summary>
    public string CompletedByName { get; set; } = "";

    public abstract AppointmentCategory Category { get; }

    /// <summary>Тип назначения для отображения: «Инъекция», «Таблетки» и т.д.</summary>
    public abstract string TypeName { get; }

    /// <summary>Параметры назначения (количество, дозировка, срок).</summary>
    public abstract string Details { get; }

    /// <summary>Правило «кто выполняет»: медикаментозные назначения - медсестра, остальные - врач.</summary>
    public abstract bool CanBePerformedBy(Staff staff);

    protected override void Validate()
    {
        if (string.IsNullOrWhiteSpace(Title))
            AddBrokenRule(nameof(Title), "Укажите название назначения.");
    }

    /// <summary>Отмечает назначение выполненным и фиксирует исполнителя.</summary>
    public void Complete(Staff performer, DateTime when)
    {
        if (Status == AppointmentStatus.Completed)
            throw new BusinessRuleViolationException("Назначение уже выполнено.");
        if (!CanBePerformedBy(performer))
            throw new BusinessRuleViolationException(
                $"Назначение «{TypeName}» не может выполнять сотрудник с должностью «{performer.Position}».");

        Status = AppointmentStatus.Completed;
        CompletedAt = when;
        CompletedByStaffId = performer.Id;
        CompletedByName = performer.FullName;
    }
}

/// <summary>Медикаментозное назначение выполняет только медсестра.</summary>
public abstract class MedicationAppointment : Appointment
{
    public override AppointmentCategory Category => AppointmentCategory.Medication;
    public override bool CanBePerformedBy(Staff staff) => staff is Nurse;
}

/// <summary>Инъекции: врач определяет количество.</summary>
public class InjectionAppointment : MedicationAppointment
{
    public int Count { get; set; }

    public override string TypeName => "Инъекция";
    public override string Details => $"количество: {Count}";

    protected override void Validate()
    {
        base.Validate();
        if (Count <= 0)
            AddBrokenRule(nameof(Count), "Количество инъекций должно быть больше нуля.");
    }
}

/// <summary>Таблетки: врач определяет дозировку и количество дней приёма.</summary>
public class TabletAppointment : MedicationAppointment
{
    public string Dosage { get; set; } = "";
    public int Days { get; set; }

    public override string TypeName => "Таблетки";
    public override string Details => $"дозировка: {Dosage}, дней приёма: {Days}";

    protected override void Validate()
    {
        base.Validate();
        if (string.IsNullOrWhiteSpace(Dosage))
            AddBrokenRule(nameof(Dosage), "Укажите дозировку.");
        if (Days <= 0)
            AddBrokenRule(nameof(Days), "Количество дней приёма должно быть больше нуля.");
    }
}

/// <summary>Диагностика (анализ крови, УЗИ, КТ, ФГДС и др.) - выполняет врач.</summary>
public class DiagnosticAppointment : Appointment
{
    public override AppointmentCategory Category => AppointmentCategory.Diagnostic;
    public override string TypeName => "Диагностика";
    public override string Details => "";
    public override bool CanBePerformedBy(Staff staff) => staff is Doctor;
}

/// <summary>Профилактика (массаж, ЛФК и др.) - выполняет врач.</summary>
public class PreventiveAppointment : Appointment
{
    public override AppointmentCategory Category => AppointmentCategory.Preventive;
    public override string TypeName => "Профилактика";
    public override string Details => "";
    public override bool CanBePerformedBy(Staff staff) => staff is Doctor;
}
