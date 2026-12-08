using System.Net;
using System.Net.Http.Json;
using OmidBank.BackOffice.Identity.Client;
using OmidBank.ResourceSample.Api.Reports;

namespace OmidBank.ResourceSample.Tests;

public class AuthorizationTests
{
    private static async Task<HttpResponseMessage> Get(PanelAccess access, string path = "api/v1/reports/branches")
    {
        var token = TestTokens.Issue(access.UserId);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, access);
        using var app = new SampleApp(fake);
        var response = await app.ClientWith(token).GetAsync(path);
        await response.Content.LoadIntoBufferAsync();
        return response;
    }

    [Fact]
    public async Task Missing_permission_is_403() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await Get(Access.Of(Guid.NewGuid(), keys: "other.key"))).StatusCode);

    [Fact]
    public async Task Must_change_password_is_403_even_with_the_key() =>
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Get(Access.Of(Guid.NewGuid(), mustChange: true, keys: ReportEndpoints.ReadKey))).StatusCode);

    [Theory]
    [InlineData(PanelScope.Global, null, 4)]
    [InlineData(PanelScope.Branch, "2001", 1)]
    [InlineData(PanelScope.Company, "C-01", 2)]
    [InlineData(PanelScope.Branch, null, 0)]
    [InlineData(PanelScope.Company, "unknown", 0)]
    public async Task Report_is_filtered_by_data_scope(PanelScope scope, string? scopeId, int expected)
    {
        var response = await Get(Access.Of(Guid.NewGuid(), scope, scopeId, keys: ReportEndpoints.ReadKey));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, (await response.Content.ReadFromJsonAsync<List<BranchSummary>>())!.Count);
    }

    [Fact]
    public async Task Health_is_anonymous() =>
        Assert.Equal(HttpStatusCode.OK, (await new SampleApp(new FakeBackOfficeIdentity()).CreateClient().GetAsync("health/live")).StatusCode);
}
