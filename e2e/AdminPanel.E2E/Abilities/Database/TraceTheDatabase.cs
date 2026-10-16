using AdminPanel.E2E.Reporting;
using AdminPanel.E2E.Screenplay;

namespace AdminPanel.E2E.Abilities.Database;

/// <summary>
/// توانایی دیدن دیتابیس: عکس قبل و بعد از یک کار و فهرست ردیف‌های عوض‌شده (ردگیری داده).
/// به پیاده‌سازی دیتابیس‌ها وابسته نیست، فقط به IDatabaseProbe (DIP).
/// </summary>
public sealed class TraceTheDatabase(IReadOnlyList<IDatabaseProbe> probes, IExchangeRecorder recorder) : IAbility
{
    public static TraceTheDatabase As(Actor actor) => actor.AbilityTo<TraceTheDatabase>();

    public IDatabaseProbe Facility => probes.Single(p => p.Name == "facility");
    public IDatabaseProbe Identity => probes.Single(p => p.Name == "identity");

    /// <summary>کار را بین دو عکس اجرا می‌کند و تغییرات را برمی‌گرداند (و در گزارش ثبت می‌کند).</summary>
    public async Task<DatabaseChanges> WhileDoing(string title, Func<Task> work)
    {
        var before = await Snapshot();
        await work();
        var changes = before.ComparedTo(await Snapshot());
        recorder.RecordTrace(title, changes);
        return changes;
    }

    private async Task<DatabaseSnapshot> Snapshot()
        => DatabaseSnapshot.Merge(await Task.WhenAll(probes.Select(p => p.Snapshot())));
}
