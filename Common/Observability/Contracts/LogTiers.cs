// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی) برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.Contracts;

public static class LogTiers
{
    private const string Key = "log.tier";

    public static IDisposable? Gold(this ILogger logger, params (string key, object? value)[] states) =>
        logger.MakeTierScope("gold", states);

    public static IDisposable? Silver(this ILogger logger, params (string key, object? value)[] states) =>
        logger.MakeTierScope("silver", states);

    public static IDisposable? Bronze(this ILogger logger, params (string key, object? value)[] states) =>
        logger.MakeTierScope("bronze", states);

    public static IDisposable? WithTier(this ILogger logger, ELogTiers logTier, params (string key, object? value)[] states) =>
        logTier switch
        {
            ELogTiers.Silver => logger.Silver(states),
            ELogTiers.Bronze => logger.Bronze(states),
            ELogTiers.Gold => logger.Gold(),
            _ => throw new ArgumentOutOfRangeException(nameof(logTier), logTier, null)
        };

    private static IDisposable? MakeTierScope(this ILogger logger, string tier, params (string key, object? value)[] states)
    {
        var list = new List<KeyValuePair<string, object?>>(states.Length + 1);
        foreach (var (key, value) in states)
            list.Add(new KeyValuePair<string, object?>(key, value));
        list.Add(new KeyValuePair<string, object?>(Key, tier));
        return logger.BeginScope(list);
    }
}
