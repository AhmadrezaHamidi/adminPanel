using System.Net;
using Microsoft.Data.SqlClient;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Response;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.SecurityEvents;

/// <summary>ListSecurityEventsQuery, the admin action log (AdminActionAuditFilter) and the append-only table (LOG-03).</summary>
public class SecurityEventsTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Admin_action_is_logged_with_its_actor_target_and_masked_input()
    {
        var request = Build.PanelUser((await Given.RoleAsync(PanelPermissionKeys.UsersRead)).Id);
        var user = await Given.UserAsync(request);
        await Admin.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{user.Id}/reset-password", new { NewPassword = "Reset1234pass" });

        var actions = await SecurityEventsAsync(ESecurityEventType.AdminAction, user.Id);

        var reset = actions.Should().ContainSingle().Which;
        reset.Success.Should().BeTrue();
        reset.ActorUserId.Should().NotBeNull();
        reset.Reason.Should().StartWith("POST api/v1/panel-users/{id:guid}/reset-password → 200")
            .And.Contain("\"NewPassword\":\"***\"").And.NotContain("Reset1234pass");
    }

    [Fact]
    public async Task Refused_admin_action_is_logged_as_failed()
    {
        await Admin.PostAsync<PanelUserResponse>(Routes.PanelUsers, Build.PanelUser(Guid.NewGuid()) with { UserName = "audit.refused" });

        (await SecurityEventsAsync(ESecurityEventType.AdminAction)).Should()
            .Contain(e => !e.Success && e.Reason!.StartsWith("POST api/v1/panel-users → 404") && e.Reason.Contains("audit.refused")
                          && !e.Reason.Contains(TestData.TemporaryPassword));
    }

    [Fact]
    public async Task Forbidden_request_is_logged_as_access_denied_for_the_caller()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        (await client.GetAsync<object>(Routes.SecurityEvents)).ShouldFail(HttpStatusCode.Forbidden);

        (await SecurityEventsAsync(ESecurityEventType.AccessDenied)).Should()
            .Contain(e => e.ActorUserId == user.Id && e.Reason == "HTTP 403" && e.Path == "/" + Routes.SecurityEvents);
    }

    [Fact]
    public async Task List_filters_by_type_user_outcome_and_time()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var from = DateTime.Now.AddSeconds(-1);
        await Auth.LoginAsync(Anonymous(), user.UserName, "Wrong1234pass");

        var failed = await List($"type=LoginFailed&success=false&panelUserId={user.Id}&from={from:s}");
        failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Type = ESecurityEventType.LoginFailed, Success = false, PanelUserId = user.Id, user.UserName, Reason = "wrong password",
            UserAgent = ApiClient.DefaultUserAgent
        });
        (await List($"type=LoginFailed&success=true&panelUserId={user.Id}")).Should().BeEmpty();
        (await List($"type=LoginFailed&panelUserId={user.Id}&to={from:s}")).Should().BeEmpty();
    }

    [Fact]
    public async Task List_refuses_an_invalid_page()
    {
        (await Admin.GetAsync<PagedResponse<SecurityEventResponse>>($"{Routes.SecurityEvents}?page=0"))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Theory]
    [InlineData("UPDATE [admin].[SecurityEvent] SET [Reason] = N'tampered'")]
    [InlineData("DELETE FROM [admin].[SecurityEvent]")]
    public async Task Database_refuses_to_change_or_delete_a_security_event(string sql)
    {
        await using var connection = new SqlConnection(Factory.SqlConnectionString);
        await connection.OpenAsync();

        var change = () => new SqlCommand(sql, connection).ExecuteNonQueryAsync();

        (await change.Should().ThrowAsync<SqlException>()).Which.Number.Should().Be(51000);
    }

    private async Task<IReadOnlyList<SecurityEventResponse>> List(string query) =>
        (await Admin.GetAsync<PagedResponse<SecurityEventResponse>>($"{Routes.SecurityEvents}?{query}")).ShouldSucceed().Items;
}
