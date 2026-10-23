using FacilityService.Application.Handler.ChangeLogs.Shared;
using FacilityService.Application.Handler.Companies.Shared;
using FacilityService.Contracts.Persistence;
using FacilityService.Domain.Events.Companies;

namespace FacilityService.Application.Handler.ChangeLogs.EventHandlers;

/// <summary>گزارش تغییرات بخش شرکت‌ها از روی رویداد؛ متن، دسته و JSON همان مقدارهای قبل از رویداد است.</summary>
public sealed class CompanyRegisteredChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<CompanyRegistered>
{
    public Task HandleAsync(CompanyRegistered e, CancellationToken ct)
    {
        Add(ChangeLogCategory.Company, e.By, e.At, "ثبت شرکت", $"ثبت شرکت جدید: {e.Company.Name}", e.Company);
        return Task.CompletedTask;
    }
}

public sealed class CompanyUpdatedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<CompanyUpdated>
{
    public async Task HandleAsync(CompanyUpdated e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Company, e.By, e.At, "ویرایش شرکت", company.Name, company, e.Before, e.After);
    }
}

public sealed class CompanyContractCancelledChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<CompanyContractCancelled>
{
    public async Task HandleAsync(CompanyContractCancelled e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Company, e.By, e.At, "لغو قرارداد", $"لغو قرارداد شرکت: {company.Name} — {e.ReasonTitle}", company,
            new { status = CompanyStatus.Active }, new { status = CompanyStatus.Cancelled });
    }
}

public sealed class CompanyDeletedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<CompanyDeleted>
{
    public async Task HandleAsync(CompanyDeleted e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Company, e.By, e.At, "حذف شرکت", $"{company.Name} — {e.Description}", company);
    }
}

public sealed class MonthlyBalancesSetChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<MonthlyBalancesSet>
{
    public async Task HandleAsync(MonthlyBalancesSet e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        var details = string.Join("، ", e.Changes.Select(c =>
            $"{PersianText.Digits(c.Month)}: {(c.Before is { } b ? PersianText.Number(b) : "—")} ← {(c.After is { } a ? PersianText.Number(a) : "—")}"));
        Add(ChangeLogCategory.Company, e.By, e.At, "ثبت میانگین موجودی", $"{company.Name}: {details}", company,
            e.Before, e.After, CompanyBalanceHandlerBase.RestoreBalances, new BalancesRestorePayload(e.CompanyId, e.Before));
    }
}

public sealed class BalanceDocumentsAttachedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<BalanceDocumentsAttached>
{
    public async Task HandleAsync(BalanceDocumentsAttached e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Company, e.By, e.At, "الصاق مستند", $"{company.Name}: {string.Join("، ", e.FileNames)}", company);
    }
}

public sealed class BalanceDocumentRemovedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<BalanceDocumentRemoved>
{
    public async Task HandleAsync(BalanceDocumentRemoved e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Company, e.By, e.At, "حذف مستند", $"{company.Name}: {e.FileName}", company);
    }
}
