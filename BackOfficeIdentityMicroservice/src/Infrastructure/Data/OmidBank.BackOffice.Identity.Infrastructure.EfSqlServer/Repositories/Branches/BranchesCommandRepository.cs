using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Branches;
using OmidBank.BackOffice.Identity.Core.Domain.Branches;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Branches.MappingProfile;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Branches;

public class BranchesCommandRepository(AppDbContext dbContext) : IBranchesCommandRepository
{
    public async Task<Branch?> RetrieveAsync(Guid businessId, CancellationToken ct = default)
    {
        var entity = await dbContext.Branch.FirstOrDefaultAsync(m => m.BusinessId == businessId, ct);
        return entity is null ? null : BranchEntityProfile.ToDomain(entity);
    }

    public async Task<Branch?> RetrieveByCodeAsync(string code, CancellationToken ct = default)
    {
        var entity = await dbContext.Branch.AsNoTracking().FirstOrDefaultAsync(m => m.Code == code, ct);
        return entity is null ? null : BranchEntityProfile.ToDomain(entity);
    }

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default) =>
        dbContext.Branch.AnyAsync(m => m.Code == code, ct);

    public async Task InsertAsync(Branch branch, CancellationToken ct = default) =>
        await dbContext.Branch.AddAsync(BranchEntityProfile.ToEntity(branch), ct);

    public async Task UpdateAsync(Branch branch, CancellationToken ct = default)
    {
        var entity = await dbContext.Branch.FirstOrDefaultAsync(m => m.BusinessId == branch.BusinessId, ct);
        if (entity is null)
            return;

        BranchEntityProfile.Apply(entity, branch);
    }

    public async Task<(IReadOnlyList<Branch> Items, int Total)> ListAsync(string? term, bool? isActive, int skip,
        int take, CancellationToken ct = default)
    {
        var query = dbContext.Branch.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var text = term.Trim();
            query = query.Where(m => m.Code.Contains(text) || m.Title.Contains(text));
        }
        if (isActive is { } active)
            query = query.Where(m => m.IsActive == active);

        var total = await query.CountAsync(ct);
        var entities = await query.OrderBy(m => m.Code).Skip(skip).Take(take).ToListAsync(ct);
        return (entities.Select(BranchEntityProfile.ToDomain).ToList(), total);
    }
}
