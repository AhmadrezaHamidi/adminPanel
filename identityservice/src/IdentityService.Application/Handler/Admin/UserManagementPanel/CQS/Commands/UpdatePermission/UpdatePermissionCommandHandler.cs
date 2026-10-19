using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePermission;

/// <summary>ویرایش نمایشی یک ردیف کاتالوگ (عنوان، توضیح، فعال‌بودن). کلید قابل تغییر نیست.</summary>
public sealed class UpdatePermissionCommandHandler(
    IPermissionRepository permissions,
    IPanelUserRepository users,
    AccessChangeNotifier accessChanged,
    IUserManagementReadRepository read,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork)
    : IBaseHandler<UpdatePermissionCommand, BaseMessageResponse<PermissionDetailsDto>>
{
    public async Task<BaseMessageResponse<PermissionDetailsDto>> Handle(UpdatePermissionCommand request, CancellationToken cancellationToken)
    {
        var menu = await permissions.GetForUpdateAsync(request.Id, cancellationToken);
        if (menu is null)
            return UserManagementResult.NotFound<PermissionDetailsDto>();

        if (!request.IsActive && menu.PermissionKey is not null && LastAdminGuard.CatalogProtectedKeys.Contains(menu.PermissionKey))
            return UserManagementResult.Forbidden<PermissionDetailsDto>(LastAdminGuard.CatalogMessage);

        var before = new { menu.Title, menu.Description, menu.IsActive };
        menu.UpdateDisplay(request.Title, request.Description, request.IsActive);

        await audit.RecordAsync(
            request.IsActive == before.IsActive ? SecurityAuditActions.PermissionUpdated : SecurityAuditActions.PermissionDeactivated,
            "Permission", menu.Id.ToString(), before, new { menu.Title, menu.Description, menu.IsActive }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (request.IsActive != before.IsActive)
            accessChanged.Changed(await users.GetUserIdsByMenuAsync(menu.Id, cancellationToken));
        return UserManagementResult.Ok((await read.GetPermissionAsync(menu.Id, cancellationToken))!);
    }
}
