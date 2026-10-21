using FacilityManagement.Domain.Services.ChangeLogs;

namespace FacilityManagement.Infrastructure.Repositories.ChangeLogs;

public sealed class ChangeLogRepository : IChangeLogRepository
{
    private readonly FacilityDBContext _db;

    public ChangeLogRepository(FacilityDBContext db)
    {
        _db = db;
    }

    public IQueryable<ChangeLogEntity> ChangeLogs => _db.ChangeLogs;

    public void Add(ChangeLogEntity log) => _db.ChangeLogs.Add(log);
}
