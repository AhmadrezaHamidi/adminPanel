using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePermission;

/// <summary>ویرایش نمایشی مجوز. فعال/غیرفعال کردن، نشست همهٔ دارندگان را باطل می‌کند (R9).</summary>
public sealed class UpdatePermissionCommandHandler(
    IPermissionRepository permissions,
    IPanelUserRepository users,
    IUserManagementReadRepository read,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<UpdatePermissionCommand, BaseMessageResponse<PermissionDetailsDto>>
{
    public async Task<BaseMessageResponse<PermissionDetailsDto>> Handle(UpdatePermissionCommand request, CancellationToken cancellationToken)
    {
        var permission = await permissions.GetForUpdateAsync(request.Id, cancellationToken);
        if (permission is null)
            return UserManagementResult.NotFound<PermissionDetailsDto>();

        var before = new { permission.Title, permission.Description, permission.SortOrder, permission.IsActive };

        permission.UpdateDisplay(request.Title.Trim(), request.Description, request.SortOrder);

        var activationChanged = permission.IsActive != request.IsActive;
        if (activationChanged)
        {
            if (request.IsActive) permission.Activate(); else permission.Deactivate();
        }

        await audit.RecordAsync(
            request.IsActive == before.IsActive ? SecurityAuditActions.PermissionUpdated : SecurityAuditActions.PermissionDeactivated,
            "Permission", permission.Id.ToString(), before,
            new { permission.Title, permission.Description, permission.SortOrder, permission.IsActive },
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // بعد از commit: اگر نسخه قبل از commit بالا برود، درخواست هم‌زمان مجوزهای قدیمی را زیر نسخهٔ جدید کش می‌کند.
        // CancellationToken.None: قطع اتصال کلاینت بعد از commit نباید ابطال نشست‌ها را حذف کند.
        if (activationChanged)
        {
            var affected = await users.GetUserIdsByPermissionAsync(permission.Id, CancellationToken.None);
            await users.BumpPermissionVersionAsync(affected, clock.GetUtcNow().UtcDateTime, CancellationToken.None);
        }

        return UserManagementResult.Ok((await read.GetPermissionAsync(permission.Id, cancellationToken))!);
    }
}
