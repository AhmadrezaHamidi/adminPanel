using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.UnitTest.Infrastructure;

/// <summary>Login review item 1: the panel answers only the bank's networks and the VPN.</summary>
public class IpAllowlistTests
{
    private static readonly string[] Bank = ["10.10.0.0/16", "192.168.50.0/24"];

    private static async Task<(int Status, bool Reached)> SendAsync(string? ip, string path, params string[] networks)
    {
        var reached = false;
        var middleware = new IpAllowlistMiddleware(_ =>
            {
                reached = true;
                return Task.CompletedTask;
            },
            Options.Create(new IpAllowlistOptions { AllowedNetworks = networks }),
            NullLogger<IpAllowlistMiddleware>.Instance);
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = ip is null ? null : IPAddress.Parse(ip);
        context.Request.Path = path;

        await middleware.InvokeAsync(context);
        return (context.Response.StatusCode, reached);
    }

    [Theory]
    [InlineData("10.10.4.7")]
    [InlineData("192.168.50.200")]
    [InlineData("::ffff:10.10.4.7")]
    public async Task Address_in_an_allowed_network_passes(string ip) =>
        (await SendAsync(ip, "/api/v1/authentication/captcha", Bank)).Reached.Should().BeTrue();

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("10.11.0.1")]
    [InlineData("192.168.51.1")]
    public async Task Other_address_gets_403_and_goes_no_further(string ip)
    {
        var (status, reached) = await SendAsync(ip, "/api/v1/authentication/login", Bank);

        status.Should().Be(StatusCodes.Status403Forbidden);
        reached.Should().BeFalse();
    }

    [Fact]
    public async Task Health_probes_stay_open() =>
        (await SendAsync("8.8.8.8", "/health/ready", Bank)).Reached.Should().BeTrue();

    [Fact]
    public async Task No_network_means_no_restriction() =>
        (await SendAsync("8.8.8.8", "/api/v1/roles")).Reached.Should().BeTrue();

    [Fact]
    public async Task Request_without_an_address_is_not_checked() =>
        (await SendAsync(null, "/api/v1/roles", Bank)).Reached.Should().BeTrue();

    [Fact]
    public void Bad_network_throws_at_start() =>
        FluentActions.Invoking(() => IpAllowlistMiddleware.Parse(["10.0.0.0/40"])).Should().Throw<FormatException>();
}
