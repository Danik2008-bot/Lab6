namespace Hospital.BusinessObjects;

/// <summary>
/// Электронная медицинская карта (ЭМК) пациента на время госпитализации.
/// Хранит диагноз при поступлении, отделение, лечащего врача и назначения вместе с отметками о выполнении.
/// </summary>
public class Emr : BusinessObject
{
    public Guid PatientId { get; set; }
    public Guid CreatedByDoctorId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string InitialDiagnosis { get; set; } = "";
    public Guid DepartmentId { get; set; }

    /// <summary>Лечащий врач отделения; назначается после направления в отделение.</summary>
    public Guid? AttendingDoctorId { get; set; }

    public List<Appointment> Appointments { get; } = new();

    public EmrStatus Status { get; set; } = EmrStatus.Active;
    public DateTime? DischargedAt { get; set; }
    public string DischargeReason { get; set; } = "";

    protected override void Validate()
    {
        if (PatientId == Guid.Empty)
            AddBrokenRule(nameof(PatientId), "Не указан пациент.");
        if (DepartmentId == Guid.Empty)
            AddBrokenRule(nameof(DepartmentId), "Не указано отделение.");
        if (string.IsNullOrWhiteSpace(InitialDiagnosis))
            AddBrokenRule(nameof(InitialDiagnosis), "Укажите диагноз при поступлении.");
    }

    private void EnsureActive()
    {
        if (Status == EmrStatus.Discharged)
            throw new BusinessRuleViolationException("Пациент уже выписан, ЭМК закрыта для изменений.");
    }

    /// <summary>Закрепляет за пациентом врача того отделения, куда пациент направлен.</summary>
    public void AssignAttendingDoctor(Doctor doctor)
    {
        EnsureActive();
        if (doctor.IsDutyDoctor || doctor.DepartmentId != DepartmentId)
            throw new BusinessRuleViolationException(
                "Лечащим врачом может быть только врач того отделения, куда направлен пациент.");
        AttendingDoctorId = doctor.Id;
    }

    /// <summary>Врач назначает лечение. Назначать может только лечащий врач.</summary>
    public void Prescribe(Doctor doctor, Appointment appointment)
    {
        EnsureActive();
        if (AttendingDoctorId == null)
            throw new BusinessRuleViolationException("Сначала закрепите за пациентом лечащего врача.");
        if (AttendingDoctorId != doctor.Id)
            throw new BusinessRuleViolationException("Лечение назначает только лечащий врач пациента.");

        appointment.PrescribedByDoctorId = doctor.Id;
        appointment.PrescribedAt = DateTime.Now;
        appointment.EnsureValid();
        Appointments.Add(appointment);
    }

    /// <summary>Вносит в ЭМК запись о выполнении назначения.</summary>
    public void CompleteAppointment(Guid appointmentId, Staff performer, DateTime when)
    {
        EnsureActive();
        var appointment = Appointments.FirstOrDefault(a => a.Id == appointmentId)
            ?? throw new BusinessRuleViolationException("Назначение не найдено в ЭМК.");

        bool sameDepartment = performer switch
        {
            Doctor d => d.DepartmentId == DepartmentId,
            Nurse n => n.DepartmentId == DepartmentId,
            _ => false
        };
        if (!sameDepartment)
            throw new BusinessRuleViolationException("Исполнитель должен работать в отделении пациента.");

        appointment.Complete(performer, when);
    }

    /// <summary>Выписывает пациента.</summary>
    public void Discharge(DateTime when, string reason)
    {
        EnsureActive();
        if (when < CreatedAt)
            throw new BusinessRuleViolationException("Дата выписки не может быть раньше даты поступления.");
        Status = EmrStatus.Discharged;
        DischargedAt = when;
        DischargeReason = reason?.Trim() ?? "";
    }
}
