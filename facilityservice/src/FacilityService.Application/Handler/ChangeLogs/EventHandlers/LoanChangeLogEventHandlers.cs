using FacilityService.Application.Handler.ChangeLogs.Shared;
using FacilityService.Contracts.Persistence;
using FacilityService.Domain.Events.Loans;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.ChangeLogs.EventHandlers;

/// <summary>
/// گزارش تغییرات بخش وام از روی رویدادهای دامین (به‌جای فراخوانی دستی Log در Handlerها).
/// متن، دسته و JSON قبلی/جدید همان مقدارهای قبل است. ثبت در همان DbContext است ← با تغییر اصلی اتمیک ذخیره می‌شود.
/// </summary>
public abstract class LoanChangeLogEventHandlerBase(IFacilityPanelDbContext db)
{
    protected IFacilityPanelDbContext Db { get; } = db;

    protected async Task<Company> CompanyAsync(long id, CancellationToken ct) =>
        await Db.Companies.FindAsync([id], ct) ?? throw FacilityDomainException.NotFound("شرکت یافت نشد.");

    protected async Task AddAsync(long companyId, Registrar by, DateTime at, string action, string details, CancellationToken ct,
        object? before = null, object? after = null)
    {
        var company = await CompanyAsync(companyId, ct);
        Db.ChangeLogs.Add(new ChangeLog(at, by, ChangeLogCategory.Loan, action, details,
            ChangeLogJson.ToJson(before), ChangeLogJson.ToJson(after), company));
    }
}

public sealed class LoanBatchSubmittedChangeLogHandler(IFacilityPanelDbContext db)
    : LoanChangeLogEventHandlerBase(db), IDomainEventHandler<LoanBatchSubmitted>
{
    public async Task HandleAsync(LoanBatchSubmitted e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        var plan = await Db.SchemePlans.FindAsync([e.PlanId], ct);
        await AddAsync(e.CompanyId, e.By, e.At, "ثبت درخواست وام",
            $"{company.Name}: {PersianText.Number(e.Count)} نفر، {plan?.Title}، مجموع {PersianText.Rial(e.Total)}", ct,
            after: new { plan = e.PlanId, total = e.Total, people = e.Count });
    }
}

public sealed class LoanBatchMemberAddedChangeLogHandler(IFacilityPanelDbContext db)
    : LoanChangeLogEventHandlerBase(db), IDomainEventHandler<LoanBatchMemberAdded>
{
    public async Task HandleAsync(LoanBatchMemberAdded e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        var person = await Db.Personnel.FindAsync([e.PersonnelId], ct);
        await AddAsync(e.CompanyId, e.By, e.At, "افزودن فرد به درخواست",
            $"{company.Name}: {person?.FullName} — {PersianText.Rial(e.Amount)}", ct);
    }
}

public sealed class LoanRequestStageDecidedChangeLogHandler(IFacilityPanelDbContext db)
    : LoanChangeLogEventHandlerBase(db), IDomainEventHandler<LoanRequestStageDecided>
{
    public Task HandleAsync(LoanRequestStageDecided e, CancellationToken ct)
    {
        var stageTitle = e.Stage switch { ApprovalStage.Manager => "مدیر شرکت", ApprovalStage.Credit => "تأیید اعتبارات", _ => "شعبهٔ دیجیتال" };
        return AddAsync(e.CompanyId, e.By, e.At, e.Approved ? "تأیید درخواست" : "رد درخواست",
            $"{stageTitle}: درخواست {PersianText.Number(e.RequestId)}" + (e.ReasonTitle != null ? $" — {e.ReasonTitle}" : ""), ct,
            new { status = e.From }, new { status = e.To });
    }
}

public sealed class LoanRequestCancelledChangeLogHandler(IFacilityPanelDbContext db)
    : LoanChangeLogEventHandlerBase(db), IDomainEventHandler<LoanRequestCancelled>
{
    public Task HandleAsync(LoanRequestCancelled e, CancellationToken ct) =>
        AddAsync(e.CompanyId, e.By, e.At, "لغو درخواست وام", $"درخواست {PersianText.Number(e.RequestId)}: {e.ReasonTitle}", ct,
            new { status = e.From }, new { status = LoanRequestStatus.Cancelled });
}

public sealed class LoanRequestRemovedFromBatchChangeLogHandler(IFacilityPanelDbContext db)
    : LoanChangeLogEventHandlerBase(db), IDomainEventHandler<LoanRequestRemovedFromBatch>
{
    public async Task HandleAsync(LoanRequestRemovedFromBatch e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        await AddAsync(e.CompanyId, e.By, e.At, "حذف فرد از درخواست", $"{company.Name}: درخواست {PersianText.Number(e.RequestId)}", ct,
            new { status = LoanRequestStatus.PendingManager }, new { status = LoanRequestStatus.Cancelled });
    }
}

public sealed class LoanPostStageChangedChangeLogHandler(IFacilityPanelDbContext db)
    : LoanChangeLogEventHandlerBase(db), IDomainEventHandler<LoanPostStageChanged>
{
    public Task HandleAsync(LoanPostStageChanged e, CancellationToken ct) =>
        AddAsync(e.CompanyId, e.By, e.At, "تغییر مرحلهٔ پس از تأیید", $"درخواست {PersianText.Number(e.RequestId)}", ct,
            new { stage = e.From }, new { stage = e.To });
}
