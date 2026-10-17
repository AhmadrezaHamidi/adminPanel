using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateRolePermissions;

/// <summary>
/// R4، R9 — جایگزینی کامل مجوزهای نقش (چک‌باکس‌ها).
/// همهٔ کاربران این نقش PermissionVersion جدید می‌گیرند و درخواست بعدی‌شان 401 می‌شود.
/// </summary>
public sealed class UpdateRolePermissionsCommandHandler(
    RolePermissionsUpdater updater,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<UpdateRolePermissionsCommand, BaseMessageResponse<RoleDetailsDto>>
{
    public async Task<BaseMessageResponse<RoleDetailsDto>> Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;

        var validation = await updater.ValidateAsync(request.Id, request.Kind, request.PermissionIds, request.RowVersion, actor, cancellationToken);
        if (validation.Plan is null)
            return RolePermissionsResult.From<RoleDetailsDto>(validation);

        // قبل از SaveChanges نسخه‌ها بالا می‌رود: اگر ذخیره شکست بخورد، فقط یک ورود دوباره هدر رفته، نه دسترسی قدیمی باقی‌مانده.
        if (await updater.ApplyAsync(validation.Plan, actor.Id, clock.GetUtcNow().UtcDateTime, cancellationToken))
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok((await read.GetRoleAsync(request.Id, request.Kind, cancellationToken))!);
    }
}
