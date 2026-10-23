using FacilityService.Application.Handler.ChangeLogs.Shared;
using FacilityService.Application.Handler.Employees.Shared;
using FacilityService.Contracts.Persistence;
using FacilityService.Domain.Events.Employees;

namespace FacilityService.Application.Handler.ChangeLogs.EventHandlers;

/// <summary>گزارش تغییرات بخش پرسنل از روی رویداد.</summary>
public sealed class PersonnelIntroducedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<PersonnelIntroduced>
{
    public async Task HandleAsync(PersonnelIntroduced e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Personnel, e.By, e.At, "معرفی پرسنل", $"{e.FullName} ({company.Name})", company);
    }
}

public sealed class PersonnelEditedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<PersonnelEdited>
{
    public async Task HandleAsync(PersonnelEdited e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Personnel, e.By, e.At, e.Resubmitted ? "اصلاح و ارسال دوبارهٔ پرسنل" : "ویرایش پرسنل", e.FullName, company,
            e.Before, e.After);
    }
}

public sealed class PersonnelDecidedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<PersonnelDecided>
{
    public async Task HandleAsync(PersonnelDecided e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Personnel, e.By, e.At, e.Approved ? "تأیید پرسنل" : "رد پرسنل",
            e.FullName + (e.ReasonTitle != null ? $" — {e.ReasonTitle}" : ""), company);
    }
}

public sealed class PersonnelDeletedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<PersonnelDeleted>
{
    public async Task HandleAsync(PersonnelDeleted e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Personnel, e.By, e.At, "حذف پرسنل", $"{e.FullName} — {e.Description}", company,
            new { status = e.StatusBefore }, new { status = PersonnelStatus.Deleted },
            PersonnelHandlerBase.RestorePersonnelDelete, new PersonnelRestorePayload(e.PersonnelId, e.StatusBefore));
    }
}

public sealed class PersonnelImportCompletedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<PersonnelImportCompleted>
{
    public async Task HandleAsync(PersonnelImportCompleted e, CancellationToken ct)
    {
        var company = await CompanyAsync(e.CompanyId, ct);
        Add(ChangeLogCategory.Personnel, e.By, e.At, "بارگذاری گروهی پرسنل",
            $"{company.Name}: {PersianText.Number(e.Accepted)} نفر از {PersianText.Number(e.TotalRows)} ردیف", company);
    }
}
