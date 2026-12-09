using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.MappingProfiles.PanelUsers;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Applications;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Branches;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Enums;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelUsers;

/// <summary>Tab «مدیریت کاربران»: define, edit, roles, activate, reset password, force logout.</summary>
public class PanelUserService(
    IPanelUsersCommandRepository users,
    IPanelUsersQueryRepository usersQuery,
    IRolesCommandRepository roles,
    IPanelSessionRevoker sessionRevoker,
    IIdentityVerifier identityVerifier,
    IPasswordHasher hasher,
    ISmsSender sms,
    ISecurityEventLog securityLog,
    IOptions<PanelUserOptions> options,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    SegregationOfDutiesPolicy<Guid> sod,
    IApplicationsCommandRepository applications,
    IBranchesCommandRepository branches,
    AccessAuthority authority,
    IUserNotifier notifier) : IPanelUserService
{
    public async Task<Result<PanelUserResponse>> Create(CreatePanelUserRequest request, CancellationToken ct)
    {
        var now = Now();
        try
        {
            var userName = UserName.Of(request.UserName);
            var nationalCode = NationalCode.Of(request.NationalCode);
            var mobile = Msisdn.Of(request.MobileNumber);
            var generated = string.IsNullOrWhiteSpace(request.Password);
            var password = generated ? TemporaryPassword.Generate() : PlainPassword.Of(request.Password);

            var duplicate = await FindDuplicateAsync(userName, nationalCode, mobile, null, ct);
            if (duplicate is not null)
                return duplicate;

            var shahkar = await MatchIdentityAsync(mobile, nationalCode, ct);
            if (shahkar is not null)
                return shahkar;

            var assigned = await roles.RetrieveManyAsync(request.RoleIds.Distinct().ToList(), ct);
            if (assigned.Count != request.RoleIds.Distinct().Count())
                return RoleNotFound();

            // QA F-01: nobody creates a user with more access than they hold (e.g. a superadmin).
            if (await authority.ActorAsync(now, ct) is not { } actor)
                return ServiceResults.Unauthorized<PanelUserResponse>();
            AccessAuthorityPolicy.EnsureMayGrant(actor.Keys, await authority.KeysOfRolesAsync(assigned, ct));

            var (branchName, branchMissing) = await ResolveBranchNameAsync(request.BranchCode, null, request.BranchName, ct);
            if (branchMissing is not null)
                return branchMissing;

            var details = PanelUserProfile.ToDetails(
                request.FullName, request.Email, request.UserCode, request.BranchCode, branchName);
            var user = PanelUser.Register(userName, nationalCode, mobile, details, password, hasher, now,
                options.Value.TemporaryPasswordLifetime);
            user.AssignRoles(assigned, request.CompanyId, now);
            sod.EnsureAllowed(user.ActiveRoleIdsAt(now));
            if (await AssignApplicationAsync(user, request.ApplicationId, now, ct) is { } missing)
                return missing;

            await users.InsertAsync(user, ct);
            var saved = await SaveAsync(user, ct);
            return saved.IsSuccess && generated && !await sms.SendTemporaryPasswordAsync(mobile.Value, password.Value, ct)
                ? SmsFailed()
                : saved;
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }
    }

    public Task<Result<PanelUserResponse>> Update(UpdatePanelUserRequest request, CancellationToken ct) =>
        Change(request.Id, allowSelf: true, async (user, now, actor) =>
        {
            if (!string.IsNullOrWhiteSpace(request.UserName)
                && !string.Equals(request.UserName.Trim(), user.UserName.Value, StringComparison.Ordinal))
            {
                var userName = UserName.Of(request.UserName);
                if (await users.UserNameExistsAsync(userName.Normalized, user.Id, ct))
                    return Duplicated(BackOfficeIdentityErrorMessages.PanelUserUserNameDuplicated);

                user.Rename(userName, now);
            }

            var (branchName, branchMissing) =
                await ResolveBranchNameAsync(request.BranchCode, user.BranchCode?.Value, request.BranchName, ct);
            if (branchMissing is not null)
                return branchMissing;

            user.ChangeProfile(PanelUserProfile.ToDetails(
                request.FullName, request.Email, request.UserCode, request.BranchCode, branchName),
                await CurrentRolesAsync(user, ct), now);
            if (await AssignApplicationAsync(user, request.ApplicationId, now, ct) is { } missing)
                return missing;

            var nationalCode = NationalCode.Of(request.NationalCode);
            var mobile = Msisdn.Of(request.MobileNumber);
            if (nationalCode == user.NationalCode && mobile == user.Mobile)
                return null;

            var duplicate = await FindDuplicateAsync(null, nationalCode, mobile, user.Id, ct);
            if (duplicate is not null)
                return duplicate;

            var shahkar = await MatchIdentityAsync(mobile, nationalCode, ct);
            if (shahkar is not null)
                return shahkar;

            var oldMobile = user.Mobile;
            user.ChangeIdentity(nationalCode, mobile, now, actor.Id);
            if (oldMobile != mobile)
                await securityLog.AddAsync(ESecurityEventType.MobileChanged, true, user.Id, user.UserName.Value,
                    $"{MobileMask.Of(oldMobile.Value)} -> {MobileMask.Of(mobile.Value)}", ct);
            // QA USR-27/F-02: the login code goes to this mobile; whoever is signed in must log in again.
            await sessionRevoker.EndAllAsync(user, ESessionEndReason.AccessChanged, now, ct);
            return null;
        }, ct);

    /// <summary>A change of roles changes what the user may do: the user's sessions end (formerly LogoutAffectedPanelUsers).</summary>
    public Task<Result<PanelUserResponse>> ChangeRoles(ChangePanelUserRolesRequest request, CancellationToken ct) =>
        Change(request.Id, allowSelf: false, async (user, now, actor) =>
        {
            var ids = request.RoleIds.Distinct().ToList();
            var assigned = await roles.RetrieveManyAsync(ids, ct);
            if (assigned.Count != ids.Count)
                return RoleNotFound();

            AccessAuthorityPolicy.EnsureMayGrant(actor.Keys, await authority.KeysOfRolesAsync(assigned, ct));

            user.AssignRoles(assigned, request.CompanyId, now, request.ValidUntil);
            sod.EnsureAllowed(user.ActiveRoleIdsAt(now));
            await sessionRevoker.EndAllAsync(user, ESessionEndReason.AccessChanged, now, ct);
            return null;
        }, ct);

    public Task<Result<PanelUserResponse>> SetActive(Guid id, bool isActive, CancellationToken ct) =>
        Change(id, allowSelf: false, async (user, now) =>
        {
            // Domain fix 9: the same status again changes nothing, so no event and no session is ended.
            if (!(isActive ? user.Activate(now) : user.Deactivate(now)))
                return null;

            if (!isActive)
                await sessionRevoker.EndAllAsync(user, ESessionEndReason.UserDeactivated, now, ct);

            await securityLog.AddAsync(ESecurityEventType.UserStatusChanged, true, user.Id, user.UserName.Value,
                isActive ? "activated" : "deactivated", ct);
            return null;
        }, ct);

    /// <summary>
    /// Review item 7: the server picks the temporary password and sends it to the user's own mobile (the admin never
    /// sees it), it expires after <c>PanelUsers:TemporaryPasswordHours</c>, and the admin who changed this user's
    /// mobile or national code in the last 24 hours cannot reset the password (another admin can).
    /// </summary>
    public async Task<Result<PanelUserResponse>> ResetPassword(ResetPanelUserPasswordRequest request, CancellationToken ct)
    {
        var password = TemporaryPassword.Generate();
        string? mobile = null;
        var result = await Change(request.Id, allowSelf: false, async (user, now, actor) =>
        {
            if (user.IdentityChangedRecentlyBy(actor.Id, now))
                return ServiceResults.Failure<PanelUserResponse>(EErrorCategory.Business,
                    BackOfficeIdentityErrorCodes.PanelUserResetNeedsAnotherAdmin,
                    BackOfficeIdentityErrorMessages.PanelUserResetNeedsAnotherAdmin);

            user.ResetPassword(password, hasher, now, options.Value.TemporaryPasswordLifetime);
            await sessionRevoker.EndAllAsync(user, ESessionEndReason.PasswordReset, now, ct);
            await securityLog.AddAsync(ESecurityEventType.PasswordReset, true, user.Id, user.UserName.Value, null, ct);
            mobile = user.Mobile.Value;
            return null;
        }, ct);

        return result.IsSuccess && mobile is not null && !await sms.SendTemporaryPasswordAsync(mobile, password.Value, ct)
            ? SmsFailed()
            : result;
    }

    public async Task<Result<int>> RevokeSessions(Guid id, CancellationToken ct)
    {
        var user = await users.RetrieveAsync(id, ct);
        if (user is null)
            return ServiceResults.NotFound<int>(BackOfficeIdentityErrorCodes.PanelUserNotFound, BackOfficeIdentityErrorMessages.PanelUserNotFound);

        var now = Now();
        if (await authority.ActorAsync(now, ct) is not { } actor)
            return ServiceResults.Unauthorized<int>();
        try
        {
            // QA ESC-04: a superadmin is not forced out by someone with less access.
            AccessAuthorityPolicy.EnsureMayManage(actor.Keys, await authority.KeysOfAsync(user, now, ct));
        }
        catch (BusinessException exception)
        {
            return ServiceResults.Failed<int>(exception, BackOfficeIdentityErrorCodes.PanelUserRejected);
        }

        var ended = await sessionRevoker.EndAllAsync(user, ESessionEndReason.RevokedByAdmin, now, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceResults.Success(ended);
    }

    public async Task<Result<PanelUserResponse>> Get(Guid id, CancellationToken ct)
    {
        var user = await users.RetrieveAsync(id, ct);
        return user is null ? NotFound() : await SuccessAsync(user, ct);
    }

    public async Task<Result<PagedResponse<PanelUserResponse>>> List(PanelUserListRequest request, CancellationToken ct) =>
        ServiceResults.Success(await usersQuery.SearchAsync(request, ct));

    /// <summary>Their <c>PanelUserSuspended</c> event ends their sessions after the save.</summary>
    public async Task<int> SuspendDormantAsync(TimeSpan maxIdle, CancellationToken ct)
    {
        var now = Now();
        var suspended = 0;
        foreach (var user in await users.RetrieveDormantAsync(now - maxIdle, 100, ct))
        {
            if (!user.SuspendIfDormant(maxIdle, now))
                continue;

            await users.UpdateAsync(user, ct);
            await securityLog.AddAsync(ESecurityEventType.UserStatusChanged, true, user.Id, user.UserName.Value,
                $"suspended: no login for {maxIdle.TotalDays:0} days", ct);
            suspended++;
        }

        if (suspended > 0)
            await unitOfWork.SaveChangesAsync(ct);
        return suspended;
    }

    /// <summary>
    /// Loads the user, applies <paramref name="change"/> (which answers a failure, or <c>null</c> to save), and
    /// saves the user with every session and security event the change added.
    /// </summary>
    private Task<Result<PanelUserResponse>> Change(
        Guid id,
        bool allowSelf,
        Func<PanelUser, DateTime, Task<Result<PanelUserResponse>?>> change,
        CancellationToken ct) =>
        Change(id, allowSelf, (user, now, _) => change(user, now), ct);

    /// <summary>
    /// QA F-01..F-04: before <paramref name="change"/> runs, the signed-in admin must hold every permission the target
    /// holds (a superadmin is changed only by a superadmin), and, unless <paramref name="allowSelf"/>, must not be the
    /// target (no self-deactivation, self role change or self reset).
    /// </summary>
    private async Task<Result<PanelUserResponse>> Change(
        Guid id,
        bool allowSelf,
        Func<PanelUser, DateTime, AccessActor, Task<Result<PanelUserResponse>?>> change,
        CancellationToken ct)
    {
        var user = await users.RetrieveAsync(id, ct);
        if (user is null)
            return NotFound();

        var now = Now();
        if (await authority.ActorAsync(now, ct) is not { } actor)
            return ServiceResults.Unauthorized<PanelUserResponse>();

        try
        {
            if (!allowSelf)
                AccessAuthorityPolicy.EnsureNotSelf(actor.Id, user.Id);
            AccessAuthorityPolicy.EnsureMayManage(actor.Keys, await authority.KeysOfAsync(user, now, ct));

            var failure = await change(user, now, actor);
            if (failure is not null)
                return failure;
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        await users.UpdateAsync(user, ct);
        return await SaveAsync(user, ct);
    }

    private async Task<Result<PanelUserResponse>?> FindDuplicateAsync(
        UserName? userName,
        NationalCode nationalCode,
        Msisdn mobile,
        Guid? exceptId,
        CancellationToken ct)
    {
        if (userName is not null && await users.UserNameExistsAsync(userName.Normalized, exceptId, ct))
            return Duplicated(BackOfficeIdentityErrorMessages.PanelUserUserNameDuplicated);
        if (await users.MobileExistsAsync(mobile.Value, exceptId, ct))
            return Duplicated(BackOfficeIdentityErrorMessages.PanelUserMobileDuplicated);
        if (await users.NationalCodeExistsAsync(nationalCode.Value, exceptId, ct))
            return Duplicated(BackOfficeIdentityErrorMessages.PanelUserNationalCodeDuplicated);

        return null;
    }

    /// <summary>Shahkar, as at customer registration: the mobile must belong to the national code.</summary>
    private async Task<Result<PanelUserResponse>?> MatchIdentityAsync(Msisdn mobile, NationalCode nationalCode, CancellationToken ct)
    {
        if (!options.Value.ShahkarEnabled)
            return null;

        return await identityVerifier.MatchAsync(mobile.Value, nationalCode.Value, ct) switch
        {
            EIdentityMatch.Matched => null,
            EIdentityMatch.NotMatched => ServiceResults.Failure<PanelUserResponse>(EErrorCategory.Business,
                BackOfficeIdentityErrorCodes.ShahkarMismatch, BackOfficeIdentityErrorMessages.ShahkarMismatch),
            _ => ServiceResults.Failure<PanelUserResponse>(EErrorCategory.ExternalService,
                BackOfficeIdentityErrorCodes.ShahkarUnavailable, BackOfficeIdentityErrorMessages.ShahkarUnavailable)
        };
    }

    private async Task<Result<PanelUserResponse>> SaveAsync(PanelUser user, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateRecordException)
        {
            return Duplicated(BackOfficeIdentityErrorMessages.PanelUserUserNameDuplicated);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResults.Conflict<PanelUserResponse>();
        }

        return await SuccessAsync(user, ct);
    }

    private async Task<Result<PanelUserResponse>> SuccessAsync(PanelUser user, CancellationToken ct) =>
        ServiceResults.Success(PanelUserProfile.ToResponse(user, await CurrentRolesAsync(user, ct)));

    /// <summary>Sets the user's application when one is given; <c>null</c> leaves it as it is.</summary>
    private async Task<Result<PanelUserResponse>?> AssignApplicationAsync(PanelUser user, Guid? applicationId, DateTime now,
        CancellationToken ct)
    {
        if (applicationId is not { } id)
            return null;

        var application = await applications.RetrieveAsync(id, ct);
        if (application is null)
            return ServiceResults.NotFound<PanelUserResponse>(BackOfficeIdentityErrorCodes.ApplicationNotFound,
                BackOfficeIdentityErrorMessages.ApplicationNotFound);

        user.AssignApplication(application, now);
        return null;
    }

    /// <summary>
    /// کد شعبهٔ کاربر باید در فهرست مرجع شعب و فعال باشد؛ نام شعبه از همان فهرست گرفته می‌شود (نه از ورودی).
    /// کد بدون تغییر (<paramref name="currentCode"/>) که هنوز در فهرست نیست رد نمی‌شود تا کاربرهای قدیمی ویرایش‌پذیر بمانند.
    /// </summary>
    private async Task<(string? Name, Result<PanelUserResponse>? Missing)> ResolveBranchNameAsync(string? code,
        string? currentCode, string? requestedName, CancellationToken ct)
    {
        var branchCode = BranchCode.OfOptional(code);
        if (branchCode is null)
            return (null, null);

        var branch = await branches.RetrieveByCodeAsync(branchCode.Value, ct);
        if (branch is null)
            return branchCode.Value == currentCode
                ? (requestedName, null)
                : (null, ServiceResults.NotFound<PanelUserResponse>(BackOfficeIdentityErrorCodes.BranchNotFound,
                    BackOfficeIdentityErrorMessages.BranchNotFound));

        if (branchCode.Value != currentCode)
            branch.EnsureAcceptsUsers();
        return (branch.Title, null);
    }

    private async Task<IReadOnlyCollection<Role>> CurrentRolesAsync(PanelUser user, CancellationToken ct) =>
        await roles.RetrieveManyAsync(user.Roles.Select(membership => membership.RoleId).ToList(), ct);

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<PanelUserResponse> NotFound() =>
        ServiceResults.NotFound<PanelUserResponse>(BackOfficeIdentityErrorCodes.PanelUserNotFound, BackOfficeIdentityErrorMessages.PanelUserNotFound);

    private static Result<PanelUserResponse> SmsFailed() =>
        ServiceResults.Failure<PanelUserResponse>(EErrorCategory.ExternalService,
            BackOfficeIdentityErrorCodes.PanelUserSmsFailed, BackOfficeIdentityErrorMessages.PanelUserSmsFailed);

    private static Result<PanelUserResponse> RoleNotFound() =>
        ServiceResults.NotFound<PanelUserResponse>(BackOfficeIdentityErrorCodes.RoleNotFound, BackOfficeIdentityErrorMessages.RoleNotFound);

    private static Result<PanelUserResponse> Duplicated(string message) =>
        ServiceResults.Duplicated<PanelUserResponse>(BackOfficeIdentityErrorCodes.PanelUserDuplicated, message);

    private static Result<PanelUserResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<PanelUserResponse>(exception, BackOfficeIdentityErrorCodes.PanelUserRejected);
}
