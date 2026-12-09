using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Login;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>The spray guard against a real Redis: the counter is shared by two guard instances (= two service instances).</summary>
public sealed class RedisLoginSprayGuardTests : IAsyncLifetime
{
    private readonly RedisContainer _redis = new RedisBuilder().WithImage("redis:7.2").Build();
    private IConnectionMultiplexer _connection = null!;

    public async Task InitializeAsync()
    {
        await _redis.StartAsync();
        _connection = await ConnectionMultiplexer.ConnectAsync(_redis.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
        await _redis.DisposeAsync();
    }

    private RedisLoginSprayGuard Guard(IConnectionMultiplexer? connection = null) =>
        new(connection ?? _connection, Options.Create(new LoginOptions()), NullLogger<RedisLoginSprayGuard>.Instance);

    [Fact]
    public async Task ten_different_names_lock_the_ip_for_every_instance_and_only_hashes_are_stored()
    {
        var first = Guard();
        var second = Guard();

        for (var i = 0; i < 9; i++)
            await first.RecordFailureAsync("203.0.113.7", $"user-{i}", default);
        (await second.IsLockedAsync("203.0.113.7", default)).Should().BeFalse();
        await first.RecordFailureAsync("203.0.113.7", "user-9", default);

        (await second.IsLockedAsync("203.0.113.7", default)).Should().BeTrue();
        (await second.IsLockedAsync("203.0.113.8", default)).Should().BeFalse();

        var members = await _connection.GetDatabase().SetMembersAsync(RedisLoginSprayGuard.Key("203.0.113.7"));
        members.Select(m => m.ToString()).Should().NotContain(name => name.StartsWith("user-"));
        (await _connection.GetDatabase().KeyTimeToLiveAsync(RedisLoginSprayGuard.Key("203.0.113.7")))
            .Should().BeGreaterThan(TimeSpan.Zero).And.BeLessThanOrEqualTo(TimeSpan.FromMinutes(15));
    }

    [Fact]
    public async Task a_dead_redis_never_blocks_the_login()
    {
        var dead = await ConnectionMultiplexer.ConnectAsync(
            new ConfigurationOptions { EndPoints = { "127.0.0.1:1" }, AbortOnConnectFail = false, ConnectTimeout = 200, SyncTimeout = 200, AsyncTimeout = 200 });
        var guard = Guard(dead);

        (await guard.IsLockedAsync("203.0.113.9", default)).Should().BeFalse();
        await guard.Invoking(g => g.RecordFailureAsync("203.0.113.9", "x", default)).Should().NotThrowAsync();
    }
}
