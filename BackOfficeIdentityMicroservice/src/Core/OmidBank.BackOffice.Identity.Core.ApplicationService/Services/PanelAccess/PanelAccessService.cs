using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Exceptions;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelAccess;

/// <summary>
/// Formerly PanelAccessProvider: keys = <see cref="Domain.Permissions.Permission.Key"/> of the active permissions of
/// the user's active roles; scope from those roles (<see cref="PanelUser.ResolveScope"/>). No key while the
/// password is temporary (AUTH-03). Every failure is the same 401; the reason goes to the log only.
/// Idle timeout: a session idle for <see cref="LoginOptions.IdleTimeout"/> is ended here; a successful resolve
/// moves <see cref="PanelSession.LastSeenAt"/> forward (at most once per <see cref="PanelSession.TouchInterval"/>).
/// </summary>
public class PanelAccessService(
    ISessionIdIssuer sessionIds,
    IPanelSessionsCommandRepository sessions,
    IPanelUsersCommandRepository users,
    IRolesCommandRepository roles,
    IPermissionsQueryRepository permissionsQuery,
    ISecurityEventLog securityLog,
    IUnitOfWork unitOfWork,
    IOptions<LoginOptions> options,
    TimeProvider timeProvider,
    ILogger<PanelAccessService> logger) : IPanelAccessService
{
    public async Task<Result<PanelAccessResponse>> Resolve(string? sessionId, string? userAgent, CancellationToken ct)
    {
        if (!sessionIds.IsWellFormed(sessionId))
            return Denied("no valid session id");

        var now = timeProvider.GetLocalNow().DateTime;
        var session = await sessions.RetrieveByTokenAsync(TokenHash.Of(sessionId!), ct);
        if (session is null)
            return Denied("no session for this id");

        var userId = session.PanelUserId;

        if (session.EndIfIdle(options.Value.IdleTimeout, now))
        {
            await sessions.UpdateAsync([session], ct);
            await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, session.PanelUserId, null,
                $"{ESessionEndReason.IdleTimeout}: 1 session(s)", ct);
            await SaveIgnoringConflictAsync(ct);
            logger.LogWarning("Panel session {SessionId} refused: idle timeout", session.Id);
            return ServiceResults.Failure<PanelAccessResponse>(EErrorCategory.Unauthorized,
                BackOfficeIdentityErrorCodes.SessionInvalid, BackOfficeIdentityErrorMessages.SessionInvalid);
        }

        try
        {
            session.EnsureUsableFrom(DeviceFingerprint.FromUserAgent(userAgent), now);
        }
        catch (BusinessException exception)
        {
            if (exception is PanelSessionDeviceMismatchException)
            {
                await securityLog.AddAsync(ESecurityEventType.DeviceMismatch, false, session.PanelUserId, null,
                    "session used from another device", ct);
                await SaveIgnoringConflictAsync(ct);
            }

            logger.LogWarning("Panel session {SessionId} refused: {Reason}", session.Id, exception.GetType().Name);
            // Another device presenting this session id: the id is probably stolen, so the session ends for good.
            if (exception is PanelSessionDeviceMismatchException && session.End(ESessionEndReason.DeviceMismatch, now))
            {
                await sessions.UpdateAsync([session], ct);
                await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, session.PanelUserId, null,
                    $"{ESessionEndReason.DeviceMismatch}: User-Agent differs from the login device", ct);
                await SaveIgnoringConflictAsync(ct);
            }

            return ServiceResults.Failure<PanelAccessResponse>(EErrorCategory.Unauthorized,
                BackOfficeIdentityErrorCodes.SessionInvalid, exception.Message);
        }

        var user = await users.RetrieveAsync(userId, ct);
        if (user is null || !user.IsActive)
            return Denied("user missing or inactive");

        var activeRoles = (await roles.RetrieveManyAsync(user.ActiveRoleIdsAt(now).ToList(), ct))
            .Where(role => role.IsActive)
            .ToList();
        if (activeRoles.Count == 0)
            return Denied("no active role");

        var keys = await permissionsQuery.ActiveKeysAsync(activeRoles.Select(role => role.Id).ToList(), ct);

        // Scope only from roles that grant keys: old roles with none are "global" by default and would widen it.
        var keyedRoleIds = keys.Select(key => key.RoleId).ToHashSet();
        var keyedRoles = activeRoles.Where(role => keyedRoleIds.Contains(role.Id)).ToList();

        AccessScope scope;
        try
        {
            scope = user.ResolveScope(keyedRoles.Count > 0 ? keyedRoles : activeRoles);
        }
        catch (BusinessException)
        {
            logger.LogWarning("Panel access closed: user {UserId} has inconsistent role scopes or no branch/company", user.Id);
            return Denied("inconsistent scope");
        }

        if (session.Touch(options.Value.IdleTimeout, now))
        {
            await sessions.UpdateAsync([session], ct);
            await SaveIgnoringConflictAsync(ct);
        }

        return ServiceResults.Success(new PanelAccessResponse
        {
            UserId = user.Id,
            SessionId = session.Id,
            UserName = user.UserName.Value,
            FullName = user.FullName,
            UserCode = user.UserCode,
            BranchCode = user.BranchCode?.Value,
            BranchName = user.BranchName,
            ScopeType = scope.Type,
            ScopeId = scope.ScopeId,
            Keys = user.MustChangePassword
                ? []
                : keys.Select(key => key.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            MustChangePassword = user.MustChangePassword,
            SessionExpiresInSeconds = (int)Math.Max(0, (session.ExpiresAt - now).TotalSeconds),
            StepUpExpiresInSeconds = session.StepUpUntil is { } until ? (int)Math.Max(0, (until - now).TotalSeconds) : 0
        });
    }

    /// <summary>
    /// Two parallel requests of one session can both touch it; the second save then hits RowVersion. Either write
    /// is enough (LastSeenAt / the ended state is already stored), so the conflict is not the request's failure.
    /// </summary>
    private async Task SaveIgnoringConflictAsync(CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            logger.LogDebug("Panel session touch skipped: saved by a parallel request");
        }
    }

    private Result<PanelAccessResponse> Denied(string reason)
    {
        logger.LogInformation("Panel access denied: {Reason}", reason);
        return ServiceResults.Unauthorized<PanelAccessResponse>(BackOfficeIdentityErrorMessages.SessionInvalid);
    }
}
