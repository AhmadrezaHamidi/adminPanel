using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Screenplay;
using static AdminPanel.E2E.Abilities.CallThePanelApi;

namespace AdminPanel.E2E.Tasks;

/// <summary>«انتخاب شرکت» در دراپ‌داون: از Lookup همان شرکت‌هایی که بازیگر حق دیدنشان را دارد.</summary>
public sealed class LoadCompany : ITask
{
    private readonly string? _nameContains;

    private LoadCompany(string? nameContains) => _nameContains = nameContains;

    public static LoadCompany FromLookup() => new(null);
    public static LoadCompany Named(string nameContains) => new(nameContains);

    public async Task PerformAs(Actor actor)
    {
        var response = await CallThePanelApi.As(actor).Get($"{Facility}/Companies/Lookup");
        response.ShouldSucceed($"{actor} باید فهرست شرکت‌ها را ببیند");
        var company = response.Items.FirstOrDefault(c => _nameContains is null || c["title"]!.ToString().Contains(_nameContains));
        company.Should().NotBeNull($"{actor} باید شرکت «{_nameContains ?? "هر"}» را در فهرست ببیند: {response.Describe()}");
        actor.Remember(Notes.CompanyId, int.Parse(company!["id"]!.ToString()));
        actor.Remember(Notes.LastOutcome, new Outcome("Lookup شرکت", response, new DatabaseChanges([])));
    }
}

/// <summary>ثبت شرکت جدید (US-B2) با تفاهم‌نامه.</summary>
public sealed class RegisterCompany(CompanyBuilder company) : TracedTask
{
    public static RegisterCompany Using(CompanyBuilder company) => new(company);

    protected override string Title(Actor actor) => $"ثبت شرکت «{company.Name}»";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.PostForm($"{Facility}/Companies", company.ToForm());

    protected override void Remember(Actor actor, ApiResponse response, DatabaseChanges changes)
    {
        var inserted = changes.InsertedInto("facility.Companies").FirstOrDefault();
        if (inserted is not null)
            actor.Remember(Notes.CompanyId, int.Parse(inserted.Key));
    }
}

/// <summary>ثبت میانگین موجودی یک ماه برای شرکت انتخاب‌شده (US-B4).</summary>
public sealed class SaveMonthlyAverage(long amount) : TracedTask
{
    public static SaveMonthlyAverage Of(long amount) => new(amount);

    protected override string Title(Actor actor) => $"ثبت میانگین موجودی {amount:N0} برای شرکت {Notes.CompanyOf(actor)}";

    protected override async Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
    {
        var company = Notes.CompanyOf(actor);
        var balances = await api.Get($"{Facility}/Companies/{company}/Balances");
        balances.ShouldSucceed("میانگین‌های شرکت باید خوانده شود");
        var month = balances.Data!["months"]!.AsArray().First()!["month"]!.ToString();
        return await api.Put($"{Facility}/Companies/{company}/Balances", new
        {
            months = new[] { new { month, averageBalance = amount } },
            rowVersion = balances.Data!["rowVersion"]!.ToString(),
        });
    }
}

/// <summary>لغو قرارداد شرکت با نامه (مدال تصمیم).</summary>
public sealed class CancelTheContract(string description) : TracedTask
{
    public static CancelTheContract Because(string description) => new(description);

    protected override string Title(Actor actor) => $"لغو قرارداد شرکت {Notes.CompanyOf(actor)}";

    protected override async Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
    {
        var reasons = await api.Get($"{Facility}/BasicInfo/Reasons?type=1");
        var reasonId = reasons.Items.First()["id"]!.GetValue<int>();
        return await api.PostForm($"{Facility}/Companies/{Notes.CompanyOf(actor)}/Cancel", new MultipartForm()
            .Field("cancelDate", DateOnly.FromDateTime(DateTime.Today))
            .Field("reasonId", reasonId)
            .Field("description", description)
            .File("letterFile", "letter.pdf", SampleFiles.Pdf));
    }
}

/// <summary>حذف نرم شرکت (فقط ادمین).</summary>
public sealed class RemoveTheCompany(int? companyId, string description) : TracedTask
{
    public static RemoveTheCompany Remembered(string description) => new(null, description);
    public static RemoveTheCompany WithId(int companyId, string description) => new(companyId, description);

    private int Company(Actor actor) => companyId ?? Notes.CompanyOf(actor);

    protected override string Title(Actor actor) => $"حذف شرکت {Company(actor)}";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Delete($"{Facility}/Companies/{Company(actor)}", new { description });
}
