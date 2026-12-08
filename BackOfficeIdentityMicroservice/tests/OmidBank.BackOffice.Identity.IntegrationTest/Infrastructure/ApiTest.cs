using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Response;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>Base of every test class: the shared host, its admin, the login steps and the arrange steps.</summary>
[Collection(BackOfficeIdentityCollection.Name)]
public abstract class ApiTest
{
    protected ApiTest(BackOfficeIdentityApiFactory factory)
    {
        Factory = factory;
        Auth = new Authenticator(factory);
        Given = new Given(factory, Auth);
    }

    protected BackOfficeIdentityApiFactory Factory { get; }

    protected ApiClient Admin => Factory.Admin;

    protected Authenticator Auth { get; }

    protected Given Given { get; }

    protected ApiClient Anonymous(string userAgent = ApiClient.DefaultUserAgent) => Factory.NewClient(userAgent);

    /// <summary>The newest security events of one type, read through the API as the admin.</summary>
    protected async Task<IReadOnlyList<SecurityEventResponse>> SecurityEventsAsync(ESecurityEventType type, Guid? panelUserId = null)
    {
        var url = $"{Routes.SecurityEvents}?type={type}&pageSize=200" + (panelUserId is null ? "" : $"&panelUserId={panelUserId}");
        return (await Admin.GetAsync<PagedResponse<SecurityEventResponse>>(url)).ShouldSucceed().Items;
    }
}
