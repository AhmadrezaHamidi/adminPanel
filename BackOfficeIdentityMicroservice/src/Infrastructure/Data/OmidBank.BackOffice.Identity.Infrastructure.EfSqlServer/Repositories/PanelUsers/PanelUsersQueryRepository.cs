using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Models;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Common;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.PanelUsers;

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
