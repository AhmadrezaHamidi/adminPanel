using System.Net;
using FluentAssertions.Execution;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using static OmidBank.BackOffice.Identity.Endpoints.WebApi.Security.PanelPermissionKeys;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Security;

/// <summary>Every protected endpoint: 401 without a session, 403 without its permission key, open with the key.</summary>
public class AuthorizationTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    private static readonly string Id = Guid.NewGuid().ToString();

    private static readonly (HttpMethod Method, string Url, string Key)[] Endpoints =
    [
        (HttpMethod.Get, Routes.PanelUsers, UsersRead),
        (HttpMethod.Get, $"{Routes.PanelUsers}/{Id}", UsersRead),
        (HttpMethod.Post, Routes.PanelUsers, UsersWrite),
        (HttpMethod.Put, $"{Routes.PanelUsers}/{Id}", UsersWrite),
        (HttpMethod.Put, $"{Routes.PanelUsers}/{Id}/roles", UsersWrite),
        (HttpMethod.Post, $"{Routes.PanelUsers}/{Id}/activate", UsersWrite),
        (HttpMethod.Post, $"{Routes.PanelUsers}/{Id}/deactivate", UsersWrite),
        (HttpMethod.Post, $"{Routes.PanelUsers}/{Id}/reset-password", UsersWrite),
        (HttpMethod.Post, $"{Routes.PanelUsers}/{Id}/revoke-sessions", UsersWrite),
        (HttpMethod.Get, Routes.Roles, RolesRead),
        (HttpMethod.Get, Routes.RoleMatrix, RolesRead),
        (HttpMethod.Get, $"{Routes.Roles}/{Id}", RolesRead),
        (HttpMethod.Post, Routes.Roles, RolesWrite),
        (HttpMethod.Put, $"{Routes.Roles}/{Id}", RolesWrite),
        (HttpMethod.Post, $"{Routes.Roles}/{Id}/activate", RolesWrite),
        (HttpMethod.Post, $"{Routes.Roles}/{Id}/deactivate", RolesWrite),
        (HttpMethod.Get, Routes.Permissions, PermissionsRead),
        (HttpMethod.Get, $"{Routes.Permissions}/{Id}", PermissionsRead),
        (HttpMethod.Post, Routes.Permissions, PermissionsWrite),
        (HttpMethod.Put, $"{Routes.Permissions}/{Id}", PermissionsWrite),
        (HttpMethod.Post, $"{Routes.Permissions}/{Id}/activate", PermissionsWrite),
        (HttpMethod.Post, $"{Routes.Permissions}/{Id}/deactivate", PermissionsWrite),
        (HttpMethod.Get, Routes.Applications, ApplicationsRead),
        (HttpMethod.Get, $"{Routes.Applications}/{Id}", ApplicationsRead),
        (HttpMethod.Post, Routes.Applications, ApplicationsWrite),
        (HttpMethod.Put, $"{Routes.Applications}/{Id}", ApplicationsWrite),
        (HttpMethod.Post, $"{Routes.Applications}/{Id}/activate", ApplicationsWrite),
        (HttpMethod.Post, $"{Routes.Applications}/{Id}/deactivate", ApplicationsWrite),
        (HttpMethod.Get, Routes.AccessReviews, AccessReviewsRead),
        (HttpMethod.Get, $"{Routes.AccessReviews}/{Id}", AccessReviewsRead),
        (HttpMethod.Post, Routes.AccessReviews, AccessReviewsDecide),
        (HttpMethod.Post, $"{Routes.AccessReviews}/{Id}/confirm", AccessReviewsDecide),
        (HttpMethod.Post, $"{Routes.AccessReviews}/{Id}/revoke", AccessReviewsDecide),
        (HttpMethod.Post, $"{Routes.AccessReviews}/{Id}/close", AccessReviewsDecide),
        (HttpMethod.Get, Routes.SecurityEvents, SecurityEventsRead)
    ];

    [Fact]
    public async Task Every_endpoint_needs_a_session()
    {
        await ExpectAsync(Anonymous(), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Every_endpoint_needs_its_own_key()
    {
        // Signed in, but with a key no endpoint of this service asks for.
        var permission = (await Admin.PostAsync<PermissionResponse>(Routes.Permissions, Build.Permission())).ShouldSucceed();
        var (_, client) = await Given.SignedInUserAsync(permission.Key!);

        await ExpectAsync(client, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Every_read_endpoint_opens_with_its_key_alone()
    {
        foreach (var key in Endpoints.Where(e => e.Method == HttpMethod.Get).Select(e => e.Key).Distinct())
        {
            var (_, client) = await Given.SignedInUserAsync(key);
            using var scope = new AssertionScope(key);
            foreach (var (_, url, _) in Endpoints.Where(e => e.Key == key && !e.Url.Contains(Id)))
                (await client.GetAsync<object>(url)).Status.Should().Be(HttpStatusCode.OK, url);
        }
    }

    private static async Task ExpectAsync(ApiClient client, HttpStatusCode expected)
    {
        using var scope = new AssertionScope();
        foreach (var (method, url, _) in Endpoints)
            (await client.SendAsync<object>(method, url, method == HttpMethod.Get ? null : new { }))
                .Status.Should().Be(expected, $"{method} {url}");
    }
}
