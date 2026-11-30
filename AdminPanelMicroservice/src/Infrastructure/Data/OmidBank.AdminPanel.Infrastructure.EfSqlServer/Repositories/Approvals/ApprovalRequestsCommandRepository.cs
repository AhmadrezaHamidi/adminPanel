using Microsoft.EntityFrameworkCore;
using OmidBank.AdminPanel.Core.Contracts.DAL.Approvals;
using OmidBank.AdminPanel.Core.Domain.Approvals;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.Approvals.MappingProfile;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Repositories.Approvals;

public class ApprovalRequestsCommandRepository(AppDbContext dbContext) : IApprovalRequestsCommandRepository
{
    public async Task<ApprovalRequest?> RetrieveAsync(Guid businessId, CancellationToken ct = default)
    {
        var entity = await dbContext.ApprovalRequest.FirstOrDefaultAsync(m => m.BusinessId == businessId, ct);
        return entity is null ? null : ApprovalRequestEntityProfile.ToDomain(entity);
    }

    public async Task InsertAsync(ApprovalRequest request, CancellationToken ct = default) =>
        await dbContext.ApprovalRequest.AddAsync(ApprovalRequestEntityProfile.ToEntity(request), ct);

    public async Task UpdateAsync(ApprovalRequest request, CancellationToken ct = default)
    {
        var entity = await dbContext.ApprovalRequest.FirstOrDefaultAsync(m => m.BusinessId == request.BusinessId, ct);
        if (entity is null)
            return;

        ApprovalRequestEntityProfile.Apply(entity, request);
    }

    public async Task<IReadOnlyList<ApprovalRequest>> RetrievePendingDueAsync(DateTime now, int take, CancellationToken ct = default)
    {
        var entities = await dbContext.ApprovalRequest
            .Where(m => m.Status == (int)EApprovalStatus.Pending && m.ExpiresAt <= now)
            .OrderBy(m => m.ExpiresAt)
            .Take(take)
            .ToListAsync(ct);
        return entities.Select(ApprovalRequestEntityProfile.ToDomain).ToList();
    }

    public async Task<(IReadOnlyList<ApprovalRequest> Items, int Total)> ListAsync(EApprovalStatus? status, int skip, int take, CancellationToken ct = default)
    {
        var query = dbContext.ApprovalRequest.AsNoTracking();
        if (status is not null)
            query = query.Where(m => m.Status == (int)status.Value);

        var total = await query.CountAsync(ct);
        var entities = await query.OrderByDescending(m => m.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (entities.Select(ApprovalRequestEntityProfile.ToDomain).ToList(), total);
    }
}
