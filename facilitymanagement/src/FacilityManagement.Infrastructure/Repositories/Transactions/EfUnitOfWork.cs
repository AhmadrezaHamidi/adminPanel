using FacilityManagement.Contracts.Transaction;

namespace FacilityManagement.Infrastructure.Repositories.Transactions;

/// <summary>ذخیرهٔ یکجای تغییرات همهٔ Repositoryهای همین درخواست (همه روی یک FacilityDBContext Scoped).</summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly FacilityDBContext _db;

    public EfUnitOfWork(FacilityDBContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => _db.SaveChangesAsync(cancellationToken);
}
