using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.ChangeOwnPassword;

/// <summary>تغییر رمز توسط خود کاربر. بقیهٔ نشست‌ها بسته می‌شوند؛ نشست فعلی با نسخهٔ جدید باز می‌ماند.</summary>
public sealed class ChangeOwnPasswordCommandHandler(
    IPanelUserRepository users,
    IPasswordHasher passwordHasher,
    IPanelSessionStore sessions,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<ChangeOwnPasswordCommand, BaseMessageResponse<bool>>
{
    public async Task<BaseMessageResponse<bool>> Handle(ChangeOwnPasswordCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.Value.Id;

        var user = await users.GetForUpdateAsync(userId, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<bool>();

        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            return UserManagementResult.Invalid<bool>("رمز فعلی اشتباه است.");

        if (passwordHasher.Verify(request.NewPassword, user.PasswordHash))
            return UserManagementResult.Invalid<bool>("رمز جدید نباید با رمز فعلی یکی باشد.");

        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword), userId, clock.GetUtcNow().UtcDateTime);

        await audit.RecordAsync(SecurityAuditActions.UserPasswordChanged, "PanelUser", user.Id.ToString(), null, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // نشست فعلی را با نسخهٔ جدید دوباره ثبت کن تا کاربر از همین مرورگر خارج نشود.
        if (!string.IsNullOrEmpty(request.CurrentToken))
            sessions.Save(request.CurrentToken, user.Id, user.PermissionVersion);

        return UserManagementResult.Ok(true);
    }
}
