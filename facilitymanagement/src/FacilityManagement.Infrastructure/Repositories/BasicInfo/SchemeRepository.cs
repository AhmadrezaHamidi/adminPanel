using FacilityManagement.Domain.Services.BasicInfo;

namespace FacilityManagement.Infrastructure.Repositories.BasicInfo;

public sealed class SchemeRepository : ISchemeRepository
{
    private readonly FacilityDBContext _db;

    public SchemeRepository(FacilityDBContext db)
    {
        _db = db;
    }

    public IQueryable<SchemeEntity> Schemes => _db.Schemes;

    public IQueryable<SchemeSettingsEntity> Settings => _db.SchemeSettings;

    public IQueryable<SchemePlanEntity> Plans => _db.SchemePlans;

    public IQueryable<ReasonEntity> Reasons => _db.Reasons;

    public Task<SchemeSettingsEntity?> GetSettingsAsync(int schemeId, CancellationToken cancellationToken) =>
        _db.SchemeSettings.Include(s => s.Plans).FirstOrDefaultAsync(s => s.SchemeId == schemeId, cancellationToken);

    public void Add(SchemeEntity scheme) => _db.Schemes.Add(scheme);

    public void Add(SchemeSettingsEntity settings) => _db.SchemeSettings.Add(settings);

    public void Add(ReasonEntity reason) => _db.Reasons.Add(reason);
}
