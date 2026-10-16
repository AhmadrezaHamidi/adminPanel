using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Screenplay;

namespace AdminPanel.E2E.Tasks;

/// <summary>نتیجهٔ آخرین کار بازیگر: پاسخ API و ردیف‌های عوض‌شدهٔ دیتابیس.</summary>
public sealed record Outcome(string Title, ApiResponse Response, DatabaseChanges Changes);

/// <summary>کلیدهای حافظهٔ بازیگر بین گام‌ها.</summary>
public static class Notes
{
    public const string LastOutcome = "outcome";
    public const string CompanyId = "company";
    public const string PersonnelIds = "personnel";
    public const string LoanRequestIds = "loans";
    public const string PanelUserId = "panel-user";
    public const string ReasonId = "reason";

    public static Outcome LastOutcomeOf(Actor actor) => actor.Recall<Outcome>(LastOutcome);
    public static int CompanyOf(Actor actor) => actor.Recall<int>(CompanyId);
    public static List<int> PersonnelOf(Actor actor) => actor.Remembers(PersonnelIds) ? actor.Recall<List<int>>(PersonnelIds) : [];
    public static List<int> LoansOf(Actor actor) => actor.Remembers(LoanRequestIds) ? actor.Recall<List<int>>(LoanRequestIds) : [];
}

/// <summary>
/// کار کسب‌وکاری که دیتابیس را عوض می‌کند (Template Method): زیرکلاس فقط تماس API را می‌نویسد،
/// ردگیری قبل/بعد دیتابیس و نگه‌داشتن نتیجه اینجا یک‌جا انجام می‌شود.
/// کار خودش موفقیت را assert نمی‌کند تا سناریوهای منفی هم با همین کارها نوشته شوند.
/// </summary>
public abstract class TracedTask : ITask
{
    protected abstract string Title(Actor actor);
    protected abstract Task<ApiResponse> Execute(Actor actor, CallThePanelApi api);

    /// <summary>بعد از موفقیت: شناسه‌های تازه را از تغییرات دیتابیس به حافظهٔ بازیگر بسپار.</summary>
    protected virtual void Remember(Actor actor, ApiResponse response, DatabaseChanges changes) { }

    public async Task PerformAs(Actor actor)
    {
        var api = CallThePanelApi.As(actor);
        var title = Title(actor);
        ApiResponse? response = null;
        var changes = await TraceTheDatabase.As(actor).WhileDoing($"{actor.Name}: {title}", async () => response = await Execute(actor, api));
        actor.Remember(Notes.LastOutcome, new Outcome(title, response!, changes));
        if (response!.IsSuccess)
            Remember(actor, response, changes);
    }

    public override string ToString() => GetType().Name;
}

/// <summary>خواندن ساده بدون ردگیری دیتابیس؛ نتیجه را مثل بقیه نگه می‌دارد.</summary>
public sealed class Open(string path) : ITask
{
    public static Open Page(string path) => new(path);

    public async Task PerformAs(Actor actor)
    {
        var response = await CallThePanelApi.As(actor).Get(path);
        actor.Remember(Notes.LastOutcome, new Outcome($"GET {path}", response, new DatabaseChanges([])));
    }
}
