#nullable enable
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.Contracts;

public static class LogTiers
{
    private const string Key = "log.tier";
    // public static IDisposable? Gold(this ILogger logger, params KeyValuePair<string, object>[] states) => logger.MakeTierScope("gold", states);
    // public static IDisposable? Silver(this ILogger logger, params KeyValuePair<string, object>[] states) => logger.MakeTierScope("silver", states);
    // public static IDisposable? Bronze(this ILogger logger, params KeyValuePair<string, object>[] states) => logger.MakeTierScope("bronze", states);

    public static IDisposable? Gold(this ILogger logger, params (string key, object? value)[] states) => logger.MakeTierScope("gold", states);
    public static IDisposable? Silver(this ILogger logger, params (string key, object? value)[] states) => logger.MakeTierScope("silver", states);
    public static IDisposable? Bronze(this ILogger logger, params (string key, object? value)[] states) => logger.MakeTierScope("bronze", states);

    public static IDisposable? WithTier(this ILogger logger, ELogTiers logTier, params (string key, object? value)[] states)
    {
        return logTier switch
        {
            ELogTiers.Silver => logger.Silver(states),
            ELogTiers.Bronze => logger.Bronze(states),
            ELogTiers.Gold => logger.Gold(),
            _ => throw new ArgumentOutOfRangeException(nameof(logTier), logTier, null)
        };
    }

    // private static IDisposable? MakeTierScope(this ILogger logger, string tier, params KeyValuePair<string, object>[] states)
    // {
    //     var scopeState = new List<KeyValuePair<string, object?>>( states.Length + 1 );
    //     if (states is { Length: > 0 }) 
    //         scopeState.AddRange(states!);
    //     scopeState.Add(new KeyValuePair<string, object?>(Key, tier));
    //     return logger.BeginScope(scopeState);
    // }
    
    private static IDisposable? MakeTierScope(this ILogger logger, string tier, params (string key, object? value)[] states)
    {
        var scopeState = new List<KeyValuePair<string, object?>>(states.Length + 1);
        foreach (var (k, v) in states)
            scopeState.Add(new KeyValuePair<string, object?>(k, v));

        scopeState.Add(new KeyValuePair<string, object?>(Key, tier));
        return logger.BeginScope(scopeState);
    }
}