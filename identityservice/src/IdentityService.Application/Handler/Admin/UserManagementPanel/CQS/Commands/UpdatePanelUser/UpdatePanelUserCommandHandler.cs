using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePanelUser;

/// <summary>R5 — ویرایش اطلاعات پایهٔ کاربر (نقش‌ها و رمز جدا).</summary>
public sealed class UpdatePanelUserCommandHandler(
    IPanelUserRepository users,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<UpdatePanelUserCommand, BaseMessageResponse<PanelUserDetailsDto>>
{
    public async Task<BaseMessageResponse<PanelUserDetailsDto>> Handle(UpdatePanelUserCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<PanelUserDetailsDto>();

        if (!RowVersionGuard.Matches(user.RowVersion, request.RowVersion))
            return UserManagementResult.Conflict<PanelUserDetailsDto>(UserManagementResult.ConcurrencyMessage);

        if (await users.UserCodeExistsAsync(request.UserCode, user.Id, cancellationToken))
            return UserManagementResult.Conflict<PanelUserDetailsDto>("این کد کاربری قبلاً ثبت شده است.");

        var before = new { user.FullName, user.UserCode, user.BranchCode, user.BranchName, user.Email };
        var actorId = currentUser.Value.Id;
        var now = clock.GetUtcNow().UtcDateTime;
        user.UpdateProfile(request.FullName, request.UserCode, request.Email, actorId, now);
        user.SetBranch(request.BranchCode, request.BranchName, actorId, now);

        await audit.RecordAsync(SecurityAuditActions.UserUpdated, "PanelUser", user.Id.ToString(), before,
            new { user.FullName, user.UserCode, user.BranchCode, user.BranchName, user.Email }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);
    }
}
