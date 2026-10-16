using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.ResetPanelUserPassword;

/// <summary>بازنشانی رمز توسط ادمین. همهٔ نشست‌های کاربر باطل می‌شود. رمز در لاگ ثبت نمی‌شود.</summary>
public sealed class ResetPanelUserPasswordCommandHandler(
    IPanelUserRepository users,
    IPasswordHasher passwordHasher,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<ResetPanelUserPasswordCommand, BaseMessageResponse<bool>>
{
    public async Task<BaseMessageResponse<bool>> Handle(ResetPanelUserPasswordCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        if (request.Id == actor.Id)
            return UserManagementResult.Forbidden<bool>("برای تغییر رمز خودتان از «تغییر رمز» استفاده کنید.");

        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<bool>();

        // ضد ارتقا: با Reset رمز، کنترل حساب هدف دست کاربر جاری می‌افتد؛
        // پس هدف نباید مجوزی داشته باشد که کاربر جاری در همان دامنه ندارد.
        var uncovered = GrantGuard.FindUncoveredGrant(actor.Permissions, EffectivePermissions.Build(user));
        if (uncovered is not null)
            return UserManagementResult.Forbidden<bool>($"این کاربر مجوز «{uncovered}» را دارد که شما ندارید؛ نمی‌توانید رمزش را بازنشانی کنید.");

        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword), actor.Id, clock.GetUtcNow().UtcDateTime);

        await audit.RecordAsync(SecurityAuditActions.UserPasswordReset, "PanelUser", user.Id.ToString(), null, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok(true);
    }
}
