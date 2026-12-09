using System.Net;
using Microsoft.Data.SqlClient;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.PanelAccess;

/// <summary>
/// Absolute session lifetime (Login:SessionLifetimeHours, 2 by default): counted from login, active or not. The browser
/// cookies carry no expiry, so the server's PanelSession.ExpiresAt is the only end. The tests move ExpiresAt in the
/// database instead of waiting.
/// </summary>
public class SessionLifetimeTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task A_new_session_ends_two_hours_after_login()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        var (startedAt, expiresAt) = await TimesAsync(user.Id);

        (expiresAt - startedAt).Should().Be(TimeSpan.FromHours(2));
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
    }

    [Fact]
    public async Task An_expired_session_gets_the_standard_401_even_while_active()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        await SetExpiresAtAsync(user.Id, DateTime.Now.AddSeconds(-1));

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized, BackOfficeIdentityErrorCodes.SessionInvalid);
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized, BackOfficeIdentityErrorCodes.SessionInvalid);
    }

    private async Task<SqlConnection> OpenAsync()
    {
        var connection = new SqlConnection(Factory.SqlConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private async Task<(DateTime StartedAt, DateTime ExpiresAt)> TimesAsync(Guid userId)
    {
        await using var connection = await OpenAsync();
        var command = new SqlCommand(
            "SELECT TOP 1 [StartedAt], [ExpiresAt] FROM [admin].[PanelSession] WHERE [PanelUserId] = @userId AND [Status] = 1 ORDER BY [Id] DESC",
            connection);
        command.Parameters.AddWithValue("@userId", userId);
        await using var reader = await command.ExecuteReaderAsync();
        (await reader.ReadAsync()).Should().BeTrue();
        return (reader.GetDateTime(0), reader.GetDateTime(1));
    }

    private async Task SetExpiresAtAsync(Guid userId, DateTime expiresAt)
    {
        await using var connection = await OpenAsync();
        var command = new SqlCommand(
            "UPDATE [admin].[PanelSession] SET [ExpiresAt] = @expiresAt WHERE [PanelUserId] = @userId AND [Status] = 1",
            connection);
        command.Parameters.AddWithValue("@expiresAt", expiresAt);
        command.Parameters.AddWithValue("@userId", userId);
        (await command.ExecuteNonQueryAsync()).Should().Be(1);
    }
}
