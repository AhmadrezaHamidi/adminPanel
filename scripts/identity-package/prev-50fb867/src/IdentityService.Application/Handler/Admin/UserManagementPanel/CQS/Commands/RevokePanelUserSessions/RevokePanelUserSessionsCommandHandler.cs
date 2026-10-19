using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.RevokePanelUserSessions;

/// <summary>R9 — خروج اجباری: با بالا بردن PermissionVersion، همهٔ نشست‌های فعلی کاربر در درخواست بعدی 401 می‌گیرند.</summary>
public sealed class RevokePanelUserSessionsCommandHandler(
    IPanelUserRepository users,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<RevokePanelUserSessionsCommand, BaseMessageResponse<bool>>
{
    public async Task<BaseMessageResponse<bool>> Handle(RevokePanelUserSessionsCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<bool>();

        user.InvalidateSessions(currentUser.Value.Id, clock.GetUtcNow().UtcDateTime);

        await audit.RecordAsync(SecurityAuditActions.UserSessionsRevoked, "PanelUser", user.Id.ToString(), null, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok(true);
    }
}
