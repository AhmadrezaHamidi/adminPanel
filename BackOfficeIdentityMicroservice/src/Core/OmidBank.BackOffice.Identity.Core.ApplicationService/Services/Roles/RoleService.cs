using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.MappingProfiles.Roles;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Roles;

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
    IPanelSessionRevoker sessionRevoker,
    ISecurityEventLog securityLog,
    IRequestContext requestContext,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    SegregationOfDutiesPolicy<Guid> sod,
    AccessAuthority authority) : IRoleService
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
            if (await EnsureMayGrantAsync(granted, null, now, ct) is { } denied)
                return denied;

            // Domain fix 3 lets nobody join an inactive role, but this form may create an inactive role with its
            // members: they join while it is active, and it is switched off afterwards.
            var role = Role.Register(request.Kind, request.PersianTitle, request.Title, request.Description,
                request.Scope, true, requestContext.CurrentUserId, now);
            role.GrantPermissions(granted, now);

            foreach (var user in members)
            {
                user.Join(role, await CurrentRolesAsync(user, ct), now, request.MembersValidUntil);
                sod.EnsureAllowed(user.ActiveRoleIdsAt(now));
                await users.UpdateAsync(user, ct);
                await sessionRevoker.EndAllAsync(user, ESessionEndReason.AccessChanged, now, ct);
            }

            if (!request.IsActive)
                role.Deactivate(now);

            await roles.InsertAsync(role, ct);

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
            if (await EnsureMayGrantAsync(granted, role, now, ct) is { } denied)
                return denied;

            var accessChanged = role.IsActive != request.IsActive
                                || !role.Permissions.Select(p => p.PermissionId).ToHashSet().SetEquals(granted.Select(p => p.BusinessId));

            role.Update(request.PersianTitle, request.Title, request.Description, now);
            role.GrantPermissions(granted, now);

            // Domain fix 3: new members join while the role is active; switching it off comes after them.
            role.Activate(now);

            var current = await users.RetrieveMembersAsync(role.BusinessId, ct);
            var wantedIds = wanted.Select(user => user.BusinessId).ToHashSet();
            foreach (var user in current.Where(user => !wantedIds.Contains(user.BusinessId)))
            {
                user.Leave(role.BusinessId, now);
                await users.UpdateAsync(user, ct);
                await sessionRevoker.EndAllAsync(user, ESessionEndReason.AccessChanged, now, ct);
            }

            var currentIds = current.Select(user => user.BusinessId).ToHashSet();
            foreach (var user in wanted)
            {
                if (currentIds.Contains(user.BusinessId))
                {
                    if (accessChanged)
                        await sessionRevoker.EndAllAsync(user, ESessionEndReason.AccessChanged, now, ct);

                    continue;
                }

                user.Join(role, await CurrentRolesAsync(user, ct), now, request.MembersValidUntil);
                sod.EnsureAllowed(user.ActiveRoleIdsAt(now));
                await users.UpdateAsync(user, ct);
                await sessionRevoker.EndAllAsync(user, ESessionEndReason.AccessChanged, now, ct);
            }

            if (!request.IsActive)
                role.Deactivate(now);

            await roles.UpdateAsync(role, ct);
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
        var now = Now();
        try
        {
            if (await EnsureMayGrantAsync([], role, now, ct) is { } denied)
                return denied;
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        if (!(isActive ? role.Activate(now) : role.Deactivate(now)))
            return await SuccessAsync(role, ct);

        await roles.UpdateAsync(role, ct);
        foreach (var user in await users.RetrieveMembersAsync(role.BusinessId, ct))
            await sessionRevoker.EndAllAsync(user, ESessionEndReason.AccessChanged, now, ct);

        return await SaveAsync(role, role.Kind, ct);
    }

    /// <summary>
    /// QA F-01: a role (as it is and as it will be) may only hold admin.* keys the signed-in admin holds, so nobody with
    /// roles.write builds or changes a role above their own access (such as the superadmin role).
    /// </summary>
    private async Task<Result<RoleDetailResponse>?> EnsureMayGrantAsync(IReadOnlyCollection<Permission> granted, Role? current,
        DateTime now, CancellationToken ct)
    {
        if (await authority.ActorAsync(now, ct) is not { } actor)
            return ServiceResults.Unauthorized<RoleDetailResponse>();

        AccessAuthorityPolicy.EnsureMayGrant(actor.Keys, granted.Select(permission => permission.Key)
            .Concat(current is null ? [] : await authority.KeysOfRolesAsync([current], ct)));
        return null;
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

    /// <summary>The roles the user has now; an expired membership needs no scope check.</summary>
    private async Task<IReadOnlyCollection<Role>> CurrentRolesAsync(PanelUser user, CancellationToken ct) =>
        await roles.RetrieveManyAsync(user.ActiveRoleIdsAt(Now()).ToList(), ct);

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
        ServiceResults.NotFound<RoleDetailResponse>(BackOfficeIdentityErrorCodes.RoleNotFound, BackOfficeIdentityErrorMessages.RoleNotFound);

    private static Result<RoleDetailResponse> PermissionNotFound() =>
        ServiceResults.NotFound<RoleDetailResponse>(BackOfficeIdentityErrorCodes.PermissionNotFound, BackOfficeIdentityErrorMessages.PermissionNotFound);

    private static Result<RoleDetailResponse> UserNotFound() =>
        ServiceResults.NotFound<RoleDetailResponse>(BackOfficeIdentityErrorCodes.PanelUserNotFound, BackOfficeIdentityErrorMessages.PanelUserNotFound);

    /// <summary>«نام نقش تکراری است…» or the same message for a group.</summary>
    private static Result<RoleDetailResponse> TitleDuplicated(ERoleKind kind) =>
        ServiceResults.Duplicated<RoleDetailResponse>(BackOfficeIdentityErrorCodes.RoleDuplicated,
            kind == ERoleKind.Group ? BackOfficeIdentityErrorMessages.GroupTitleDuplicated : BackOfficeIdentityErrorMessages.RoleTitleDuplicated);

    private static Result<RoleDetailResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<RoleDetailResponse>(exception, BackOfficeIdentityErrorCodes.RoleRejected);
}
