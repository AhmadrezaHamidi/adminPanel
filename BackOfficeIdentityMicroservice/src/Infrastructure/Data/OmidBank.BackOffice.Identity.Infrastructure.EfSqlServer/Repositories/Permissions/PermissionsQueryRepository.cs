using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Common;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Permissions;

public class PermissionsQueryRepository(AppDbContext dbContext) : IPermissionsQueryRepository
{
    public Task<PagedResponse<PermissionResponse>> SearchAsync(PermissionListRequest request, CancellationToken ct = default)
    {
        var query = dbContext.Permission.AsNoTracking();
        if (request.Term() is { } term)
            query = query.Where(m => m.Title.Contains(term) || (m.Key != null && m.Key.Contains(term)));

        return query
            .OrderBy(m => m.Title)
            .Select(m => new PermissionResponse
            {
                Id = m.BusinessId,
                Key = m.Key,
                Title = m.Title,
                EnTitle = m.EnTitle,
                Url = m.Url,
                IconName = m.IconName,
                ParentId = m.ParentId,
                Description = m.Description,
                IsInternal = m.IsInternal,
                Status = (EPermissionStatus)m.Status,
                CreatedAt = m.CreatedAt,
                ModifiedAt = m.ModifiedAt
            })
            .ToPageAsync(request, ct);
    }

    public async Task<IReadOnlyList<RolePermissionKey>> ActiveKeysAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken ct = default)
    {
        if (roleIds.Count == 0)
            return [];

        return await (
                from role in dbContext.Role.AsNoTracking()
                from granted in role.Permissions
                join permission in dbContext.Permission.AsNoTracking() on granted.PermissionId equals permission.BusinessId
                where roleIds.Contains(role.BusinessId)
                      && permission.Status == (int)EPermissionStatus.Active
                      && permission.Key != null
                select new RolePermissionKey(role.BusinessId, permission.Key!))
            .ToListAsync(ct);
    }
}
