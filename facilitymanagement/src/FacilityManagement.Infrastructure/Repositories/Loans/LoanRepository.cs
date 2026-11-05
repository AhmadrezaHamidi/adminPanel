using FacilityManagement.Domain.Services.Loans;

namespace FacilityManagement.Infrastructure.Repositories.Loans;

public sealed class LoanRepository : ILoanRepository
{
    private readonly FacilityDBContext _db;

    public LoanRepository(FacilityDBContext db)
    {
        _db = db;
    }

    public IQueryable<LoanRequestEntity> Requests => _db.LoanRequests;

    public IQueryable<LoanBatchEntity> Batches => _db.LoanBatches;

    public async Task<List<Allocation>> GetAllocationsAsync(long companyId, CancellationToken cancellationToken)
    {
        var released = LoanRequestRules.ReleasedStatuses;
        var rows = await (from l in _db.LoanRequests
                          join b in _db.LoanBatches on l.BatchId equals b.Id
                          where l.CompanyId == companyId && !released.Contains(l.Status)
                          select new { l.PlanId, l.Amount, b.BaseDate }).ToListAsync(cancellationToken);
        return rows.Select(x => new Allocation(x.PlanId, x.Amount, x.BaseDate)).ToList();
    }

    public async Task<List<(long PersonnelId, long Amount, DateOnly BaseDate)>> GetPersonnelAllocationsAsync(
        long companyId, IReadOnlyList<long> personnelIds, CancellationToken cancellationToken)
    {
        var ids = personnelIds.ToList();
        var released = LoanRequestRules.ReleasedStatuses;
        var rows = await (from l in _db.LoanRequests
                          join b in _db.LoanBatches on l.BatchId equals b.Id
                          where l.CompanyId == companyId && ids.Contains(l.PersonnelId) && !released.Contains(l.Status)
                          select new { l.PersonnelId, l.Amount, b.BaseDate }).ToListAsync(cancellationToken);
        return rows.Select(x => (x.PersonnelId, x.Amount, x.BaseDate)).ToList();
    }

    public void Add(LoanBatchEntity batch) => _db.LoanBatches.Add(batch);
}
