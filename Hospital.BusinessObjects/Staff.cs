namespace Hospital.BusinessObjects;

/// <summary>Сотрудник больницы: врач или медсестра.</summary>
public abstract class Staff : Person
{
    public abstract string Position { get; }
}

public class Doctor : Staff
{
    public override string Position => "Врач";

    public string Specialty { get; set; } = "";

    /// <summary>Дежурный врач проводит первичный осмотр и создаёт ЭМК. К отделению не привязан.</summary>
    public bool IsDutyDoctor { get; set; }

    /// <summary>Отделение, в котором работает врач (для дежурного врача не задаётся).</summary>
    public Guid? DepartmentId { get; set; }

    protected override void Validate()
    {
        base.Validate();
        if (string.IsNullOrWhiteSpace(Specialty))
            AddBrokenRule(nameof(Specialty), "Укажите специальность врача.");
        if (!IsDutyDoctor && DepartmentId == null)
            AddBrokenRule(nameof(DepartmentId), "Врач отделения должен быть привязан к отделению.");
    }
}

public class Nurse : Staff
{
    public override string Position => "Медсестра";

    public Guid? DepartmentId { get; set; }

    protected override void Validate()
    {
        base.Validate();
        if (DepartmentId == null)
            AddBrokenRule(nameof(DepartmentId), "Медсестра должна быть привязана к отделению.");
    }
}
