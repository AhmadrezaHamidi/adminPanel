using Microsoft.EntityFrameworkCore;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.Roles;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;
using OmidBank.IdentityAdmin.Core.Domain.Roles;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Repositories.Common;

namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Repositories.Roles;

public class RolesQueryRepository(AppDbContext dbContext) : IRolesQueryRepository
{
    public Task<PagedResponse<RoleResponse>> SearchAsync(RoleListRequest request, CancellationToken ct = default)
    {
        var query = dbContext.Role.AsNoTracking().Where(m => m.Kind == (int)request.Kind);
        if (request.Term() is { } term)
            query = query.Where(m => m.PersianTitle.Contains(term) || m.Title.Contains(term));

        return query
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new RoleResponse
            {
                Id = m.BusinessId,
                Kind = (ERoleKind)m.Kind,
                PersianTitle = m.PersianTitle,
                Title = m.Title,
                Description = m.Description,
                Scope = (ERoleScope)m.Scope,
                Status = (ERoleStatus)m.Status,
                CreatedByUserId = m.CreatedByUserId,
                CreatedAt = m.CreatedAt,
                ModifiedAt = m.ModifiedAt
            })
            .ToPageAsync(request, ct);
    }

    public async Task<IReadOnlyList<string>> MemberUserNamesAsync(Guid roleId, CancellationToken ct = default) =>
        await dbContext.PanelUser.AsNoTracking()
            .Where(m => m.Roles.Any(r => r.RoleId == roleId))
            .OrderBy(m => m.UserName)
            .Select(m => m.UserName)
            .ToListAsync(ct);

    public async Task<RoleAccessMatrixResponse> AccessMatrixAsync(CancellationToken ct = default) => new()
    {
        Permissions = await dbContext.Permission.AsNoTracking()
            .OrderBy(m => m.Title)
            .Select(m => new MatrixPermissionModel { Id = m.BusinessId, Title = m.Title, Key = m.Key })
            .ToListAsync(ct),
        Roles = await dbContext.Role.AsNoTracking()
            .OrderBy(m => m.Kind).ThenBy(m => m.PersianTitle)
            .Select(m => new MatrixRoleModel
            {
                Id = m.BusinessId,
                Kind = (ERoleKind)m.Kind,
                PersianTitle = m.PersianTitle,
                PermissionIds = m.Permissions.Select(p => p.PermissionId).ToList()
            })
            .ToListAsync(ct)
    };
}
