using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Security;

/// <summary>404, 405, 429 and an unhandled 500 answer with the same JSON envelope as the other errors.</summary>
public class ErrorEnvelopeTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Unknown_route_answers_404_in_the_envelope()
    {
        using var client = HttpsClient(Factory);

        var response = await client.GetAsync("api/v1/no-such-route");

        await ShouldBeEnvelopeAsync(response, HttpStatusCode.NotFound, EErrorCategory.NotFound, "AdminPanel-NotFound");
    }

    [Fact]
    public async Task Controller_not_found_keeps_its_own_code()
    {
        var response = await Admin.GetAsync<object>($"{Routes.PanelUsers}/{Guid.NewGuid()}");

        response.ShouldFail(HttpStatusCode.NotFound, "PanelUser-NotFound");
    }

    [Fact]
    public async Task Wrong_method_answers_405_in_the_envelope()
    {
        using var client = HttpsClient(Factory);

        var response = await client.DeleteAsync(Routes.Auth.Captcha);

        await ShouldBeEnvelopeAsync(response, HttpStatusCode.MethodNotAllowed, EErrorCategory.Validation, "AdminPanel-MethodNotAllowed");
    }

    [Fact]
    public async Task Rate_limit_answers_429_in_the_envelope_with_retry_after()
    {
        using var host = Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:LoginPerMinute", "1");
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IStartupFilter>(new FixedRemoteIpStartupFilter(IPAddress.Parse("10.20.30.41"))));
        });
        using var client = HttpsClient(host);

        (await client.GetAsync(Routes.Auth.Captcha)).StatusCode.Should().Be(HttpStatusCode.OK);
        var response = await client.GetAsync(Routes.Auth.Captcha);

        await ShouldBeEnvelopeAsync(response, HttpStatusCode.TooManyRequests, EErrorCategory.Business, "AdminPanel-TooManyRequests");
        response.Headers.RetryAfter.Should().NotBeNull();
        response.Headers.RetryAfter!.Delta.Should().BeGreaterThan(TimeSpan.Zero).And.BeLessThanOrEqualTo(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Unhandled_exception_answers_500_in_the_envelope_without_its_details()
    {
        using var host = Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddScoped<ICaptchaIssuer, ThrowingCaptchaIssuer>()));
        using var client = HttpsClient(host);

        var response = await client.GetAsync(Routes.Auth.Captcha);

        var text = await ShouldBeEnvelopeAsync(response, HttpStatusCode.InternalServerError, EErrorCategory.Internal, "AdminPanel-InternalError");
        text.Should().NotContain(ThrowingCaptchaIssuer.SecretDetail).And.NotContain(nameof(InvalidOperationException))
            .And.NotContain(nameof(ThrowingCaptchaIssuer));
    }

    [Theory]
    [InlineData("{ \"userName\": ")]
    [InlineData("{ \"userName\": [1, 2] }")]
    public async Task Body_that_does_not_bind_answers_400_in_the_envelope_without_parser_details(string body)
    {
        using var client = HttpsClient(Factory);

        var response = await client.PostAsync(Routes.Auth.Login, new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        var text = await ShouldBeEnvelopeAsync(response, HttpStatusCode.BadRequest, EErrorCategory.Validation, "AdminPanel-RequestInvalid");
        text.Should().NotContain("Newtonsoft").And.NotContain("Path").And.NotContain("position");
    }

    [Fact]
    public async Task Ready_health_tells_only_the_status()
    {
        using var client = HttpsClient(Factory);

        var text = await (await client.GetAsync("health/ready")).Content.ReadAsStringAsync();

        text.Should().MatchRegex("^\\{\"status\":\"\\w+\"\\}$");
    }

    private static HttpClient HttpsClient<TEntryPoint>(WebApplicationFactory<TEntryPoint> host) where TEntryPoint : class =>
        host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task<string> ShouldBeEnvelopeAsync(HttpResponseMessage response, HttpStatusCode status,
        EErrorCategory category, string code)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");

        var text = await response.Content.ReadAsStringAsync();
        var body = JsonConvert.DeserializeObject<ApiResult<object>>(text)!;
        body.IsSuccess.Should().BeFalse();
        body.Error!.Category.Should().Be(category);
        body.Error.Code.Should().Be(code);
        body.Error.Message.Should().NotBeNullOrWhiteSpace();
        text.Should().Contain("\"isSuccess\":false", "the envelope uses the controllers' camelCase names");
        return text;
    }
}
