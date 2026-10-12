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

/// <summary>R7، R9 — جایگزینی کامل نقش‌ها و دامنه‌های کاربر. کاربر فوراً خارج می‌شود.</summary>
public sealed class UpdatePanelUserAssignmentsCommandHandler(
    IPanelUserRepository users,
    AssignmentResolver assignmentResolver,
    LastAdminGuard lastAdminGuard,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<UpdatePanelUserAssignmentsCommand, BaseMessageResponse<PanelUserDetailsDto>>
{
    public async Task<BaseMessageResponse<PanelUserDetailsDto>> Handle(UpdatePanelUserAssignmentsCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        var now = clock.GetUtcNow().UtcDateTime;

        var user = await users.GetForUpdateAsync(request.Id, cancellationToken);
        if (user is null)
            return UserManagementResult.NotFound<PanelUserDetailsDto>();

        if (!RowVersionGuard.Matches(user.RowVersion, request.RowVersion))
            return UserManagementResult.Conflict<PanelUserDetailsDto>(UserManagementResult.ConcurrencyMessage);

        var current = user.PanelUserRoles.Select(r => (r.RoleId, r.Scope)).ToList();
        var resolved = await assignmentResolver.ResolveAsync(request.Assignments, actor.Permissions, current, cancellationToken);
        if (resolved.Error is not null)
            return UserManagementResult.Forbidden<PanelUserDetailsDto>(resolved.Error);

        var heldBefore = LastAdminGuard.HoldsGlobally(user);
        var before = current.Select(a => new { a.RoleId, Scope = a.Scope.ToString() }).ToList();

        try
        {
            user.ReplaceRoles(resolved.Assignments, actor.Id, now);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<PanelUserDetailsDto>(ex);
        }

        if (await lastAdminGuard.WouldRemoveLastAdminAsync(user.Id, heldBefore, LastAdminGuard.HoldsGlobally(user), cancellationToken))
            return UserManagementResult.Forbidden<PanelUserDetailsDto>(LastAdminGuard.Message);

        await audit.RecordAsync(SecurityAuditActions.UserRolesChanged, "PanelUser", user.Id.ToString(), before,
            resolved.Assignments.Select(a => new { RoleId = a.Role.Id, Scope = a.Scope.ToString() }).ToList(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);
    }
}
