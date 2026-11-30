using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.ApplicationService.MappingProfiles.PanelUsers;
using OmidBank.IdentityAdmin.Core.ApplicationService.Services.Common;
using OmidBank.IdentityAdmin.Core.Contracts.DAL;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelSessions;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelUsers;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.Roles;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Enums;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.IdentityAdmin.Core.Domain.Common;
using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;
using OmidBank.IdentityAdmin.Core.Domain.PanelSessions;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Core.Domain.Roles;
using OmidBank.IdentityAdmin.Core.Domain.SecurityEvents;
using OmidBank.IdentityAdmin.Core.DomainService.PanelSessions;
using OmidBank.IdentityAdmin.Resource.Globals.Errors;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Services.PanelUsers;

/// <summary>Tab «مدیریت کاربران»: define, edit, roles, activate, reset password, force logout.</summary>
public class PanelUserService(
    IPanelUsersCommandRepository users,
    IPanelUsersQueryRepository usersQuery,
    IRolesCommandRepository roles,
    IPanelSessionsCommandRepository sessions,
    IPanelSessionPolicy sessionPolicy,
    IIdentityVerifier identityVerifier,
    IPasswordHasher hasher,
    ISecurityEventLog securityLog,
    IOptions<PanelUserOptions> options,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IPanelUserService
{
    public async Task<Result<PanelUserResponse>> Create(CreatePanelUserRequest request, CancellationToken ct)
    {
        var now = Now();
        try
        {
            var userName = UserName.Of(request.UserName);
            var nationalCode = NationalCode.Of(request.NationalCode);
            var mobile = Msisdn.Of(request.MobileNumber);
            var password = PlainPassword.Of(request.Password);

            var duplicate = await FindDuplicateAsync(userName, nationalCode, mobile, null, ct);
            if (duplicate is not null)
                return duplicate;

            var shahkar = await MatchIdentityAsync(mobile, nationalCode, ct);
            if (shahkar is not null)
                return shahkar;

            var assigned = await roles.RetrieveManyAsync(request.RoleIds.Distinct().ToList(), ct);
            if (assigned.Count != request.RoleIds.Distinct().Count())
                return RoleNotFound();

            var details = PanelUserProfile.ToDetails(
                request.FullName, request.Email, request.UserCode, request.BranchCode, request.BranchName);
            var user = PanelUser.Register(userName, nationalCode, mobile, details, password, hasher, now);
            user.AssignRoles(assigned, request.CompanyId, now);

            await users.InsertAsync(user, ct);
            return await SaveAsync(user, ct);
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }
    }

    public Task<Result<PanelUserResponse>> Update(UpdatePanelUserRequest request, CancellationToken ct) =>
        Change(request.Id, async (user, now) =>
        {
            if (!string.IsNullOrWhiteSpace(request.UserName)
                && !string.Equals(request.UserName.Trim(), user.UserName.Value, StringComparison.Ordinal))
            {
                var userName = UserName.Of(request.UserName);
                if (await users.UserNameExistsAsync(userName.Normalized, user.BusinessId, ct))
                    return Duplicated(IdentityAdminErrorMessages.PanelUserUserNameDuplicated);

                user.Rename(userName, now);
            }

            user.ChangeProfile(PanelUserProfile.ToDetails(
                request.FullName, request.Email, request.UserCode, request.BranchCode, request.BranchName), now);

            var nationalCode = NationalCode.Of(request.NationalCode);
            var mobile = Msisdn.Of(request.MobileNumber);
            if (nationalCode == user.NationalCode && mobile == user.Mobile)
                return null;

            var duplicate = await FindDuplicateAsync(null, nationalCode, mobile, user.BusinessId, ct);
            if (duplicate is not null)
                return duplicate;

            var shahkar = await MatchIdentityAsync(mobile, nationalCode, ct);
            if (shahkar is not null)
                return shahkar;

            user.ChangeIdentity(nationalCode, mobile, now);
            return null;
        }, ct);

    /// <summary>A change of roles changes what the user may do: the user's sessions end (formerly LogoutAffectedPanelUsers).</summary>
    public Task<Result<PanelUserResponse>> ChangeRoles(ChangePanelUserRolesRequest request, CancellationToken ct) =>
        Change(request.Id, async (user, now) =>
        {
            var ids = request.RoleIds.Distinct().ToList();
            var assigned = await roles.RetrieveManyAsync(ids, ct);
            if (assigned.Count != ids.Count)
                return RoleNotFound();

            user.AssignRoles(assigned, request.CompanyId, now);
            await EndSessionsAsync(user, ESessionEndReason.AccessChanged, now, ct);
            return null;
        }, ct);

    public Task<Result<PanelUserResponse>> SetActive(Guid id, bool isActive, CancellationToken ct) =>
        Change(id, async (user, now) =>
        {
            if (isActive)
            {
                user.Activate(now);
            }
            else
            {
                user.Deactivate(now);
                await EndSessionsAsync(user, ESessionEndReason.UserDeactivated, now, ct);
            }

            await securityLog.AddAsync(ESecurityEventType.UserStatusChanged, true, user.BusinessId, user.UserName.Value,
                isActive ? "activated" : "deactivated", ct);
            return null;
        }, ct);

    public Task<Result<PanelUserResponse>> ResetPassword(ResetPanelUserPasswordRequest request, CancellationToken ct) =>
        Change(request.Id, async (user, now) =>
        {
            user.ResetPassword(PlainPassword.Of(request.NewPassword), hasher, now);
            await EndSessionsAsync(user, ESessionEndReason.PasswordReset, now, ct);
            await securityLog.AddAsync(ESecurityEventType.PasswordReset, true, user.BusinessId, user.UserName.Value, null, ct);
            return null;
        }, ct);

    public async Task<Result<int>> RevokeSessions(Guid id, CancellationToken ct)
    {
        var user = await users.RetrieveAsync(id, ct);
        if (user is null)
            return ServiceResults.NotFound<int>(IdentityAdminErrorCodes.PanelUserNotFound, IdentityAdminErrorMessages.PanelUserNotFound);

        var ended = await EndSessionsAsync(user, ESessionEndReason.RevokedByAdmin, Now(), ct);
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

    /// <summary>
    /// Loads the user, applies <paramref name="change"/> (which answers a failure, or <c>null</c> to save), and
    /// saves the user with every session and security event the change added.
    /// </summary>
    private async Task<Result<PanelUserResponse>> Change(
        Guid id,
        Func<PanelUser, DateTime, Task<Result<PanelUserResponse>?>> change,
        CancellationToken ct)
    {
        var user = await users.RetrieveAsync(id, ct);
        if (user is null)
            return NotFound();

        try
        {
            var failure = await change(user, Now());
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

    private async Task<int> EndSessionsAsync(PanelUser user, ESessionEndReason reason, DateTime now, CancellationToken ct)
    {
        var ended = sessionPolicy.EndAll(await sessions.RetrieveActiveAsync(user.BusinessId, now, ct), reason, now);
        if (ended.Count == 0)
            return 0;

        await sessions.UpdateAsync(ended, ct);
        await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, user.BusinessId, user.UserName.Value,
            $"{reason}: {ended.Count} session(s)", ct);
        return ended.Count;
    }

    private async Task<Result<PanelUserResponse>?> FindDuplicateAsync(
        UserName? userName,
        NationalCode nationalCode,
        Msisdn mobile,
        Guid? exceptId,
        CancellationToken ct)
    {
        if (userName is not null && await users.UserNameExistsAsync(userName.Normalized, exceptId, ct))
            return Duplicated(IdentityAdminErrorMessages.PanelUserUserNameDuplicated);
        if (await users.MobileExistsAsync(mobile.Value, exceptId, ct))
            return Duplicated(IdentityAdminErrorMessages.PanelUserMobileDuplicated);
        if (await users.NationalCodeExistsAsync(nationalCode.Value, exceptId, ct))
            return Duplicated(IdentityAdminErrorMessages.PanelUserNationalCodeDuplicated);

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
                IdentityAdminErrorCodes.ShahkarMismatch, IdentityAdminErrorMessages.ShahkarMismatch),
            _ => ServiceResults.Failure<PanelUserResponse>(EErrorCategory.ExternalService,
                IdentityAdminErrorCodes.ShahkarUnavailable, IdentityAdminErrorMessages.ShahkarUnavailable)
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
            return Duplicated(IdentityAdminErrorMessages.PanelUserUserNameDuplicated);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResults.Conflict<PanelUserResponse>();
        }

        return await SuccessAsync(user, ct);
    }

    private async Task<Result<PanelUserResponse>> SuccessAsync(PanelUser user, CancellationToken ct)
    {
        var memberOf = await roles.RetrieveManyAsync(user.Roles.Select(membership => membership.RoleId).ToList(), ct);
        return ServiceResults.Success(PanelUserProfile.ToResponse(user, memberOf));
    }

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<PanelUserResponse> NotFound() =>
        ServiceResults.NotFound<PanelUserResponse>(IdentityAdminErrorCodes.PanelUserNotFound, IdentityAdminErrorMessages.PanelUserNotFound);

    private static Result<PanelUserResponse> RoleNotFound() =>
        ServiceResults.NotFound<PanelUserResponse>(IdentityAdminErrorCodes.RoleNotFound, IdentityAdminErrorMessages.RoleNotFound);

    private static Result<PanelUserResponse> Duplicated(string message) =>
        ServiceResults.Duplicated<PanelUserResponse>(IdentityAdminErrorCodes.PanelUserDuplicated, message);

    private static Result<PanelUserResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<PanelUserResponse>(exception, IdentityAdminErrorCodes.PanelUserRejected);
}
