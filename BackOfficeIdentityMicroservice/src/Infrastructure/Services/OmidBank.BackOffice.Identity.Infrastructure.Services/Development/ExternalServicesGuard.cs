using Microsoft.Extensions.Configuration;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Development;

/// <summary>
/// Every environment except Development runs the real SMS and Shahkar, with Redis and SQL Server. The Host calls
/// <see cref="EnsureReady"/> at start: a missing or development-only setting stops the service with the full list,
/// so Stage/Production can never run with a mock, a fixed login code or the development seed.
/// The keys are described in docs/README.deploy.fa.md.
/// </summary>
public static class ExternalServicesGuard
{
    public const string DevelopmentEnvironment = "Development";
    public const string ProductionEnvironment = "Production";

    /// <summary>Throws <see cref="InvalidOperationException"/> listing every problem; Development is never checked.</summary>
    public static void EnsureReady(IConfiguration configuration, string environmentName)
    {
        var problems = Problems(configuration, environmentName);
        if (problems.Count > 0)
            throw new InvalidOperationException(
                $"The '{environmentName}' configuration is not ready (see docs/README.deploy.fa.md):{Environment.NewLine}- "
                + string.Join($"{Environment.NewLine}- ", problems));
    }

    public static IReadOnlyList<string> Problems(IConfiguration configuration, string environmentName)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (string.Equals(environmentName, DevelopmentEnvironment, StringComparison.OrdinalIgnoreCase))
            return [];

        var problems = new List<string>();
        void Require(string key)
        {
            if (string.IsNullOrWhiteSpace(configuration[key]))
                problems.Add($"{key} is empty.");
        }

        Require("ConnectionStrings:DefaultConnection");
        Require("ConnectionStrings:Redis");
        Require("Sms:BaseUrl");

        var shahkarEnabled = configuration.GetValue("PanelUsers:ShahkarEnabled", true);
        if (shahkarEnabled)
            Require("Shahkar:BaseUrl");
        else if (string.Equals(environmentName, ProductionEnvironment, StringComparison.OrdinalIgnoreCase))
            problems.Add("PanelUsers:ShahkarEnabled is false; Production must check mobile and national code with Shahkar.");

        // Login review item 1: the panel only from the bank's networks / VPN, checked in the service too.
        var networks = configuration.GetSection("IpRestriction:AllowedNetworks").Get<string[]>() ?? [];
        if (networks.All(string.IsNullOrWhiteSpace))
            problems.Add("IpRestriction:AllowedNetworks is empty; list the bank's networks and the VPN pool (CIDR).");
        foreach (var network in networks.Where(n => !string.IsNullOrWhiteSpace(n)))
        {
            if (!System.Net.IPNetwork.TryParse(network.Trim(), out var parsed))
                problems.Add($"IpRestriction:AllowedNetworks has '{network}', which is not a CIDR such as 10.10.0.0/16.");
            else if (parsed.PrefixLength == 0)
                problems.Add($"IpRestriction:AllowedNetworks has '{network}', which allows every address.");
        }

        // Old switch for the fixed code 123456; now only Development has it (DevelopmentMocks).
        if (configuration.GetValue<bool>("Otp:TestMode"))
            problems.Add("Otp:TestMode is true; the fixed login code exists only in Development.");

        // The Development section only works in Development; set outside it, it is a mistake or a leaked password.
        foreach (var key in new[] { "Development:ApplyMigrations", "Development:SeedData", "Development:UseMocks" })
            if (configuration.GetValue<bool>(key))
                problems.Add($"{key} is true; it is for Development only.");
        if (!string.IsNullOrEmpty(configuration["Development:AdminPassword"]))
            problems.Add("Development:AdminPassword is set; remove it (no seed runs outside Development, see docs/README.deploy.fa.md section 6).");

        return problems;
    }
}
