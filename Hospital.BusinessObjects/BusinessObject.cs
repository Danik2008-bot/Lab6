namespace Hospital.BusinessObjects;

/// <summary>
/// Базовый класс всех бизнес-сущностей. Хранит идентификатор и реализует механизм валидации:
/// наследник в методе Validate() вызывает AddBrokenRule() для каждого нарушенного правила.
/// </summary>
public abstract class BusinessObject
{
    private readonly List<BusinessRule> _brokenRules = new();

    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Правила, нарушенные при последней проверке.</summary>
    public IReadOnlyList<BusinessRule> BrokenRules => _brokenRules;

    /// <summary>Проверяет объект и возвращает true, если нарушений нет.</summary>
    public bool IsValid
    {
        get
        {
            _brokenRules.Clear();
            Validate();
            return _brokenRules.Count == 0;
        }
    }

    /// <summary>Каждый наследник описывает свои правила валидации.</summary>
    protected abstract void Validate();

    protected void AddBrokenRule(string propertyName, string error)
        => _brokenRules.Add(new BusinessRule(propertyName, error));

    /// <summary>Бросает ValidationException, если объект некорректен.</summary>
    public void EnsureValid()
    {
        if (!IsValid)
            throw new ValidationException(_brokenRules);
    }
}
