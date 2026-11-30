using Microsoft.Extensions.Logging;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.ApplicationService.Services.Common;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelSessions;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelUsers;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.Permissions;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.Roles;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelAccess.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.IdentityAdmin.Core.Domain.Common;
using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;
using OmidBank.IdentityAdmin.Core.Domain.PanelSessions;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Resource.Globals.Errors;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Services.PanelAccess;

/// <summary>
/// Formerly PanelAccessProvider: keys = <see cref="Domain.Permissions.Permission.Key"/> of the active permissions of
/// the user's active roles; scope from those roles (<see cref="PanelUser.ResolveScope"/>). No key while the
/// password is temporary (AUTH-03). Every failure is the same 401; the reason goes to the log only.
/// </summary>
public class PanelAccessService(
    IAccessTokenIssuer tokenIssuer,
    IPanelSessionsCommandRepository sessions,
    IPanelUsersCommandRepository users,
    IRolesCommandRepository roles,
    IPermissionsQueryRepository permissionsQuery,
    TimeProvider timeProvider,
    ILogger<PanelAccessService> logger) : IPanelAccessService
{
    public async Task<Result<PanelAccessResponse>> Resolve(string? token, string? userAgent, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || tokenIssuer.ReadUserId(token) is not { } userId)
            return Denied("no valid token");

        var now = timeProvider.GetLocalNow().DateTime;
        var session = await sessions.RetrieveByTokenAsync(TokenHash.Of(token), ct);
        if (session is null || session.PanelUserId != userId)
            return Denied("no session for token");

        try
        {
            session.EnsureUsableFrom(DeviceFingerprint.FromUserAgent(userAgent), now);
        }
        catch (BusinessException exception)
        {
            logger.LogWarning("Panel session {SessionId} refused: {Reason}", session.BusinessId, exception.GetType().Name);
            return ServiceResults.Failure<PanelAccessResponse>(EErrorCategory.Unauthorized,
                IdentityAdminErrorCodes.SessionInvalid, exception.Message);
        }

        var user = await users.RetrieveAsync(userId, ct);
        if (user is null || !user.IsActive)
            return Denied("user missing or inactive");

        var activeRoles = (await roles.RetrieveManyAsync(user.Roles.Select(m => m.RoleId).ToList(), ct))
            .Where(role => role.IsActive)
            .ToList();
        if (activeRoles.Count == 0)
            return Denied("no active role");

        var keys = await permissionsQuery.ActiveKeysAsync(activeRoles.Select(role => role.BusinessId).ToList(), ct);

        // Scope only from roles that grant keys: old roles with none are "global" by default and would widen it.
        var keyedRoleIds = keys.Select(key => key.RoleId).ToHashSet();
        var keyedRoles = activeRoles.Where(role => keyedRoleIds.Contains(role.BusinessId)).ToList();

        AccessScope scope;
        try
        {
            scope = user.ResolveScope(keyedRoles.Count > 0 ? keyedRoles : activeRoles);
        }
        catch (BusinessException)
        {
            logger.LogWarning("Panel access closed: user {UserId} has inconsistent role scopes or no branch/company", user.BusinessId);
            return Denied("inconsistent scope");
        }

        return ServiceResults.Success(new PanelAccessResponse
        {
            UserId = user.BusinessId,
            SessionId = session.BusinessId,
            UserName = user.UserName.Value,
            FullName = user.FullName,
            UserCode = user.UserCode,
            BranchCode = user.BranchCode,
            BranchName = user.BranchName,
            ScopeType = scope.Type,
            ScopeId = scope.ScopeId,
            Keys = user.MustChangePassword
                ? []
                : keys.Select(key => key.Key).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            MustChangePassword = user.MustChangePassword
        });
    }

    private Result<PanelAccessResponse> Denied(string reason)
    {
        logger.LogInformation("Panel access denied: {Reason}", reason);
        return ServiceResults.Unauthorized<PanelAccessResponse>(IdentityAdminErrorMessages.SessionInvalid);
    }
}
