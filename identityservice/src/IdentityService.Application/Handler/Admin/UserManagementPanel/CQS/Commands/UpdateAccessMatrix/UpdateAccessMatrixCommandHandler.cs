using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateAccessMatrix;

/// <summary>
/// R4 — دکمهٔ «ذخیرهٔ دسترسی نقش‌ها» در نمونهٔ پنل: چند نقش در یک درخواست و یک تراکنش.
/// اول همهٔ نقش‌ها اعتبارسنجی می‌شوند؛ اگر یکی خطا داشته باشد هیچ نقشی تغییر نمی‌کند.
/// </summary>
public sealed class UpdateAccessMatrixCommandHandler(
    RolePermissionsUpdater updater,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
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
            var validation = await updater.ValidateAsync(item.RoleId, request.Kind, item.PermissionIds, item.RowVersion, actor, cancellationToken);
            if (validation.Plan is null)
                return RolePermissionsResult.From<AccessMatrixDto>(validation);
            plans.Add(validation.Plan);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var applied = new List<RolePermissionsUpdater.Plan>();
        foreach (var plan in plans)
            if (await updater.ApplyAsync(plan, actor.Id, now, cancellationToken))
                applied.Add(plan);

        if (applied.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            // بعد از commit: اگر نسخه قبل از commit بالا برود، کش مجوز قدیمی زیر نسخهٔ جدید ساخته می‌شود.
            await updater.InvalidateSessionsAsync(applied, now);
        }

        return UserManagementResult.Ok(await read.GetAccessMatrixAsync(
            new GetAccessMatrixQuery { Kind = request.Kind }, cancellationToken));
    }
}
