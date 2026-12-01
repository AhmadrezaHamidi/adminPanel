using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Response;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;

namespace OmidBank.AdminPanel.IntegrationTest.Infrastructure;

/// <summary>Base of every test class: the shared host, its admin, the login steps and the arrange steps.</summary>
[Collection(AdminPanelCollection.Name)]
public abstract class ApiTest
{
    protected ApiTest(AdminPanelApiFactory factory)
    {
        Factory = factory;
        Auth = new Authenticator(factory);
        Given = new Given(factory, Auth);
    }

    protected AdminPanelApiFactory Factory { get; }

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
