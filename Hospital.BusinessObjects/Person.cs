namespace Hospital.BusinessObjects;

/// <summary>Человек: общие данные пациента и сотрудников больницы.</summary>
public abstract class Person : BusinessObject
{
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string MiddleName { get; set; } = "";
    public DateTime BirthDate { get; set; }

    public string FullName => string.Join(" ",
        new[] { LastName, FirstName, MiddleName }.Where(s => !string.IsNullOrWhiteSpace(s)));

    protected override void Validate()
    {
        if (string.IsNullOrWhiteSpace(LastName))
            AddBrokenRule(nameof(LastName), "Укажите фамилию.");
        if (string.IsNullOrWhiteSpace(FirstName))
            AddBrokenRule(nameof(FirstName), "Укажите имя.");
        if (BirthDate.Date > DateTime.Today)
            AddBrokenRule(nameof(BirthDate), "Дата рождения не может быть в будущем.");
        else if (BirthDate.Date < DateTime.Today.AddYears(-130))
            AddBrokenRule(nameof(BirthDate), "Дата рождения слишком ранняя.");
    }

    public override string ToString() => FullName;
}
