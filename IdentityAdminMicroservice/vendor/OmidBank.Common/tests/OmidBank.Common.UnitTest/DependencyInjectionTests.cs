using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Cache.Abstraction;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Helper.Http;
using OmidBank.Common.Observability.Grpc;
using OmidBank.Common.Identity;
using OmidBank.Common.Observability.HttpClientHandler;
using NSubstitute;

namespace OmidBank.Common.UnitTest;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void Initialize_registers_core_services_and_scanned_types()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IUserAuthenticator>());
        services.Initialize(config);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IHttpHelper>().Should().NotBeNull();
        provider.GetRequiredService<IEncryption>().Should().NotBeNull();
        provider.GetRequiredService<GrpcLoggingInterceptor>().Should().NotBeNull();
        provider.GetRequiredService<GrpcCryptographyInterceptor>().Should().NotBeNull();
        provider.GetRequiredService<ExternalHttpLoggingHandler>().Should().NotBeNull();
        provider.GetRequiredService<ICacheService>().Should().NotBeNull();
        provider.GetRequiredService<UnAuthorizeResponseHelper>().Should().NotBeNull();
        provider.GetRequiredService<AppAuthorization>().Should().NotBeNull();
    }

    [Fact]
    public void Initialize_does_not_replace_existing_distributed_cache()
    {
        var services = new ServiceCollection();
        services.AddDistributedMemoryCache();
        var before = services.Count(d => d.ServiceType == typeof(Microsoft.Extensions.Caching.Distributed.IDistributedCache));

        services.Initialize(new ConfigurationBuilder().Build());
        var after = services.Count(d => d.ServiceType == typeof(Microsoft.Extensions.Caching.Distributed.IDistributedCache));
        after.Should().Be(before);
    }
}
