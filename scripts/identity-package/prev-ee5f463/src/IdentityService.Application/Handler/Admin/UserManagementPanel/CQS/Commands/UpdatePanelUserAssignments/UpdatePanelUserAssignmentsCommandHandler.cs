using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePanelUserAssignments;

/// <summary>
/// جایگزینی نقش‌های کاربر. همهٔ نقش‌ها یک دامنه دارند: شعبهٔ خود کاربر، یک شرکت، یا سراسری.
/// </summary>
public sealed class UpdatePanelUserAssignmentsCommandHandler(
    IPanelUserRepository users,
    AssignmentResolver assignmentResolver,
    LastAdminGuard lastAdminGuard,
    IPermissionProvider permissionProvider,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork)
    : IBaseHandler<UpdatePanelUserAssignmentsCommand, BaseMessageResponse<PanelUserDetailsDto>>
{
    public async Task<BaseMessageResponse<PanelUserDetailsDto>> Handle(UpdatePanelUserAssignmentsCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<PanelUserDetailsDto>();

        var beforePermissions = EffectivePermissions.Build(user);
        var currentRoleIds = user.PanelUserRoles.Select(r => r.RoleId).ToList();
        var resolved = await assignmentResolver.ResolveAsync(request.Assignments, user.BranchCode, actor.Permissions,
            currentRoleIds, beforePermissions.Scope, cancellationToken);
        if (resolved.Error is not null)
            return UserManagementResult.Forbidden<PanelUserDetailsDto>(resolved.Error);

        var heldBefore = LastAdminGuard.HoldsGlobally(user);
        var before = new { RoleIds = currentRoleIds.OrderBy(x => x), user.CompanyId };
        try
        {
            if (!user.ReplaceRoles(resolved.Roles, resolved.CompanyId))
                return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<PanelUserDetailsDto>(ex);
        }

        if (await lastAdminGuard.WouldRemoveLastAdminAsync(user.Id, heldBefore, LastAdminGuard.HoldsGlobally(user), cancellationToken))
            return UserManagementResult.Forbidden<PanelUserDetailsDto>(LastAdminGuard.Message);

        await audit.RecordAsync(SecurityAuditActions.UserRolesChanged, "PanelUser", user.Id.ToString(), before,
            new { RoleIds = resolved.Roles.Select(r => r.Id).OrderBy(x => x), user.CompanyId, Scope = resolved.Scope?.ToString() },
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        permissionProvider.Invalidate([user.Id]);
        return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);
    }
}
