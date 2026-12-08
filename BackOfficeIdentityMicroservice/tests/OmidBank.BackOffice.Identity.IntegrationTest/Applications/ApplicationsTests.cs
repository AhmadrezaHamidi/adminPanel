using System.Net;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Response;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Applications;

/// <summary>Every application command and query: create, update the title, activate, get, list.</summary>
public class ApplicationsTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Create_registers_an_active_application_with_a_normalized_name()
    {
        var request = Build.Application();

        var application = (await Create(request with { ApplicationName = $"  {request.ApplicationName.ToUpperInvariant()} " }))
            .ShouldSucceed();

        application.Should().BeEquivalentTo(new { request.ApplicationName, request.Title, IsActive = true });
        (await Get(application.Id)).ShouldSucceed().Should().BeEquivalentTo(application);
    }

    [Fact]
    public async Task Create_refuses_a_duplicate_or_invalid_name_and_an_empty_title()
    {
        var existing = (await Create(Build.Application())).ShouldSucceed();

        (await Create(Build.Application() with { ApplicationName = existing.ApplicationName }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.ApplicationDuplicated);
        (await Create(Build.Application() with { ApplicationName = "bad name" }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Create(Build.Application() with { Title = " " }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Fact]
    public async Task Update_changes_only_the_title()
    {
        var application = (await Create(Build.Application())).ShouldSucceed();

        var updated = (await Update(application.Id, "عنوان تازه")).ShouldSucceed();

        updated.Should().BeEquivalentTo(new { application.ApplicationName, Title = "عنوان تازه" });
        (await Update(application.Id, "")).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Update(Guid.NewGuid(), "عنوان")).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.ApplicationNotFound);
    }

    [Fact]
    public async Task Set_active_switches_the_status()
    {
        var application = (await Create(Build.Application())).ShouldSucceed();

        (await SetActive(application.Id, false)).ShouldSucceed().IsActive.Should().BeFalse();
        (await SetActive(application.Id, true)).ShouldSucceed().IsActive.Should().BeTrue();
        (await SetActive(Guid.NewGuid(), true)).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.ApplicationNotFound);
    }

    [Fact]
    public async Task List_searches_and_filters_by_status()
    {
        var application = (await Create(Build.Application())).ShouldSucceed();
        await SetActive(application.Id, false);

        (await List($"term={application.ApplicationName}&isActive=false")).Items.Should().ContainSingle();
        (await List($"term={application.ApplicationName}&isActive=true")).Items.Should().BeEmpty();
        (await Get(Guid.NewGuid())).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.ApplicationNotFound);
    }

    private Task<ApiResponse<ApplicationResponse>> Create(CreateApplicationRequest request) =>
        Admin.PostAsync<ApplicationResponse>(Routes.Applications, request);

    private Task<ApiResponse<ApplicationResponse>> Update(Guid id, string title) =>
        Admin.PutAsync<ApplicationResponse>($"{Routes.Applications}/{id}", new UpdateApplicationRequest { Title = title });

    private Task<ApiResponse<ApplicationResponse>> SetActive(Guid id, bool active) =>
        Admin.PostAsync<ApplicationResponse>($"{Routes.Applications}/{id}/{(active ? "activate" : "deactivate")}");

    private Task<ApiResponse<ApplicationResponse>> Get(Guid id) => Admin.GetAsync<ApplicationResponse>($"{Routes.Applications}/{id}");

    private async Task<PagedResponse<ApplicationResponse>> List(string query) =>
        (await Admin.GetAsync<PagedResponse<ApplicationResponse>>($"{Routes.Applications}?{query}")).ShouldSucceed();
}
