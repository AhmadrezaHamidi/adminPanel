using System.Net;
using Microsoft.Data.SqlClient;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.PanelAccess;

/// <summary>
/// Idle timeout (Login:IdleTimeoutMinutes, 15 by default): a session with no request for that long ends. The tests move
/// the session's LastSeenAt back in the database instead of waiting.
/// </summary>
public class IdleTimeoutTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task An_idle_session_is_refused_ended_and_logged()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        await SetLastSeenAsync(user.Id, DateTime.Now.AddMinutes(-16));

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized, BackOfficeIdentityErrorCodes.SessionInvalid);

        (await EndReasonAsync(user.Id)).Should().Be((int)ESessionEndReason.IdleTimeout);
        (await SecurityEventsAsync(ESecurityEventType.SessionRevoked, user.Id))
            .Should().Contain(e => e.Reason == "IdleTimeout: 1 session(s)");
        // ended for good: activity after the 401 does not bring it back
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized, BackOfficeIdentityErrorCodes.SessionInvalid);
    }

    [Fact]
    public async Task An_active_session_stays_open_and_its_idle_window_moves()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        await SetLastSeenAsync(user.Id, DateTime.Now.AddMinutes(-14));

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();

        (await LastSeenAsync(user.Id)).Should().BeCloseTo(DateTime.Now, TimeSpan.FromSeconds(30));
        (await EndReasonAsync(user.Id)).Should().BeNull();
    }

    private async Task<SqlConnection> OpenAsync()
    {
        var connection = new SqlConnection(Factory.SqlConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private async Task SetLastSeenAsync(Guid userId, DateTime lastSeen)
    {
        await using var connection = await OpenAsync();
        var command = new SqlCommand(
            "UPDATE [admin].[PanelSession] SET [LastSeenAt] = @lastSeen WHERE [PanelUserId] = @userId AND [Status] = 1",
            connection);
        command.Parameters.AddWithValue("@lastSeen", lastSeen);
        command.Parameters.AddWithValue("@userId", userId);
        (await command.ExecuteNonQueryAsync()).Should().Be(1);
    }

    private async Task<DateTime> LastSeenAsync(Guid userId) =>
        (DateTime)(await ScalarAsync("SELECT TOP 1 [LastSeenAt] FROM [admin].[PanelSession] WHERE [PanelUserId] = @userId ORDER BY [Id] DESC", userId))!;

    private async Task<int?> EndReasonAsync(Guid userId) =>
        await ScalarAsync("SELECT TOP 1 [EndReason] FROM [admin].[PanelSession] WHERE [PanelUserId] = @userId ORDER BY [Id] DESC", userId) is int reason
            ? reason
            : null;

    private async Task<object?> ScalarAsync(string sql, Guid userId)
    {
        await using var connection = await OpenAsync();
        var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@userId", userId);
        return await command.ExecuteScalarAsync();
    }
}
