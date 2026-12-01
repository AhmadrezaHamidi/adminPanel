namespace OmidBank.Common.Helper.Http;

public class HttpResilienceOptions
{
    public const string SectionName = "HttpResilience";

    public int TimeoutSeconds { get; set; } = 10;
    public int RetryCount { get; set; } = 2;
    public int RetryBackoffSeconds { get; set; } = 1;
    public CircuitBreakerOptions CircuitBreaker { get; set; } = new();
}

public class CircuitBreakerOptions
{
    public int SamplingDurationSeconds { get; set; } = 30;
    public double FailureRatio { get; set; } = 0.5;
    public int MinimumThroughput { get; set; } = 5;
    public int BreakDurationSeconds { get; set; } = 15;
}
