using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.ApplicationService.MappingProfiles.Roles;
using OmidBank.IdentityAdmin.Core.ApplicationService.Services.Common;
using OmidBank.IdentityAdmin.Core.Contracts.DAL;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelSessions;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelUsers;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.Permissions;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.Roles;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;
using OmidBank.IdentityAdmin.Core.Domain.PanelSessions;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Core.Domain.Permissions;
using OmidBank.IdentityAdmin.Core.Domain.Roles;
using OmidBank.IdentityAdmin.Core.Domain.SecurityEvents;
using OmidBank.IdentityAdmin.Core.DomainService.PanelSessions;
using OmidBank.IdentityAdmin.Resource.Globals.Errors;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Services.Roles;

/// <summary>
/// Tabs «مدیریت مجوزها» and «مدیریت گروه‌ها». Membership belongs to <see cref="PanelUser"/>, so adding users in the
/// role form changes those users; all of it is saved in one <c>SaveChanges</c>. Whoever gains or loses access
/// through the change has the sessions ended.
/// </summary>
public class RoleService(
    IRolesCommandRepository roles,
    IRolesQueryRepository rolesQuery,
    IPermissionsCommandRepository permissions,
    IPanelUsersCommandRepository users,
    IPanelSessionsCommandRepository sessions,
    IPanelSessionPolicy sessionPolicy,
    ISecurityEventLog securityLog,
    IRequestContext requestContext,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRoleService
{
    public async Task<Result<RoleDetailResponse>> Create(CreateRoleRequest request, CancellationToken ct)
    {
        var now = Now();
        if (await roles.TitleExistsAsync(request.Kind, request.PersianTitle.Trim(), ct: ct))
            return TitleDuplicated(request.Kind);

        var granted = await LoadPermissionsAsync(request.PermissionIds, ct);
        if (granted is null)
            return PermissionNotFound();

        var members = await LoadUsersAsync(request.UserNames, ct);
        if (members is null)
            return UserNotFound();

        try
        {
            var role = Role.Register(request.Kind, request.PersianTitle, request.Title, request.Description,
                request.Scope, request.IsActive, requestContext.CurrentUserId, now);
            role.GrantPermissions(granted, now);
            await roles.InsertAsync(role, ct);

            foreach (var user in members)
            {
                user.Join(role, await CurrentRolesAsync(user, ct), now);
                await users.UpdateAsync(user, ct);
                await EndSessionsAsync(user, now, ct);
            }

            return await SaveAsync(role, request.Kind, ct);
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }
    }

    public async Task<Result<RoleDetailResponse>> Update(UpdateRoleRequest request, CancellationToken ct)
    {
        var role = await roles.RetrieveAsync(request.Id, ct);
        if (role is null)
            return NotFound();

        if (await roles.TitleExistsAsync(role.Kind, request.PersianTitle.Trim(), role.BusinessId, ct))
            return TitleDuplicated(role.Kind);

        var granted = await LoadPermissionsAsync(request.PermissionIds, ct);
        if (granted is null)
            return PermissionNotFound();

        var wanted = await LoadUsersAsync(request.UserNames, ct);
        if (wanted is null)
            return UserNotFound();

        var now = Now();
        try
        {
            var accessChanged = role.IsActive != request.IsActive
                                || !role.Permissions.Select(p => p.PermissionId).ToHashSet().SetEquals(granted.Select(p => p.BusinessId));

            role.Update(request.PersianTitle, request.Title, request.Description, now);
            role.GrantPermissions(granted, now);
            if (request.IsActive)
                role.Activate(now);
            else
                role.Deactivate(now);

            await roles.UpdateAsync(role, ct);

            var current = await users.RetrieveMembersAsync(role.BusinessId, ct);
            var wantedIds = wanted.Select(user => user.BusinessId).ToHashSet();
            foreach (var user in current.Where(user => !wantedIds.Contains(user.BusinessId)))
            {
                user.Leave(role.BusinessId, now);
                await users.UpdateAsync(user, ct);
                await EndSessionsAsync(user, now, ct);
            }

            var currentIds = current.Select(user => user.BusinessId).ToHashSet();
            foreach (var user in wanted)
            {
                if (currentIds.Contains(user.BusinessId))
                {
                    if (accessChanged)
                        await EndSessionsAsync(user, now, ct);

                    continue;
                }

                user.Join(role, await CurrentRolesAsync(user, ct), now);
                await users.UpdateAsync(user, ct);
                await EndSessionsAsync(user, now, ct);
            }

            return await SaveAsync(role, role.Kind, ct);
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }
    }

    public async Task<Result<RoleDetailResponse>> SetActive(Guid id, bool isActive, CancellationToken ct)
    {
        var role = await roles.RetrieveAsync(id, ct);
        if (role is null)
            return NotFound();
        if (role.IsActive == isActive)
            return await SuccessAsync(role, ct);

        var now = Now();
        if (isActive)
            role.Activate(now);
        else
            role.Deactivate(now);

        await roles.UpdateAsync(role, ct);
        foreach (var user in await users.RetrieveMembersAsync(role.BusinessId, ct))
            await EndSessionsAsync(user, now, ct);

        return await SaveAsync(role, role.Kind, ct);
    }

    public async Task<Result<RoleDetailResponse>> Get(Guid id, CancellationToken ct)
    {
        var role = await roles.RetrieveAsync(id, ct);
        return role is null ? NotFound() : await SuccessAsync(role, ct);
    }

    public async Task<Result<PagedResponse<RoleResponse>>> List(RoleListRequest request, CancellationToken ct) =>
        ServiceResults.Success(await rolesQuery.SearchAsync(request, ct));

    public async Task<Result<RoleAccessMatrixResponse>> AccessMatrix(CancellationToken ct) =>
        ServiceResults.Success(await rolesQuery.AccessMatrixAsync(ct));

    /// <summary><c>null</c> when an id does not exist.</summary>
    private async Task<IReadOnlyList<Permission>?> LoadPermissionsAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToList();
        var found = await permissions.RetrieveManyAsync(distinct, ct);
        return found.Count == distinct.Count ? found : null;
    }

    /// <summary><c>null</c> when a user name does not exist.</summary>
    private async Task<IReadOnlyList<PanelUser>?> LoadUsersAsync(IReadOnlyList<string> userNames, CancellationToken ct)
    {
        var distinct = userNames.Select(UserName.Normalize).Distinct().ToList();
        if (distinct.Count == 0)
            return [];

        var found = await users.RetrieveByUserNamesAsync(distinct, ct);
        return found.Count == distinct.Count ? found : null;
    }

    private async Task<IReadOnlyCollection<Role>> CurrentRolesAsync(PanelUser user, CancellationToken ct) =>
        await roles.RetrieveManyAsync(user.Roles.Select(membership => membership.RoleId).ToList(), ct);

    private async Task EndSessionsAsync(PanelUser user, DateTime now, CancellationToken ct)
    {
        var ended = sessionPolicy.EndAll(await sessions.RetrieveActiveAsync(user.BusinessId, now, ct),
            ESessionEndReason.AccessChanged, now);
        if (ended.Count == 0)
            return;

        await sessions.UpdateAsync(ended, ct);
        await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, user.BusinessId, user.UserName.Value,
            $"{ESessionEndReason.AccessChanged}: {ended.Count} session(s)", ct);
    }

    private async Task<Result<RoleDetailResponse>> SaveAsync(Role role, ERoleKind kind, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateRecordException)
        {
            return TitleDuplicated(kind);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResults.Conflict<RoleDetailResponse>();
        }

        return await SuccessAsync(role, ct);
    }

    private async Task<Result<RoleDetailResponse>> SuccessAsync(Role role, CancellationToken ct) =>
        ServiceResults.Success(RoleProfile.ToDetail(role, await rolesQuery.MemberUserNamesAsync(role.BusinessId, ct)));

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<RoleDetailResponse> NotFound() =>
        ServiceResults.NotFound<RoleDetailResponse>(IdentityAdminErrorCodes.RoleNotFound, IdentityAdminErrorMessages.RoleNotFound);

    private static Result<RoleDetailResponse> PermissionNotFound() =>
        ServiceResults.NotFound<RoleDetailResponse>(IdentityAdminErrorCodes.PermissionNotFound, IdentityAdminErrorMessages.PermissionNotFound);

    private static Result<RoleDetailResponse> UserNotFound() =>
        ServiceResults.NotFound<RoleDetailResponse>(IdentityAdminErrorCodes.PanelUserNotFound, IdentityAdminErrorMessages.PanelUserNotFound);

    /// <summary>«نام نقش تکراری است…» or the same message for a group.</summary>
    private static Result<RoleDetailResponse> TitleDuplicated(ERoleKind kind) =>
        ServiceResults.Duplicated<RoleDetailResponse>(IdentityAdminErrorCodes.RoleDuplicated,
            kind == ERoleKind.Group ? IdentityAdminErrorMessages.GroupTitleDuplicated : IdentityAdminErrorMessages.RoleTitleDuplicated);

    private static Result<RoleDetailResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<RoleDetailResponse>(exception, IdentityAdminErrorCodes.RoleRejected);
}
