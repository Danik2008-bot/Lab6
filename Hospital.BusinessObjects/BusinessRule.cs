namespace Hospital.BusinessObjects;

/// <summary>Нарушенное правило валидации: к какому свойству относится и что не так.</summary>
public class BusinessRule
{
    public string PropertyName { get; }
    public string Error { get; }

    public BusinessRule(string propertyName, string error)
    {
        PropertyName = propertyName;
        Error = error;
    }

    public override string ToString() => $"{PropertyName}: {Error}";
}
