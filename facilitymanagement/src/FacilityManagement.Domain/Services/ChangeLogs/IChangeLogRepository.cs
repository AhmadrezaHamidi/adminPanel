namespace FacilityManagement.Domain.Services.ChangeLogs;

/// <summary>گزارش تغییرات. پیاده‌سازی: Infrastructure/Repositories/ChangeLogs/ChangeLogRepository.</summary>
public interface IChangeLogRepository
{
    IQueryable<ChangeLogEntity> ChangeLogs { get; }

    void Add(ChangeLogEntity log);
}
