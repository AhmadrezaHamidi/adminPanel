namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// The "IpRestriction" section: the panel answers only clients from these networks (CIDR, e.g. 10.10.0.0/16 for the
/// branches, the VPN pool). Empty = no restriction, allowed only in Development; Stage/Production refuse to start
/// without it. The client IP is the one after the forwarded-headers middleware (ForwardedHeaders:KnownNetworks).
/// </summary>
public sealed class IpAllowlistOptions
{
    public const string SectionName = "IpRestriction";

    public string[] AllowedNetworks { get; set; } = [];
}
