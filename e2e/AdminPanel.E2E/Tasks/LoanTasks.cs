using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Screenplay;
using static AdminPanel.E2E.Abilities.CallThePanelApi;

namespace AdminPanel.E2E.Tasks;

/// <summary>وضعیت درخواست وام (همان LoanStatus سرویس).</summary>
public enum LoanStatus
{
    PendingManager = 1, RejectedByManager = 2, PendingCredit = 3, RejectedByCredit = 4,
    PendingDigital = 5, RejectedByDigital = 6, Approved = 7, Cancelled = 8,
}

/// <summary>مرحلهٔ تأیید؛ هر مرحله مسیر و صف خودش را دارد.</summary>
public sealed record ApprovalStage(string Title, string Path, bool Multipart)
{
    public static readonly ApprovalStage Manager = new("تأیید مدیر شرکت", "ManagerApprovals", false);
    public static readonly ApprovalStage Credit = new("تأیید اعتبارات", "CreditApprovals", true);
    public static readonly ApprovalStage Digital = new("تأیید شعبهٔ دیجیتال", "DigitalApprovals", true);
}

/// <summary>ثبت درخواست وام با مبلغ یکسان برای پرسنل (US-E5)، روی اولین طرحی که اعتبار کافی دارد.</summary>
public sealed class RequestLoan(IReadOnlyList<int>? personnelIds, long amountEach) : TracedTask
{
    public static RequestLoan ForRememberedPersonnel(long amountEach) => new(null, amountEach);
    public static RequestLoan For(long amountEach, params int[] personnelIds) => new(personnelIds, amountEach);

    private IReadOnlyList<int> People(Actor actor) => personnelIds ?? Notes.PersonnelOf(actor);

    protected override string Title(Actor actor) => $"درخواست وام {amountEach:N0} برای {People(actor).Count} نفر در شرکت {Notes.CompanyOf(actor)}";

    protected override async Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
    {
        var company = Notes.CompanyOf(actor);
        var people = People(actor);
        var credit = (await api.Get($"{Facility}/Companies/{company}/Credit")).ShouldSucceed("اعتبار طرح‌ها باید خوانده شود").Data!;
        var plan = credit["plans"]!.AsArray()
            .FirstOrDefault(p => p!["remainingThisMonth"]!.GetValue<decimal>() >= amountEach * people.Count)
            ?? credit["plans"]!.AsArray().First();
        return await api.Post($"{Facility}/Companies/{company}/LoanRequests", new
        {
            planId = plan!["planId"]!.GetValue<int>(),
            baseDate = TransferDay.LatestOnOrBefore(DateOnly.FromDateTime(DateTime.Today), credit["banner"]?["allowedDayOfMonth"]?.GetValue<int>()).ToString("yyyy-MM-dd"),
            mode = 1,
            amount = amountEach,
            items = people.Select(id => new { personnelId = id }),
            description = "سناریوی E2E",
        });
    }

    protected override void Remember(Actor actor, ApiResponse response, DatabaseChanges changes)
        => actor.Remember(Notes.LoanRequestIds, changes.InsertedInto("facility.LoanRequests").Select(r => int.Parse(r.Key)).ToList());
}

/// <summary>
/// تاریخ مبنای وام: ثبت فقط در «روز مجاز انتقال اعتبار» (روز شمسیِ افتتاح حساب سپرده) پذیرفته می‌شود و تاریخ مبنا
/// تا یک ماه گذشته مجاز است (قاعدهٔ ۹)؛ پس آخرین روز با همان روزِ ماه شمسی تا امروز را برمی‌گرداند تا سناریو به تاریخ اجرا وابسته نباشد.
/// اگر روز مجاز معلوم نبود (بنر وضعیت دیگری داشت)، امروز تا رد واقعی سرویس دیده شود.
/// </summary>
public static class TransferDay
{
    private static readonly System.Globalization.PersianCalendar Jalali = new();

    public static DateOnly LatestOnOrBefore(DateOnly today, int? allowedDayOfMonth)
    {
        if (allowedDayOfMonth is not { } day)
            return today;
        var oneMonthBack = DateOnly.FromDateTime(Jalali.AddMonths(today.ToDateTime(TimeOnly.MinValue), -1));
        for (var date = today; date >= oneMonthBack; date = date.AddDays(-1))
            if (Jalali.GetDayOfMonth(date.ToDateTime(TimeOnly.MinValue)) == day)
                return date;
        return today;
    }
}

/// <summary>تأیید/رد گروهی در یک مرحله (مدیر، اعتبارات، دیجیتال).</summary>
public sealed class DecideOnLoans(ApprovalStage stage, IReadOnlyList<int> requestIds, bool approve) : TracedTask
{
    public static DecideOnLoans Approve(ApprovalStage stage, params int[] requestIds) => new(stage, requestIds, true);
    public static DecideOnLoans Reject(ApprovalStage stage, params int[] requestIds) => new(stage, requestIds, false);

    protected override string Title(Actor actor) => $"{stage.Title}: {(approve ? "تأیید" : "رد")} درخواست {string.Join("، ", requestIds)}";

    protected override async Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
    {
        int? reasonId = null;
        if (!approve)
            reasonId = (await api.Get($"{Facility}/BasicInfo/Reasons?type=2")).Items.FirstOrDefault()?["id"]?.GetValue<int>();
        var path = $"{Facility}/{stage.Path}/Decisions";
        if (!stage.Multipart)
            return await api.Post(path, new { requestIds, decision = approve ? 1 : 2, reasonId, description = "سناریوی E2E" });

        var form = new MultipartForm().Field("decision", approve ? 1 : 2).Field("reasonId", reasonId).Field("description", "سناریوی E2E")
            .File("attachment", "decision.pdf", SampleFiles.Pdf);
        foreach (var id in requestIds)
            form.Field("requestIds", id);
        return await api.PostForm(path, form);
    }
}

/// <summary>لغو درخواست یک نفر قبل از تأیید اعتبارات (US-D5).</summary>
public sealed class CancelLoanRequest(int requestId) : TracedTask
{
    public static CancelLoanRequest WithId(int requestId) => new(requestId);

    protected override string Title(Actor actor) => $"لغو درخواست وام {requestId}";

    protected override async Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
    {
        var reasonId = (await api.Get($"{Facility}/BasicInfo/Reasons?type=4")).Items.First()["id"]!.GetValue<int>();
        return await api.Post($"{Facility}/LoanRequests/{requestId}/Cancel", new { reasonId, description = "سناریوی E2E" });
    }
}

/// <summary>تعیین مرحلهٔ پس از تأیید (تشکیل پرونده در شعبه = 1).</summary>
public sealed class SetPostApprovalStage(int requestId, int stage) : TracedTask
{
    public static SetPostApprovalStage For(int requestId, int stage) => new(requestId, stage);

    protected override string Title(Actor actor) => $"مرحلهٔ پس از تأیید {stage} برای درخواست {requestId}";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Put($"{Facility}/CreditApprovals/{requestId}/PostApprovalStage", new { stage, reasonId = (int?)null, description = (string?)null });
}
