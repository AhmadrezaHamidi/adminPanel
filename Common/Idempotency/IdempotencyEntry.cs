namespace OmidBank.Common.Idempotency;

/// <summary>What the guard remembers about one key.</summary>
public sealed record IdempotencyEntry
{
    public string Fingerprint { get; init; } = string.Empty;

    public bool Completed { get; init; }

    /// <summary>HTTP status of the stored outcome. Zero when the outcome is not an HTTP response.</summary>
    public int StatusCode { get; init; }

    public string? ContentType { get; init; }

    public string? Body { get; init; }
}
