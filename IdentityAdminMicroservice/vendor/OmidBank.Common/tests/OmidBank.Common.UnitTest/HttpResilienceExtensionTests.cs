using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Helper.Http;

namespace OmidBank.Common.UnitTest;

public sealed class HttpResilienceExtensionTests
{
    [Fact]
    public void AddHttpHelper_registers_typed_client_with_resilience()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{HttpResilienceOptions.SectionName}:TimeoutSeconds"] = "5",
                [$"{HttpResilienceOptions.SectionName}:RetryCount"] = "1",
                [$"{HttpResilienceOptions.SectionName}:RetryBackoffSeconds"] = "2",
                [$"{HttpResilienceOptions.SectionName}:CircuitBreaker:SamplingDurationSeconds"] = "10",
                [$"{HttpResilienceOptions.SectionName}:CircuitBreaker:FailureRatio"] = "0.2",
                [$"{HttpResilienceOptions.SectionName}:CircuitBreaker:MinimumThroughput"] = "2",
                [$"{HttpResilienceOptions.SectionName}:CircuitBreaker:BreakDurationSeconds"] = "3"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddHttpHelper(config);
        using var provider = services.BuildServiceProvider();

        var helper = provider.GetRequiredService<IHttpHelper>();
        helper.Should().BeOfType<HttpHelper>();
        HttpResilienceOptions.SectionName.Should().Be("HttpResilience");
    }
}
