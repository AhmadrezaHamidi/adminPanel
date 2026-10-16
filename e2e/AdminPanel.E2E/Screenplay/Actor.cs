namespace AdminPanel.E2E.Screenplay;

/// <summary>
/// بازیگر سناریو (Screenplay): کسی که با «توانایی»هایش «کار» انجام می‌دهد و «سؤال» می‌پرسد.
/// خودش هیچ منطق HTTP یا دیتابیسی ندارد (SRP)؛ همه از راه انتزاع‌های IAbility / ITask / IQuestion (DIP).
/// </summary>
public sealed class Actor
{
    private readonly Dictionary<Type, IAbility> _abilities = new();
    private readonly Dictionary<string, object> _memory = new();

    public Actor(string name, PanelRole role)
    {
        Name = name;
        Role = role;
    }

    public string Name { get; }
    public PanelRole Role { get; }

    public Actor WhoCan(params IAbility[] abilities)
    {
        foreach (var ability in abilities)
            _abilities[ability.GetType()] = ability;
        return this;
    }

    public TAbility AbilityTo<TAbility>() where TAbility : IAbility
        => _abilities.TryGetValue(typeof(TAbility), out var ability)
            ? (TAbility)ability
            : throw new InvalidOperationException($"{Name} توانایی {typeof(TAbility).Name} را ندارد.");

    public bool Can<TAbility>() where TAbility : IAbility => _abilities.ContainsKey(typeof(TAbility));

    public async Task AttemptsTo(params ITask[] tasks)
    {
        foreach (var task in tasks)
            await task.PerformAs(this);
    }

    public Task<TAnswer> AsksFor<TAnswer>(IQuestion<TAnswer> question) => question.AnsweredBy(this);

    /// <summary>یادداشت بازیگر بین گام‌ها (مثلاً شناسهٔ شرکت انتخاب‌شده).</summary>
    public void Remember<T>(string key, T value) where T : notnull => _memory[key] = value;

    public T Recall<T>(string key)
        => _memory.TryGetValue(key, out var value)
            ? (T)value
            : throw new InvalidOperationException($"{Name} چیزی با کلید «{key}» به خاطر ندارد.");

    public bool Remembers(string key) => _memory.ContainsKey(key);

    public override string ToString() => $"{Name} ({Role.PersianTitle})";
}
