using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.RevokePanelUserSessions;

/// <summary>خروج اجباری: همهٔ نشست‌های کاربر در درخواست بعدی‌اش رد می‌شوند.</summary>
public sealed class RevokePanelUserSessionsCommandHandler(
    IPanelUserRepository users,
    IPanelSessionStore sessions,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork)
    : IBaseHandler<RevokePanelUserSessionsCommand, BaseMessageResponse<bool>>
{
    public async Task<BaseMessageResponse<bool>> Handle(RevokePanelUserSessionsCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetWithPermissionsAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<bool>();

        sessions.RevokeAll(user.Id);
        await audit.RecordAsync(SecurityAuditActions.UserSessionsRevoked, "PanelUser", user.Id.ToString(), null, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return UserManagementResult.Ok(true);
    }
}
