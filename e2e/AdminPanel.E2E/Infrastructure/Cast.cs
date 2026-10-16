using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Reporting;
using AdminPanel.E2E.Screenplay;

namespace AdminPanel.E2E.Infrastructure;

/// <summary>
/// «بازیگران» یک سناریو (Factory): هر نقش یک بار ساخته و وارد می‌شود و توانایی‌هایش را می‌گیرد.
/// </summary>
public sealed class Cast(PanelEnvironment environment, IExchangeRecorder recorder) : IDisposable
{
    private readonly Dictionary<PanelRole, Actor> _actors = new();
    private readonly List<IDisposable> _owned = [];

    /// <summary>بازیگر با نقش داده‌شده که با کاربر نمونهٔ توسعه‌اش وارد شده است.</summary>
    public async Task<Actor> SignedIn(PanelRole role)
    {
        if (_actors.TryGetValue(role, out var existing))
            return existing;

        var actor = Unsigned(role.DevUserName, role);
        (await CallThePanelApi.As(actor).SignIn(role.DevUserName, role.DevUserName))
            .ShouldSucceed($"{role.PersianTitle} باید با کاربر نمونه وارد شود");
        _actors[role] = actor;
        return actor;
    }

    /// <summary>بازیگری که هنوز وارد نشده (مثلاً کاربر تازه‌ساخته).</summary>
    public Actor Unsigned(string name, PanelRole role)
    {
        var api = CallThePanelApi.At(environment.Settings.BaseUrl, recorder, name);
        _owned.Add(api);
        return new Actor(name, role).WhoCan(api, new TraceTheDatabase(environment.Probes, recorder));
    }

    public void Dispose()
    {
        foreach (var owned in _owned)
            owned.Dispose();
    }
}
