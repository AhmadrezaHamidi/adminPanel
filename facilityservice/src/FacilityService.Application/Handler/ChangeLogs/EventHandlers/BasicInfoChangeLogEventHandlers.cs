using FacilityService.Application.Handler.ChangeLogs.Shared;
using FacilityService.Contracts.Persistence;
using FacilityService.Domain.Events.BasicInfo;

namespace FacilityService.Application.Handler.ChangeLogs.EventHandlers;

/// <summary>گزارش تغییرات اطلاعات پایه از روی رویداد (دستهٔ «شرکت»، بدون شرکت مشخص).</summary>
public sealed class SchemeSettingsChangedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<SchemeSettingsChanged>
{
    public async Task HandleAsync(SchemeSettingsChanged e, CancellationToken ct)
    {
        var scheme = await Db.Schemes.FindAsync([e.SchemeId], ct);
        Add(ChangeLogCategory.Company, e.By, e.At, "ویرایش اطلاعات پایه", $"تنظیمات طرح {scheme?.Title}", null, e.Before, e.After);
    }
}

public sealed class ReasonCreatedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<ReasonCreated>
{
    public Task HandleAsync(ReasonCreated e, CancellationToken ct)
    {
        Add(ChangeLogCategory.Company, e.By, e.At, "افزودن به فهرست اطلاعات پایه", e.Title, null);
        return Task.CompletedTask;
    }
}

public sealed class ReasonUpdatedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<ReasonUpdated>
{
    public Task HandleAsync(ReasonUpdated e, CancellationToken ct)
    {
        Add(ChangeLogCategory.Company, e.By, e.At, "ویرایش فهرست اطلاعات پایه", e.Title, null,
            new { title = e.TitleBefore }, new { title = e.Title, e.IsActive });
        return Task.CompletedTask;
    }
}

public sealed class ReasonDeactivatedChangeLogHandler(IFacilityPanelDbContext db)
    : ChangeLogEventHandlerBase(db), IDomainEventHandler<ReasonDeactivated>
{
    public Task HandleAsync(ReasonDeactivated e, CancellationToken ct)
    {
        Add(ChangeLogCategory.Company, e.By, e.At, "حذف از فهرست اطلاعات پایه", e.Title, null);
        return Task.CompletedTask;
    }
}
