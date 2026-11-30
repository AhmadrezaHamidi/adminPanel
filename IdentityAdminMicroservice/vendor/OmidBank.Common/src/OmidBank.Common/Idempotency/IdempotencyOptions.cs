namespace OmidBank.Common.Idempotency;

public static class IdempotencyOptions
{
    /// <summary>Header a client sends to name a request. Optional: without it the request runs as usual.</summary>
    public const string HeaderName = "Idempotency-Key";

    /// <summary>Longest key accepted, so a header cannot be used to fill the cache with large keys.</summary>
    public const int MaxKeyLength = 128;

    /// <summary>How long a claimed key blocks repeats while the first call is still running.</summary>
    public const int InProgressSeconds = 60;

    /// <summary>How long a finished outcome is replayed.</summary>
    public const int ResultSeconds = 24 * 60 * 60;
}
