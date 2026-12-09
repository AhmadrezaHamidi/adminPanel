using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using StackExchange.Redis;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Login;

/// <summary>Redis set per IP (<c>admin-panel:spray:{ip}</c>) of user-name hashes; the key expires after the window.</summary>
public sealed class RedisLoginSprayGuard(
    IConnectionMultiplexer redis, IOptions<LoginOptions> options, ILogger<RedisLoginSprayGuard> logger) : ILoginSprayGuard
{
    public async Task<bool> IsLockedAsync(string? ipAddress, CancellationToken ct)
    {
        if (options.Value.SprayMaxUserNames <= 0 || string.IsNullOrWhiteSpace(ipAddress))
            return false;
        try
        {
            var count = await redis.GetDatabase().SetLengthAsync(Key(ipAddress));
            return count >= options.Value.SprayMaxUserNames;
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            logger.LogWarning(exception, "Spray guard: Redis unavailable, login not blocked");
            return false;
        }
    }

    public async Task RecordFailureAsync(string? ipAddress, string normalizedUserName, CancellationToken ct)
    {
        if (options.Value.SprayMaxUserNames <= 0 || string.IsNullOrWhiteSpace(ipAddress))
            return;
        try
        {
            var db = redis.GetDatabase();
            var key = Key(ipAddress);
            await db.SetAddAsync(key, Hash(normalizedUserName));
            await db.KeyExpireAsync(key, options.Value.SprayWindow);
        }
        catch (Exception exception) when (exception is RedisException or TimeoutException)
        {
            logger.LogWarning(exception, "Spray guard: Redis unavailable, failure not counted");
        }
    }

    public static string Key(string ipAddress) => $"admin-panel:spray:{ipAddress}";

    internal static string Hash(string userName) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(userName)));
}
