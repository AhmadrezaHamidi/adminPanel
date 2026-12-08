using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.AccessReviews.MappingProfile;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.AccessReviews;

public class AccessReviewsCommandRepository(AppDbContext dbContext) : IAccessReviewsCommandRepository
{
    public async Task<AccessReview?> RetrieveAsync(Guid businessId, CancellationToken ct = default)
    {
        var entity = await dbContext.AccessReview.FirstOrDefaultAsync(m => m.BusinessId == businessId, ct);
        return entity is null ? null : AccessReviewEntityProfile.ToDomain(entity);
    }

    public async Task InsertAsync(AccessReview review, CancellationToken ct = default) =>
        await dbContext.AccessReview.AddAsync(AccessReviewEntityProfile.ToEntity(review), ct);

    public async Task UpdateAsync(AccessReview review, CancellationToken ct = default)
    {
        var entity = await dbContext.AccessReview.FirstOrDefaultAsync(m => m.BusinessId == review.BusinessId, ct);
        if (entity is null)
            return;

        AccessReviewEntityProfile.Apply(entity, review);
    }

    public async Task<IReadOnlyList<AccessReview>> RetrieveOpenDueAsync(DateTime now, int take, CancellationToken ct = default)
    {
        var entities = await dbContext.AccessReview
            .Where(m => m.Status == (int)EAccessReviewStatus.Open && m.Deadline <= now)
            .OrderBy(m => m.Deadline)
            .Take(take)
            .ToListAsync(ct);
        return entities.Select(AccessReviewEntityProfile.ToDomain).ToList();
    }

    public async Task<IReadOnlyList<(Guid PanelUserId, Guid RoleId)>> RetrieveActiveMembershipsAsync(DateTime now,
        CancellationToken ct = default)
    {
        var rows = await (
                from user in dbContext.PanelUser.AsNoTracking()
                from membership in user.Roles
                where user.Status == (int)EPanelUserStatus.Active
                      && (membership.ValidUntil == null || membership.ValidUntil > now)
                select new { user.BusinessId, membership.RoleId })
            .ToListAsync(ct);
        return rows.Select(row => (row.BusinessId, row.RoleId)).ToList();
    }

    public async Task<(IReadOnlyList<AccessReview> Items, int Total)> ListAsync(EAccessReviewStatus? status, int skip, int take,
        CancellationToken ct = default)
    {
        var query = dbContext.AccessReview.AsNoTracking();
        if (status is not null)
            query = query.Where(m => m.Status == (int)status.Value);

        var total = await query.CountAsync(ct);
        var entities = await query.OrderByDescending(m => m.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (entities.Select(AccessReviewEntityProfile.ToDomain).ToList(), total);
    }
}
