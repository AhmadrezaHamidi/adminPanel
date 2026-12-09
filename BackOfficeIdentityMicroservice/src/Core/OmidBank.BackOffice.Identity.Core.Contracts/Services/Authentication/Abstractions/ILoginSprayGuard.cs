namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

/// <summary>
/// Password spraying (one IP, many user names): the guard remembers which different user names failed from an IP in
/// the last <see cref="Options.LoginOptions.SprayWindowMinutes"/> minutes. Stage/prod count in Redis (shared by every
/// instance); Development counts in memory. If the store is down the guard lets the login through (never blocks on its own failure).
/// </summary>
public interface ILoginSprayGuard
{
    /// <summary>True when this IP already failed for <see cref="Options.LoginOptions.SprayMaxUserNames"/> different user names.</summary>
    Task<bool> IsLockedAsync(string? ipAddress, CancellationToken ct);

    /// <summary>A wrong password / unknown user for <paramref name="normalizedUserName"/> from this IP (only a hash is stored).</summary>
    Task RecordFailureAsync(string? ipAddress, string normalizedUserName, CancellationToken ct);
}
