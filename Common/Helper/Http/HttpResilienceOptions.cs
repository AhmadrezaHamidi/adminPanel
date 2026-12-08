namespace OmidBank.Common.Helper.Http;

public class HttpResilienceOptions
{
    public const string SectionName = "HttpResilience";

    public int TimeoutSeconds { get; set; } = 10;
    public int RetryCount { get; set; } = 2;
    public int RetryBackoffSeconds { get; set; } = 1;
    /// <summary>Max concurrent TCP connections per destination host (SocketsHttpHandler pool).</summary>
    public int MaxConnectionsPerServer { get; set; } = 100;
    /// <summary>How long a pooled connection may live before DNS-aware recycle.</summary>
    public int PooledConnectionLifetimeMinutes { get; set; } = 2;
    public CircuitBreakerOptions CircuitBreaker { get; set; } = new();
}
