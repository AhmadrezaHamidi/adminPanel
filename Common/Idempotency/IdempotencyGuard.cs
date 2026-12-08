using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using OmidBank.Common.Cache.Abstraction;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.Common.Idempotency;

/// <summary>
/// Cache-backed <see cref="IIdempotencyGuard"/>. Two entries per key:
/// a short-lived lock that decides who runs the operation, and a record that holds the request fingerprint
/// and, once finished, the outcome. The lock is a single atomic set-if-absent, so of two simultaneous calls
/// exactly one starts.
/// </summary>
public sealed class IdempotencyGuard(ICacheService cache) : IIdempotencyGuard
{
    public const string InProgressCode = "Idempotency-InProgress";
    public const string KeyReusedCode = "Idempotency-KeyReused";

    private const string InProgressMessage = "A request with this idempotency key is still being processed. Retry shortly.";
    private const string KeyReusedMessage = "This idempotency key was already used with a different request.";

    public async Task<IdempotencyBegin> BeginAsync(string scope, string key, string fingerprint)
    {
        var recordKey = RecordKey(scope, key);

        var stored = await cache.ReadAsync<IdempotencyEntry>(recordKey);
        if (stored is not null)
            return Classify(stored, fingerprint);

        if (!await cache.TryWriteIfNotExistsAsync(LockKey(scope, key), "1", IdempotencyOptions.InProgressSeconds))
            return await ClassifyContendedAsync(recordKey, fingerprint);

        await cache.WriteAsync(
            recordKey,
            new IdempotencyEntry { Fingerprint = fingerprint },
            IdempotencyOptions.InProgressSeconds);
        return new IdempotencyBegin(EIdempotencyState.Started);
    }

    public Task CompleteAsync(string scope, string key, IdempotencyEntry completed, int? resultSeconds = null) =>
        cache.WriteAsync(
            RecordKey(scope, key),
            completed with { Completed = true },
            resultSeconds ?? IdempotencyOptions.ResultSeconds);

    public async Task AbandonAsync(string scope, string key)
    {
        await cache.RemoveAsync(RecordKey(scope, key));
        await cache.RemoveAsync(LockKey(scope, key));
    }

    public async Task<Result<TData>> ExecuteAsync<TData>(
        string scope,
        string key,
        string fingerprint,
        Func<Task<Result<TData>>> operation,
        int? resultSeconds = null)
    {
        var begin = await BeginAsync(scope, key, fingerprint);
        switch (begin.State)
        {
            case EIdempotencyState.Replay:
                return JsonConvert.DeserializeObject<Result<TData>>(begin.Entry!.Body!)!;
            case EIdempotencyState.Conflict:
                return Result<TData>.Failure(EErrorCategory.Validation, KeyReusedCode, KeyReusedMessage);
            case EIdempotencyState.InProgress:
                return Result<TData>.Failure(EErrorCategory.Business, InProgressCode, InProgressMessage);
        }

        // An exception from the operation is deliberately not caught: it may have taken effect before it
        // failed, so the key stays claimed until the lock expires instead of inviting a blind retry.
        var result = await operation();
        if (!result.IsSuccess)
        {
            await AbandonAsync(scope, key);
            return result;
        }

        await CompleteAsync(scope, key, new IdempotencyEntry
        {
            Fingerprint = fingerprint,
            StatusCode = 200,
            ContentType = "application/json",
            Body = JsonConvert.SerializeObject(result)
        }, resultSeconds);
        return result;
    }

    /// <summary>Hash of request content, for the fingerprint.</summary>
    public static string Fingerprint(string content) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private static IdempotencyBegin Classify(IdempotencyEntry stored, string fingerprint)
    {
        if (!string.Equals(stored.Fingerprint, fingerprint, StringComparison.Ordinal))
            return new IdempotencyBegin(EIdempotencyState.Conflict, stored);

        return stored.Completed
            ? new IdempotencyBegin(EIdempotencyState.Replay, stored)
            : new IdempotencyBegin(EIdempotencyState.InProgress, stored);
    }

    /// <summary>
    /// The lock is held by someone else. Their record normally exists already; in the instant before it is
    /// written the call is simply reported as in progress.
    /// </summary>
    private async Task<IdempotencyBegin> ClassifyContendedAsync(string recordKey, string fingerprint)
    {
        var stored = await cache.ReadAsync<IdempotencyEntry>(recordKey);
        return stored is null
            ? new IdempotencyBegin(EIdempotencyState.InProgress)
            : Classify(stored, fingerprint);
    }

    private static string RecordKey(string scope, string key) => $"{KeyPrefix(scope, key)}:record";

    private static string LockKey(string scope, string key) => $"{KeyPrefix(scope, key)}:lock";

    private static string KeyPrefix(string scope, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return $"idempotency:{scope}:{Fingerprint(key)}";
    }
}
