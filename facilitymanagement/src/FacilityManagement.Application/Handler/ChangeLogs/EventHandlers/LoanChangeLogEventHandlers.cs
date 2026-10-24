using System.Text.Json;
using FacilityManagement.Contracts.Transaction;
using FacilityManagement.Domain.Events.Loans;
using FacilityManagement.Domain.Services.BasicInfo;
using FacilityManagement.Domain.Services.ChangeLogs;
using FacilityManagement.Domain.Services.Companies;
using FacilityManagement.Domain.Services.Employees;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.ChangeLogs.EventHandlers;

/// <summary>
/// گزارش تغییرات بخش وام از روی رویدادهای دامین (به‌جای فراخوانی دستی Log در Handlerها).
/// متن، دسته و JSON قبلی/جدید همان مقدارهای قبل است. ثبت از راه Repository روی همان DbContext است
/// ← با تغییر اصلی اتمیک ذخیره می‌شود.
/// </summary>
public abstract class LoanChangeLogEventHandlerBase
{
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly IChangeLogRepository _changeLogs;
    private readonly ICompanyRepository _companies;

    protected LoanChangeLogEventHandlerBase(IChangeLogRepository changeLogs, ICompanyRepository companies)
    {
        _changeLogs = changeLogs;
        _companies = companies;
    }

    protected Task<CompanyEntity> CompanyAsync(long id, CancellationToken ct) =>
        _companies.Companies.FirstAsync(c => c.Id == id, ct);

    protected async Task AddAsync(long companyId, Registrar by, DateTime at, string action, string details, CancellationToken ct,
        object? before = null, object? after = null)
    {
        var company = await CompanyAsync(companyId, ct);
        _changeLogs.Add(ChangeLogRules.Create(at, by, ChangeLogCategory.Loan, action, details,
            before == null ? null : JsonSerializer.Serialize(before, Json),
            after == null ? null : JsonSerializer.Serialize(after, Json), company));
    }
}

public sealed class LoanBatchSubmittedChangeLogHandler : LoanChangeLogEventHandlerBase, IDomainEventHandler<LoanBatchSubmitted>
{
    private readonly ISchemeRepository _schemes;

    public LoanBatchSubmittedChangeLogHandler(IChangeLogRepository changeLogs, ICompanyRepository companies, ISchemeRepository schemes)
        : base(changeLogs, companies)
    {
        _schemes = schemes;
    }

    public async Task HandleAsync(LoanBatchSubmitted e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        var plan = await _schemes.Plans.FirstOrDefaultAsync(p => p.Id == e.PlanId, ct);
        await AddAsync(e.CompanyId, e.By, e.At, "ثبت درخواست وام",
            $"{company.Name}: {PersianText.Number(e.Count)} نفر، {plan?.Title}، مجموع {PersianText.Rial(e.Total)}", ct,
            after: new { plan = e.PlanId, total = e.Total, people = e.Count });
    }
}

public sealed class LoanBatchMemberAddedChangeLogHandler : LoanChangeLogEventHandlerBase, IDomainEventHandler<LoanBatchMemberAdded>
{
    private readonly IPersonnelRepository _personnel;

    public LoanBatchMemberAddedChangeLogHandler(IChangeLogRepository changeLogs, ICompanyRepository companies, IPersonnelRepository personnel)
        : base(changeLogs, companies)
    {
        _personnel = personnel;
    }

    public async Task HandleAsync(LoanBatchMemberAdded e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        var person = await _personnel.Personnel.FirstOrDefaultAsync(p => p.Id == e.PersonnelId, ct);
        await AddAsync(e.CompanyId, e.By, e.At, "افزودن فرد به درخواست",
            $"{company.Name}: {person?.FullName} — {PersianText.Rial(e.Amount)}", ct);
    }
}

public sealed class LoanRequestStageDecidedChangeLogHandler : LoanChangeLogEventHandlerBase, IDomainEventHandler<LoanRequestStageDecided>
{
    public LoanRequestStageDecidedChangeLogHandler(IChangeLogRepository changeLogs, ICompanyRepository companies)
        : base(changeLogs, companies)
    {
    }

    public Task HandleAsync(LoanRequestStageDecided e, CancellationToken ct)
    {
        var stageTitle = e.Stage == ApprovalStage.Manager ? "مدیر شرکت" : "تأیید اعتبارات";
        return AddAsync(e.CompanyId, e.By, e.At, e.Approved ? "تأیید درخواست" : "رد درخواست",
            $"{stageTitle}: درخواست {PersianText.Number(e.RequestId)}" + (e.ReasonTitle != null ? $" — {e.ReasonTitle}" : ""), ct,
            new { status = e.From }, new { status = e.To });
    }
}

public sealed class LoanRequestCancelledChangeLogHandler : LoanChangeLogEventHandlerBase, IDomainEventHandler<LoanRequestCancelled>
{
    public LoanRequestCancelledChangeLogHandler(IChangeLogRepository changeLogs, ICompanyRepository companies)
        : base(changeLogs, companies)
    {
    }

    public Task HandleAsync(LoanRequestCancelled e, CancellationToken ct) =>
        AddAsync(e.CompanyId, e.By, e.At, "لغو درخواست وام", $"درخواست {PersianText.Number(e.RequestId)}: {e.ReasonTitle}", ct,
            new { status = e.From }, new { status = LoanRequestStatus.Cancelled });
}

public sealed class LoanRequestRemovedFromBatchChangeLogHandler : LoanChangeLogEventHandlerBase, IDomainEventHandler<LoanRequestRemovedFromBatch>
{
    public LoanRequestRemovedFromBatchChangeLogHandler(IChangeLogRepository changeLogs, ICompanyRepository companies)
        : base(changeLogs, companies)
    {
    }

    public async Task HandleAsync(LoanRequestRemovedFromBatch e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        await AddAsync(e.CompanyId, e.By, e.At, "حذف فرد از درخواست", $"{company.Name}: درخواست {PersianText.Number(e.RequestId)}", ct,
            new { status = e.From }, new { status = LoanRequestStatus.Cancelled });
    }
}

public sealed class LoanPostStageChangedChangeLogHandler : LoanChangeLogEventHandlerBase, IDomainEventHandler<LoanPostStageChanged>
{
    public LoanPostStageChangedChangeLogHandler(IChangeLogRepository changeLogs, ICompanyRepository companies)
        : base(changeLogs, companies)
    {
    }

    public Task HandleAsync(LoanPostStageChanged e, CancellationToken ct) =>
        AddAsync(e.CompanyId, e.By, e.At, "تغییر مرحلهٔ پس از تأیید", $"درخواست {PersianText.Number(e.RequestId)}", ct,
            new { stage = e.From }, new { stage = e.To });
}
