namespace Hospital.BusinessObjects;

public class Department : BusinessObject
{
    public string Name { get; set; } = "";

    protected override void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
            AddBrokenRule(nameof(Name), "Укажите название отделения.");
    }

    public override string ToString() => Name;
}
