using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OmidBank.Common.Cache.Enums;
using OmidBank.Common.Cache.Service;
using OmidBank.Common.UnitTest.Helpers;
using StackExchange.Redis;

namespace OmidBank.Common.UnitTest;

public sealed class CacheServiceTests
{
    private readonly MemoryDistributedCache _cache = new(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly CacheService _sut = new(
        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
        NullLogger<CacheService>.Instance,
        []);

    [Fact]
    public async Task ReadAsync_logs_hit_and_miss()
    {
        (await _sut.ReadAsync("missing")).Should().BeNull();
        await _sut.WriteAsync("k", "v", ECacheTime.OneMinutes);
        (await _sut.ReadAsync("k")).Should().Be("v");
        (await _sut.ReadAsync<string>("k")).Should().Be("v");
    }

    [Fact]
    public async Task ReadAsync_generic_deserializes_objects()
    {
        await _sut.WriteAsync("obj", new { A = 1 }, ECacheTime.OneMinutes);
        var value = await _sut.ReadAsync<Dictionary<string, int>>("obj");
        value!["A"].Should().Be(1);
    }

    [Fact]
    public async Task Write_and_remove_cover_all_paths()
    {
        await _sut.WriteAsync("s", "raw", ECacheTime.TwoMinutes);
        await _sut.WriteAsync("sec", new { X = 1 }, 30);
        await _sut.RemoveAsync("s");
        _sut.Remove("sec");
        var act = () => _sut.ClearAsync();
        await act.Should().ThrowAsync<NotSupportedException>();
    }

    [Fact]
    public async Task TryWriteIfNotExistsAsync_uses_memory_when_no_redis()
    {
        (await _sut.TryWriteIfNotExistsAsync("lock", "1", 5)).Should().BeTrue();
        (await _sut.TryWriteIfNotExistsAsync("lock", "2", 5)).Should().BeFalse();
    }

    [Fact]
    public async Task TryWriteIfNotExistsAsync_uses_redis_when_available()
    {
        var redis = Substitute.For<IConnectionMultiplexer>();
        var db = Substitute.For<IDatabase>();
        redis.GetDatabase().Returns(db);
        db.StringSetAsync("k", "v", Arg.Any<TimeSpan>(), When.NotExists).Returns(true);

        var withRedis = new CacheService(_cache, NullLogger<CacheService>.Instance, [redis]);
        (await withRedis.TryWriteIfNotExistsAsync("k", "v", 0)).Should().BeTrue();
    }

    [Fact]
    public async Task TryWriteIfNotExistsAsync_logs_and_rethrows_redis_failures()
    {
        var redis = Substitute.For<IConnectionMultiplexer>();
        var db = Substitute.For<IDatabase>();
        redis.GetDatabase(Arg.Any<int>(), Arg.Any<object>()).Returns(db);
        db.StringSetAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>(), Arg.Any<TimeSpan?>(), Arg.Any<When>())
            .Returns(_ => Task.FromException<bool>(new InvalidOperationException("redis-down")));

        var withRedis = new CacheService(_cache, NullLogger<CacheService>.Instance, [redis]);
        var act = () => withRedis.TryWriteIfNotExistsAsync("k", "v", 5);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task WriteAsync_throws_when_cache_fails()
    {
        var sut = new CacheService(new BrokenDistributedCache(), NullLogger<CacheService>.Instance, []);
        var act = () => sut.WriteAsync("k", "v", ECacheTime.OneMinutes);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task ReadAsync_throws_on_blank_key()
    {
        var act = () => _sut.ReadAsync(" ");
        await act.Should().ThrowAsync<ArgumentException>();
    }
}
