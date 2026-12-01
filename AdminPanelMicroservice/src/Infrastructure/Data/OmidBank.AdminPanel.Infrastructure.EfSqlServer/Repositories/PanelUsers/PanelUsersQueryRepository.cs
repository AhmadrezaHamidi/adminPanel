using Microsoft.EntityFrameworkCore;
using OmidBank.AdminPanel.Core.Contracts.DAL.PanelUsers;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Core.Domain.Roles;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Repositories.Common;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Repositories.PanelUsers;

public class PanelUsersQueryRepository(AppDbContext dbContext) : IPanelUsersQueryRepository
{
    public Task<PagedResponse<PanelUserResponse>> SearchAsync(PanelUserListRequest request, CancellationToken ct = default)
    {
        var query = dbContext.PanelUser.AsNoTracking();
        if (request.Term() is { } term)
            query = query.Where(m => m.UserName.Contains(term) || (m.FullName != null && m.FullName.Contains(term))
                                     || m.NationalCode.Contains(term) || m.Mobile.Contains(term));
        if (request.ApplicationId is { } applicationId)
            query = query.Where(m => m.ApplicationId == applicationId);
        if (request.IsActive is { } active)
            // «غیرفعال» در فیلتر یعنی هر وضعیتی جز Active (غیرفعال، تعلیق، قفل).
            query = active
                ? query.Where(m => m.Status == (int)EPanelUserStatus.Active)
                : query.Where(m => m.Status != (int)EPanelUserStatus.Active);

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
                ApplicationId = m.ApplicationId,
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
