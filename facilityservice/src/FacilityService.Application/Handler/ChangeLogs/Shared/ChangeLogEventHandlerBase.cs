using FacilityService.Contracts.Persistence;

namespace FacilityService.Application.Handler.ChangeLogs.Shared;

/// <summary>
/// پایهٔ Handlerهای رویدادِ گزارش تغییرات. ثبت در همان DbContext است، پس با تغییر اصلی اتمیک ذخیره می‌شود.
/// کاربر و زمان از خود رویداد می‌آید (همان مقدارهایی که Handler فرمان قبلاً به Log می‌داد).
/// </summary>
public abstract class ChangeLogEventHandlerBase(IFacilityPanelDbContext db)
{
    protected IFacilityPanelDbContext Db { get; } = db;

    protected async Task<Company> CompanyAsync(long id, CancellationToken ct) =>
        await Db.Companies.FindAsync([id], ct) ?? throw FacilityDomainException.NotFound("شرکت یافت نشد.");

    protected void Add(ChangeLogCategory category, Registrar by, DateTime at, string action, string details, Company? company,
        object? before = null, object? after = null, string? restoreKind = null, object? restorePayload = null) =>
        Db.ChangeLogs.Add(new ChangeLog(at, by, category, action, details, ChangeLogJson.ToJson(before), ChangeLogJson.ToJson(after),
            company, restoreKind, ChangeLogJson.ToJson(restorePayload)));
}
