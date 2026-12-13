namespace Hospital.BusinessObjects;

public class Patient : Person
{
    public Gender Gender { get; set; }
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";

    protected override void Validate()
    {
        base.Validate();
        if (string.IsNullOrWhiteSpace(Address))
            AddBrokenRule(nameof(Address), "Укажите адрес проживания.");
        if (!string.IsNullOrWhiteSpace(Phone) && Phone.Count(char.IsDigit) < 5)
            AddBrokenRule(nameof(Phone), "Телефон должен содержать не менее 5 цифр.");
    }
}
