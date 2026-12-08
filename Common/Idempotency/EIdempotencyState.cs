namespace OmidBank.Common.Idempotency;

public enum EIdempotencyState
{
    /// <summary>First time this key is seen: the caller must perform the operation.</summary>
    Started,

    /// <summary>The operation already finished: answer with the stored outcome.</summary>
    Replay,

    /// <summary>The same operation is running right now.</summary>
    InProgress,

    /// <summary>The key was used before with different request content.</summary>
    Conflict
}
