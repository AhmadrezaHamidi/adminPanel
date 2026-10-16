using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Screenplay;
using AdminPanel.E2E.Tasks;
using static AdminPanel.E2E.Abilities.CallThePanelApi;

namespace AdminPanel.E2E.Questions;

/// <summary>نتیجهٔ آخرین کار بازیگر (پاسخ + تغییرات DB).</summary>
public sealed class TheLastOutcome : IQuestion<Outcome>
{
    public static TheLastOutcome Value { get; } = new();
    public Task<Outcome> AnsweredBy(Actor actor) => Task.FromResult(Notes.LastOutcomeOf(actor));
}

/// <summary>ردیف یک جدول در دیتابیس (منبع حقیقت برای ردگیری).</summary>
public sealed class TheStoredRow(string service, string table, int id) : IQuestion<Row?>
{
    public static TheStoredRow InFacility(string table, int id) => new("facility", table, id);
    public static TheStoredRow InIdentity(string table, int id) => new("identity", table, id);

    public async Task<Row?> AnsweredBy(Actor actor)
    {
        var db = TraceTheDatabase.As(actor);
        var probe = service == "facility" ? db.Facility : db.Identity;
        return (await probe.Query(table, "Id = @id", ("@id", id))).SingleOrDefault();
    }
}

/// <summary>وضعیت فعلی درخواست وام از دیتابیس.</summary>
public sealed class TheLoanStatus(int requestId) : IQuestion<LoanStatus>
{
    public static TheLoanStatus Of(int requestId) => new(requestId);

    public async Task<LoanStatus> AnsweredBy(Actor actor)
    {
        var row = await TheStoredRow.InFacility("LoanRequests", requestId).AnsweredBy(actor);
        row.Should().NotBeNull($"درخواست {requestId} باید در دیتابیس باشد");
        return (LoanStatus)int.Parse(row!["Status"]!);
    }
}

/// <summary>شناسهٔ ردیف‌های یک صف/فهرست که بازیگر می‌بیند.</summary>
public sealed class TheVisibleIds(string path) : IQuestion<IReadOnlyList<int>>
{
    public static TheVisibleIds In(string facilityPath) => new($"{Facility}/{facilityPath}");

    public async Task<IReadOnlyList<int>> AnsweredBy(Actor actor)
    {
        var response = await CallThePanelApi.As(actor).Get(path);
        response.ShouldSucceed($"{actor} باید {path} را ببیند");
        return response.Items.Select(i => int.Parse(i["id"]!.ToString())).ToList();
    }
}

/// <summary>کلیدهای مجوز بازیگر از Me (Identity).</summary>
public sealed class ThePermissions : IQuestion<IReadOnlySet<string>>
{
    public static ThePermissions OfTheActor { get; } = new();

    public async Task<IReadOnlySet<string>> AnsweredBy(Actor actor)
    {
        var me = (await CallThePanelApi.As(actor).Get($"{Admin}/Authentication/Me")).ShouldSucceed("Me").Data!;
        return me["permissions"]!.AsArray().Select(p => p!["key"]!.ToString()).ToHashSet();
    }
}

/// <summary>کد وضعیت HTTP برای یک مسیر (برای سنجش دسترسی).</summary>
public sealed class TheStatusCode(string path) : IQuestion<int>
{
    public static TheStatusCode Of(string path) => new(path);

    public async Task<int> AnsweredBy(Actor actor) => (int)(await CallThePanelApi.As(actor).Get(path)).Status;
}
