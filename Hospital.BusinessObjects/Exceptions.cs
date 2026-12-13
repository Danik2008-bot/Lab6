namespace Hospital.BusinessObjects;

/// <summary>Объект не прошёл валидацию. Содержит список нарушенных правил.</summary>
public class ValidationException : Exception
{
    public IReadOnlyList<BusinessRule> BrokenRules { get; }

    public ValidationException(IEnumerable<BusinessRule> rules)
        : base(string.Join(Environment.NewLine, rules.Select(r => r.Error)))
    {
        BrokenRules = rules.ToList();
    }
}

/// <summary>Нарушено бизнес-правило предметной области (например, таблетки выполняет не медсестра).</summary>
public class BusinessRuleViolationException : Exception
{
    public BusinessRuleViolationException(string message) : base(message) { }
}
