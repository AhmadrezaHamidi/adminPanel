namespace OmidBank.Common.Helper.Http;

public class CircuitBreakerOptions
{
    public int SamplingDurationSeconds { get; set; } = 30;
    public double FailureRatio { get; set; } = 0.5;
    public int MinimumThroughput { get; set; } = 5;
    public int BreakDurationSeconds { get; set; } = 15;
}
