using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Authentication;

/// <summary>The service's own per-IP limit on the login steps (RateLimiting:LoginPerMinute), behind Kong's.</summary>
public class LoginRateLimitTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Login_steps_from_one_ip_get_429_after_the_limit_and_other_routes_do_not()
    {
        using var host = Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:LoginPerMinute", "3");
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IStartupFilter>(new FixedRemoteIpStartupFilter(IPAddress.Parse("10.20.30.40"))));
        });
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        for (var i = 0; i < 3; i++)
            (await client.GetAsync(Routes.Auth.Captcha)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await client.GetAsync(Routes.Auth.Captcha)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await client.GetAsync(Routes.Auth.Captcha.ToUpperInvariant() + "/")).StatusCode
            .Should().Be(HttpStatusCode.TooManyRequests, "case and a trailing slash must not escape the limit");
        (await client.GetAsync(Routes.Me)).StatusCode
            .Should().Be(HttpStatusCode.Unauthorized, "only the login steps are limited here");
    }
}
