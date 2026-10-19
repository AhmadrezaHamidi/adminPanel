using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.SetPanelUserActive;

// داخل namespace: CreateRoleCommand، GetRoleQuery و ... هم‌نامِ نوع‌های فایل‌های تیم (UserManagementPanel/*Handlers.cs) هستند
// و using بالای فایل بعد از namespaceهای دربرگیرنده بررسی می‌شود.
using IdentityService.Application.Contracts.UserManagement;

/// <summary>
/// فعال/غیرفعال کردن کاربر. کاربر غیرفعال‌شده فوراً از همهٔ نشست‌هایش خارج می‌شود.
/// خودِ کاربر و آخرین ادمین را نمی‌شود غیرفعال کرد.
/// </summary>
public sealed class SetPanelUserActiveCommandHandler(
    IPanelUserRepository users,
    LastAdminGuard lastAdminGuard,
    IPermissionProvider permissionProvider,
    IPanelSessionStore sessions,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork)
    : IBaseHandler<SetPanelUserActiveCommand, BaseMessageResponse<bool>>
{
    public async Task<BaseMessageResponse<bool>> Handle(SetPanelUserActiveCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        if (!request.IsActive && request.Id == actor.Id)
            return UserManagementResult.Forbidden<bool>("نمی‌توانید حساب خودتان را غیرفعال کنید.");

        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<bool>();
        if (user.IsActive == request.IsActive)
            return UserManagementResult.Ok(true);

        var uncovered = GrantGuard.FindUncoveredGrant(actor.Permissions, EffectivePermissions.Potential(user));
        if (uncovered is not null)
            return UserManagementResult.Forbidden<bool>($"این کاربر مجوز «{uncovered}» را دارد که شما ندارید؛ نمی‌توانید وضعیتش را تغییر دهید.");
        if (!request.IsActive &&
            await lastAdminGuard.WouldRemoveLastAdminAsync(user.Id, LastAdminGuard.HoldsGlobally(user), false, cancellationToken))
            return UserManagementResult.Forbidden<bool>(LastAdminGuard.Message);

        if (request.IsActive) user.Activate(); else user.Deactivate();
        await audit.RecordAsync(request.IsActive ? SecurityAuditActions.UserActivated : SecurityAuditActions.UserDeactivated,
            "PanelUser", user.Id.ToString(), new { IsActive = !request.IsActive }, new { request.IsActive }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        permissionProvider.Invalidate([user.Id]);
        if (!request.IsActive)
            sessions.RevokeAll(user.Id);
        return UserManagementResult.Ok(true);
    }
}
