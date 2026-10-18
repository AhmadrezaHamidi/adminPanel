using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateAccessMatrix;

/// <summary>
/// ذخیرهٔ گروهی ماتریس (US-A3): چند نقش با هم. اول همه اعتبارسنجی می‌شوند؛ یکی که رد شود هیچ‌کدام ثبت نمی‌شود.
/// </summary>
public sealed class UpdateAccessMatrixCommandHandler(
    RolePermissionsUpdater updater,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    IUnitOfWork unitOfWork)
    : IBaseHandler<UpdateAccessMatrixCommand, BaseMessageResponse<AccessMatrixDto>>
{
    public async Task<BaseMessageResponse<AccessMatrixDto>> Handle(UpdateAccessMatrixCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        if (request.Roles.Select(r => r.RoleId).Distinct().Count() != request.Roles.Count)
            return UserManagementResult.Invalid<AccessMatrixDto>("یک نقش دو بار در درخواست آمده است.");

        var plans = new List<RolePermissionsUpdater.Plan>();
        foreach (var item in request.Roles)
        {
            var validation = await updater.ValidateAsync(item.RoleId, request.Kind, item.PermissionIds, actor, cancellationToken);
            if (validation.Plan is null)
                return RolePermissionsResult.From<AccessMatrixDto>(validation);
            plans.Add(validation.Plan);
        }

        var changed = false;
        foreach (var plan in plans)
            changed |= await updater.ApplyAsync(plan, cancellationToken);
        if (changed)
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok(await read.GetAccessMatrixAsync(
            new GetAccessMatrixQuery { Kind = request.Kind }, cancellationToken));
    }
}
