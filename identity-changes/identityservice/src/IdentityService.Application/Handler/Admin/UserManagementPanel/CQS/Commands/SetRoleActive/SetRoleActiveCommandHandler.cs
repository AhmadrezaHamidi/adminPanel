using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.SetRoleActive;

/// <summary>فعال/غیرفعال کردن نقش یا گروه. نقش سیستمی غیرفعال نمی‌شود.</summary>
public sealed class SetRoleActiveCommandHandler(
    IPanelRoleRepository roles,
    IPanelUserRepository users,
    LastAdminGuard lastAdminGuard,
    AccessChangeNotifier accessChanged,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork)
    : IBaseHandler<SetRoleActiveCommand, BaseMessageResponse<bool>>
{
    public async Task<BaseMessageResponse<bool>> Handle(SetRoleActiveCommand request, CancellationToken cancellationToken)
    {
        var role = await roles.GetForUpdateAsync(request.Id, (int)request.Kind, cancellationToken);
        if (role is null)
            return UserManagementResult.NotFound<bool>();
        if (role.IsActive == request.IsActive)
            return UserManagementResult.Ok(true);

        if (!request.IsActive && await lastAdminGuard.WouldRemoveLastAdminViaRoleAsync(role.Id, cancellationToken))
            return UserManagementResult.Forbidden<bool>(LastAdminGuard.Message);

        try
        {
            if (request.IsActive) role.Activate(); else role.Deactivate();
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<bool>(ex);
        }

        await audit.RecordAsync(request.IsActive ? SecurityAuditActions.RoleActivated : SecurityAuditActions.RoleDeactivated,
            "Role", role.Id.ToString(), new { IsActive = !request.IsActive }, new { request.IsActive }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        accessChanged.Changed(await users.GetUserIdsByRoleAsync(role.Id, cancellationToken));
        return UserManagementResult.Ok(true);
    }
}
