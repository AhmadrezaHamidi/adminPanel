using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateRolePermissions;

/// <summary>جایگزینی مجوزهای یک نقش (چک‌باکس‌های همان نقش در ماتریس).</summary>
public sealed class UpdateRolePermissionsCommandHandler(
    RolePermissionsUpdater updater,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    IUnitOfWork unitOfWork)
    : IBaseHandler<UpdateRolePermissionsCommand, BaseMessageResponse<RoleDetailsDto>>
{
    public async Task<BaseMessageResponse<RoleDetailsDto>> Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        var validation = await updater.ValidateAsync(request.Id, request.Kind, request.PermissionIds, currentUser.Value, cancellationToken);
        if (validation.Plan is null)
            return RolePermissionsResult.From<RoleDetailsDto>(validation);

        if (await updater.ApplyAsync(validation.Plan, cancellationToken))
            await unitOfWork.SaveChangesAsync(cancellationToken);
        return UserManagementResult.Ok((await read.GetRoleAsync(request.Id, request.Kind, cancellationToken))!);
    }
}
