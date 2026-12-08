using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace OmidBank.FacilityContracts.Tests;

/// <summary>Sample contracts are a Development mock: Staging/Production refuse to start with them.</summary>
public class SampleSourceGuardTests
{
    private sealed class AppIn(string environment) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("ConnectionStrings:Redis", string.Empty);
            builder.UseSetting("BackOfficeIdentity:BaseUrl", "http://backoffice-identity.test");
            builder.UseSetting("FacilityContracts:UseSampleSource", "true");
        }
    }

    [Theory]
    [InlineData("Staging")]
    [InlineData("Production")]
    public void sample_source_is_refused_outside_development(string environment)
    {
        using var app = new AppIn(environment);

        var error = Assert.ThrowsAny<Exception>(() => app.CreateClient());

        Assert.Contains("UseSampleSource", error.ToString());
    }

    [Fact]
    public void sample_source_starts_in_development()
    {
        using var app = new AppIn("Development");

        using var client = app.CreateClient();

        Assert.NotNull(client);
    }
}
