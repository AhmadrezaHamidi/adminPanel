using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// Login review item 1: the panel only from the bank's networks or the VPN (<see cref="IpAllowlistOptions"/>), on top
/// of Kong's ip-restriction, so a call that reaches the service without Kong is refused too. Any other IP gets 403
/// before anything else runs. /health/* stays open for the orchestrator's probes. A request with no IP (in-process
/// test server) is not checked.
/// </summary>
public sealed class IpAllowlistMiddleware(RequestDelegate next, IOptions<IpAllowlistOptions> options, ILogger<IpAllowlistMiddleware> logger)
{
    private readonly IReadOnlyList<IPNetwork> _networks = Parse(options.Value.AllowedNetworks);

    public async Task InvokeAsync(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress;
        if (ip is null || context.Request.Path.StartsWithSegments("/health") || IsAllowed(ip, _networks))
        {
            await next(context);
            return;
        }

        logger.LogWarning("Request from {Ip} refused: not in IpRestriction:AllowedNetworks ({Path})", ip, context.Request.Path);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
    }

    /// <summary>No network = no restriction. IPv4 addresses that arrive as IPv6 (::ffff:10.1.2.3) are compared as IPv4.</summary>
    public static bool IsAllowed(IPAddress ip, IReadOnlyList<IPNetwork> networks)
    {
        ArgumentNullException.ThrowIfNull(ip);
        if (networks.Count == 0)
            return true;

        var address = ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip;
        return networks.Any(network => network.Contains(address));
    }

    /// <summary>CIDR list; a bad entry throws at start (the guard reports it earlier on Stage/Production).</summary>
    public static IReadOnlyList<IPNetwork> Parse(IEnumerable<string>? networks) =>
        (networks ?? []).Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => IPNetwork.Parse(n.Trim())).ToList();
}
