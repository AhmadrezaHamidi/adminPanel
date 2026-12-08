namespace OmidBank.Common.Idempotency;

public sealed record IdempotencyBegin(EIdempotencyState State, IdempotencyEntry? Entry = null);
