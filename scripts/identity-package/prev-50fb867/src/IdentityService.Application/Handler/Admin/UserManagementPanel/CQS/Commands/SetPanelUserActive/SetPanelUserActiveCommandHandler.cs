using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.SetPanelUserActive;

/// <summary>
/// R11، R9 — فعال/غیرفعال کردن کاربر. غیرفعال‌سازی کاربر را فوراً خارج می‌کند.
/// کاربر خودش را غیرفعال نمی‌کند و آخرین ادمین غیرفعال نمی‌شود.
/// </summary>
public sealed class SetPanelUserActiveCommandHandler(
    IPanelUserRepository users,
    LastAdminGuard lastAdminGuard,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<SetPanelUserActiveCommand, BaseMessageResponse<bool>>
{
    public async Task<BaseMessageResponse<bool>> Handle(SetPanelUserActiveCommand request, CancellationToken cancellationToken)
    {
        var actorId = currentUser.Value.Id;
        var now = clock.GetUtcNow().UtcDateTime;

        if (!request.IsActive && request.Id == actorId)
            return UserManagementResult.Forbidden<bool>("نمی‌توانید حساب خودتان را غیرفعال کنید.");

        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<bool>();

        if (user.IsActive == request.IsActive)
            return UserManagementResult.Ok(true);

        if (!request.IsActive &&
            await lastAdminGuard.WouldRemoveLastAdminAsync(user.Id, LastAdminGuard.HoldsGlobally(user), false, cancellationToken))
            return UserManagementResult.Forbidden<bool>(LastAdminGuard.Message);

        if (request.IsActive) user.Activate(actorId, now); else user.Deactivate(actorId, now);

        await audit.RecordAsync(request.IsActive ? SecurityAuditActions.UserActivated : SecurityAuditActions.UserDeactivated,
            "PanelUser", user.Id.ToString(), new { IsActive = !request.IsActive }, new { request.IsActive }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok(true);
    }
}
