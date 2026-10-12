using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateRolePermissions;

/// <summary>
/// R4، R9 — جایگزینی کامل مجوزهای نقش (چک‌باکس‌ها).
/// همهٔ کاربران این نقش PermissionVersion جدید می‌گیرند و درخواست بعدی‌شان 401 می‌شود.
/// </summary>
public sealed class UpdateRolePermissionsCommandHandler(
    IPanelRoleRepository roles,
    IPermissionRepository permissions,
    IPanelUserRepository users,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<UpdateRolePermissionsCommand, BaseMessageResponse<RoleDetailsDto>>
{
    public async Task<BaseMessageResponse<RoleDetailsDto>> Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        var now = clock.GetUtcNow().UtcDateTime;

        var role = await roles.GetForUpdateAsync(request.Id, (int)request.Kind, cancellationToken);
        if (role is null)
            return UserManagementResult.NotFound<RoleDetailsDto>();

        if (!RowVersionGuard.Matches(role.RowVersion, request.RowVersion))
            return UserManagementResult.Conflict<RoleDetailsDto>(UserManagementResult.ConcurrencyMessage);

        var ids = request.PermissionIds.Distinct().ToList();
        var selected = await permissions.GetByIdsAsync(ids, cancellationToken);
        if (selected.Count != ids.Count)
            return UserManagementResult.Invalid<RoleDetailsDto>("بعضی از مجوزهای انتخاب‌شده وجود ندارند.");

        var beforeIds = role.RolePermissions.Select(rp => rp.PermissionId).OrderBy(x => x).ToList();

        // ضد ارتقا: فقط مجوزهایی که خودش دارد را می‌تواند اضافه کند
        var added = selected.Where(p => !beforeIds.Contains(p.Id)).ToList();
        var notOwned = added.FirstOrDefault(p => !actor.Permissions.HasAnywhere(p.Key));
        if (notOwned is not null)
            return UserManagementResult.Forbidden<RoleDetailsDto>($"شما مجوز «{notOwned.Title}» را ندارید و نمی‌توانید آن را به نقش بدهید.");

        // نقش سیستمی نباید مجوز «انتساب نقش» را از دست بدهد (وگرنه ممکن است هیچ ادمینی نماند)
        var guardPermissionRemoved = role.RolePermissions.Any(rp =>
            rp.Permission?.Key == LastAdminGuard.GuardKey && !ids.Contains(rp.PermissionId));
        if (role.IsSystem && guardPermissionRemoved)
            return UserManagementResult.Forbidden<RoleDetailsDto>(LastAdminGuard.Message);

        bool changed;
        try
        {
            changed = role.SetPermissions(selected, actor.Id, now);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<RoleDetailsDto>(ex);
        }

        if (changed)
        {
            // قبل از SaveChanges: اگر ذخیره شکست بخورد، فقط یک ورود دوباره هدر رفته، نه دسترسی قدیمی باقی‌مانده.
            var affected = await users.GetUserIdsByRoleAsync(role.Id, cancellationToken);
            await users.BumpPermissionVersionAsync(affected, now, cancellationToken);

            await audit.RecordAsync(SecurityAuditActions.RolePermissionsChanged, "Role", role.Id.ToString(),
                new { PermissionIds = beforeIds }, new { PermissionIds = ids.OrderBy(x => x).ToList() }, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return UserManagementResult.Ok((await read.GetRoleAsync(role.Id, request.Kind, cancellationToken))!);
    }
}
