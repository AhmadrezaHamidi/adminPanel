using OmidBank.Common.Models.Read.Results;

namespace OmidBank.Common.Idempotency;

/// <summary>
/// Makes one logical operation run once even when the caller sends it several times (a retry after a
/// timeout, a double click, a redelivered message). The caller names the operation with a key; the guard
/// remembers the first outcome and hands it back for every repeat.
/// </summary>
public interface IIdempotencyGuard
{
    /// <summary>
    /// Claims <paramref name="key"/> inside <paramref name="scope"/>. <see cref="EIdempotencyState.Started"/> means the
    /// caller owns the operation and must finish it with <see cref="CompleteAsync"/> or <see cref="AbandonAsync"/>.
    /// </summary>
    /// <param name="scope">What the key is unique within: normally the operation plus the caller.</param>
    /// <param name="key">The caller's own identifier for the operation.</param>
    /// <param name="fingerprint">Hash of the request content. The same key with other content is a conflict.</param>
    Task<IdempotencyBegin> BeginAsync(string scope, string key, string fingerprint);

    /// <summary>
    /// Stores the outcome so later calls with the same key get it back for <paramref name="resultSeconds"/>
    /// (<see cref="IdempotencyOptions.ResultSeconds"/> when omitted).
    /// </summary>
    Task CompleteAsync(string scope, string key, IdempotencyEntry completed, int? resultSeconds = null);

    /// <summary>Releases a claim whose operation definitely did not happen, so the caller may try again.</summary>
    Task AbandonAsync(string scope, string key);

    /// <summary>
    /// Runs <paramref name="operation"/> once per key. A successful result is stored and replayed. A failed
    /// result releases the key so the caller can fix the request and retry. An exception leaves the key
    /// claimed until it expires, because the operation may have taken effect before it threw.
    /// <paramref name="resultSeconds"/> bounds how long a stored result is replayed: keep it as short as the
    /// window in which a genuine retry can arrive.
    /// </summary>
    Task<Result<TData>> ExecuteAsync<TData>(
        string scope,
        string key,
        string fingerprint,
        Func<Task<Result<TData>>> operation,
        int? resultSeconds = null);
}
