using Microsoft.EntityFrameworkCore;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelUsers;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Core.Domain.Roles;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Repositories.Common;

namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Repositories.PanelUsers;

public class PanelUsersQueryRepository(AppDbContext dbContext) : IPanelUsersQueryRepository
{
    public Task<PagedResponse<PanelUserResponse>> SearchAsync(PanelUserListRequest request, CancellationToken ct = default)
    {
        var query = dbContext.PanelUser.AsNoTracking();
        if (request.Term() is { } term)
            query = query.Where(m => m.UserName.Contains(term) || (m.FullName != null && m.FullName.Contains(term))
                                     || m.NationalCode.Contains(term) || m.Mobile.Contains(term));
        if (request.IsActive is { } active)
            query = query.Where(m => m.Status == (int)(active ? EPanelUserStatus.Active : EPanelUserStatus.Inactive));

        return query
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new PanelUserResponse
            {
                Id = m.BusinessId,
                UserName = m.UserName,
                FullName = m.FullName,
                NationalCode = m.NationalCode,
                MobileNumber = m.Mobile,
                Email = m.Email,
                UserCode = m.UserCode,
                BranchCode = m.BranchCode,
                BranchName = m.BranchName,
                CompanyId = m.CompanyId,
                Status = (EPanelUserStatus)m.Status,
                MustChangePassword = m.MustChangePassword,
                LastLoginAt = m.LastLoginAt,
                Roles = dbContext.Role
                    .Where(r => m.Roles.Select(x => x.RoleId).Contains(r.BusinessId))
                    .Select(r => new PanelUserRoleModel
                    {
                        RoleId = r.BusinessId,
                        PersianTitle = r.PersianTitle,
                        Kind = (ERoleKind)r.Kind,
                        Scope = (ERoleScope)r.Scope
                    })
                    .ToList(),
                CreatedAt = m.CreatedAt,
                ModifiedAt = m.ModifiedAt
            })
            .ToPageAsync(request, ct);
    }
}
