using FluentAssertions;
using Microsoft.Extensions.Configuration;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Development;
using Xunit;

namespace OmidBank.BackOffice.Identity.UnitTest.Infrastructure;

/// <summary>Stage/Production start only with the real SMS, Shahkar, Redis and SQL and without development settings.</summary>
public class ExternalServicesGuardTests
{
    private static Dictionary<string, string?> Ready() => new()
    {
        ["ConnectionStrings:DefaultConnection"] = "Server=sql;Database=OmidBank.AdminPanel",
        ["ConnectionStrings:Redis"] = "redis:6379",
        ["Sms:BaseUrl"] = "https://sms.internal",
        ["Shahkar:BaseUrl"] = "https://shahkar.internal",
        ["IpRestriction:AllowedNetworks:0"] = "10.10.0.0/16"
    };

    private static IConfiguration Config(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Complete_configuration_has_no_problem(string environment) =>
        ExternalServicesGuard.Problems(Config(Ready()), environment).Should().BeEmpty();

    [Fact]
    public void Development_is_never_checked() =>
        ExternalServicesGuard.Problems(Config(new() { ["Otp:TestMode"] = "true" }), "Development").Should().BeEmpty();

    [Theory]
    [InlineData("ConnectionStrings:DefaultConnection")]
    [InlineData("ConnectionStrings:Redis")]
    [InlineData("Sms:BaseUrl")]
    [InlineData("Shahkar:BaseUrl")]
    [InlineData("IpRestriction:AllowedNetworks")]
    public void Missing_required_key_is_refused(string key)
    {
        var values = Ready();
        values[key.StartsWith("IpRestriction") ? key + ":0" : key] = "";

        ExternalServicesGuard.Problems(Config(values), "Staging").Should().ContainSingle().Which.Should().Contain(key);
    }

    [Fact]
    public void Shahkar_off_is_allowed_on_Staging_without_its_url()
    {
        var values = Ready();
        values["Shahkar:BaseUrl"] = null;
        values["PanelUsers:ShahkarEnabled"] = "false";

        ExternalServicesGuard.Problems(Config(values), "Staging").Should().BeEmpty();
    }

    [Fact]
    public void Shahkar_off_is_refused_on_Production()
    {
        var values = Ready();
        values["PanelUsers:ShahkarEnabled"] = "false";

        ExternalServicesGuard.Problems(Config(values), "Production").Should().ContainSingle()
            .Which.Should().Contain("PanelUsers:ShahkarEnabled");
    }

    [Theory]
    [InlineData("Otp:TestMode", "true")]
    [InlineData("Development:UseMocks", "true")]
    [InlineData("Development:SeedData", "true")]
    [InlineData("Development:ApplyMigrations", "true")]
    [InlineData("Development:AdminPassword", "Change1234")]
    public void Development_settings_are_refused_outside_Development(string key, string value)
    {
        var values = Ready();
        values[key] = value;

        ExternalServicesGuard.Problems(Config(values), "Staging").Should().ContainSingle().Which.Should().Contain(key);
    }

    [Fact]
    public void EnsureReady_lists_every_problem()
    {
        var act = () => ExternalServicesGuard.EnsureReady(Config(new() { ["Otp:TestMode"] = "true" }), "Production");

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("Sms:BaseUrl").And.Contain("ConnectionStrings:Redis").And.Contain("Otp:TestMode");
    }

    [Theory]
    [InlineData("10.10.0.0/33")]
    [InlineData("not-a-network")]
    [InlineData("0.0.0.0/0")]
    public void Bad_or_open_allowed_network_is_refused(string network)
    {
        var values = Ready();
        values["IpRestriction:AllowedNetworks:0"] = network;

        ExternalServicesGuard.Problems(Config(values), "Production").Should().ContainSingle()
            .Which.Should().Contain(network);
    }
}
