using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePanelUser;

/// <summary>
/// ویرایش اطلاعات کاربر. اگر کاربر نقش شعبه دارد، تغییر کد شعبه یعنی تغییر دامنهٔ داده؛
/// پس ضد ارتقا برای دامنهٔ تازه هم بررسی می‌شود.
/// </summary>
public sealed class UpdatePanelUserCommandHandler(
    IPanelUserRepository users,
    IUserManagementReadRepository read,
    AccessChangeNotifier accessChanged,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork)
    : IBaseHandler<UpdatePanelUserCommand, BaseMessageResponse<PanelUserDetailsDto>>
{
    public async Task<BaseMessageResponse<PanelUserDetailsDto>> Handle(UpdatePanelUserCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<PanelUserDetailsDto>();
        if (await users.UserCodeExistsAsync(request.UserCode, user.Id, cancellationToken))
            return UserManagementResult.Conflict<PanelUserDetailsDto>("این کد کاربری قبلاً ثبت شده است.");

        var uncovered = GrantGuard.FindUncoveredGrant(actor.Permissions, EffectivePermissions.Potential(user));
        if (uncovered is not null)
            return UserManagementResult.Forbidden<PanelUserDetailsDto>($"این کاربر مجوز «{uncovered}» را دارد که شما ندارید؛ نمی‌توانید ویرایشش کنید.");

        var before = new { user.FullName, user.UserCode, user.BranchCode, user.BranchName, user.Email };
        try
        {
            user.UpdateProfile(request.FullName, request.UserCode, request.Email);
            user.SetBranch(request.BranchCode, request.BranchName);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<PanelUserDetailsDto>(ex);
        }

        var after = EffectivePermissions.Potential(user);
        if (after.Scope is not null && GrantGuard.FindUngrantable(actor.Permissions, after.Keys, after.Scope.Value) is { } denied)
            return UserManagementResult.Forbidden<PanelUserDetailsDto>($"شما مجوز «{denied}» را در دامنهٔ {after.Scope} ندارید.");

        await audit.RecordAsync(SecurityAuditActions.UserUpdated, "PanelUser", user.Id.ToString(), before,
            new { user.FullName, user.UserCode, user.BranchCode, user.BranchName, user.Email }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // تغییر شعبه دامنهٔ کاربر شعبه را عوض می‌کند ← خروج و ورود دوباره با دسترسی جدید
        if (before.BranchCode != user.BranchCode)
            accessChanged.Changed([user.Id]);
        return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);
    }
}
