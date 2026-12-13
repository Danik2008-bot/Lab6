namespace Hospital.BusinessObjects;

public enum Gender
{
    Male,
    Female
}

public enum AppointmentStatus
{
    Prescribed,
    Completed
}

public enum EmrStatus
{
    Active,
    Discharged
}

/// <summary>Вид назначения (для группировки в выписном эпикризе).</summary>
public enum AppointmentCategory
{
    Medication,
    Diagnostic,
    Preventive
}
