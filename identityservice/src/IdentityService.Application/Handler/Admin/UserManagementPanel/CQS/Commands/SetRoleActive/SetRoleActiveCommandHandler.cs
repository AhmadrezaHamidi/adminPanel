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

/// <summary>R4، R9 — فعال/غیرفعال کردن نقش. نقش سیستمی غیرفعال نمی‌شود. کاربران نقش خارج می‌شوند.</summary>
public sealed class SetRoleActiveCommandHandler(
    IPanelRoleRepository roles,
    IPanelUserRepository users,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<SetRoleActiveCommand, BaseMessageResponse<bool>>
{
    public async Task<BaseMessageResponse<bool>> Handle(SetRoleActiveCommand request, CancellationToken cancellationToken)
    {
        var actorId = currentUser.Value.Id;
        var now = clock.GetUtcNow().UtcDateTime;

        var role = await roles.GetForUpdateAsync(request.Id, (int)request.Kind, cancellationToken);
        if (role is null)
            return UserManagementResult.NotFound<bool>();

        if (role.IsActive == request.IsActive)
            return UserManagementResult.Ok(true);

        try
        {
            if (request.IsActive) role.Activate(actorId, now); else role.Deactivate(actorId, now);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<bool>(ex);
        }

        var affected = await users.GetUserIdsByRoleAsync(role.Id, cancellationToken);
        await users.BumpPermissionVersionAsync(affected, now, cancellationToken);

        await audit.RecordAsync(request.IsActive ? SecurityAuditActions.RoleActivated : SecurityAuditActions.RoleDeactivated,
            "Role", role.Id.ToString(), new { IsActive = !request.IsActive }, new { request.IsActive }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok(true);
    }
}
