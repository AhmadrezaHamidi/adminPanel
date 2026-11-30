using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using OmidBank.Common.Cache.Abstraction;
using OmidBank.Common.Cache.Service;
using OmidBank.Common.Idempotency;
using OmidBank.Common.Models.Read.Results;
using StackExchange.Redis;

namespace OmidBank.Common.UnitTest;

public sealed class IdempotencyGuardTests
{
    private const string Scope = "transfer";
    private const string Key = "key-1";
    private static readonly string Fingerprint = IdempotencyGuard.Fingerprint("payload");

    private readonly ICacheService _cache = new CacheService(
        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
        NullLogger<CacheService>.Instance,
        []);

    private IdempotencyGuard Guard => new(_cache);

    [Fact]
    public async Task First_call_starts_and_a_repeat_while_running_is_in_progress()
    {
        (await Guard.BeginAsync(Scope, Key, Fingerprint)).State.Should().Be(EIdempotencyState.Started);
        (await Guard.BeginAsync(Scope, Key, Fingerprint)).State.Should().Be(EIdempotencyState.InProgress);
    }

    [Fact]
    public async Task Completed_call_is_replayed_with_the_stored_outcome()
    {
        await Guard.BeginAsync(Scope, Key, Fingerprint);
        await Guard.CompleteAsync(Scope, Key, new IdempotencyEntry { Fingerprint = Fingerprint, StatusCode = 201, Body = "{}" });

        var repeat = await Guard.BeginAsync(Scope, Key, Fingerprint);

        repeat.State.Should().Be(EIdempotencyState.Replay);
        repeat.Entry!.StatusCode.Should().Be(201);
        repeat.Entry.Body.Should().Be("{}");
        repeat.Entry.Completed.Should().BeTrue();
    }

    [Fact]
    public async Task Same_key_with_other_content_is_a_conflict_before_and_after_completion()
    {
        var other = IdempotencyGuard.Fingerprint("other");
        await Guard.BeginAsync(Scope, Key, Fingerprint);
        (await Guard.BeginAsync(Scope, Key, other)).State.Should().Be(EIdempotencyState.Conflict);

        await Guard.CompleteAsync(Scope, Key, new IdempotencyEntry { Fingerprint = Fingerprint });
        (await Guard.BeginAsync(Scope, Key, other)).State.Should().Be(EIdempotencyState.Conflict);
    }

    [Fact]
    public async Task Abandoned_key_can_start_again()
    {
        await Guard.BeginAsync(Scope, Key, Fingerprint);
        await Guard.AbandonAsync(Scope, Key);

        (await Guard.BeginAsync(Scope, Key, Fingerprint)).State.Should().Be(EIdempotencyState.Started);
    }

    [Fact]
    public async Task Scopes_do_not_share_keys()
    {
        await Guard.BeginAsync("a", Key, Fingerprint);

        (await Guard.BeginAsync("b", Key, Fingerprint)).State.Should().Be(EIdempotencyState.Started);
    }

    [Fact]
    public async Task Contended_lock_without_a_record_yet_is_in_progress()
    {
        var cache = Substitute.For<ICacheService>();
        cache.ReadAsync<IdempotencyEntry>(Arg.Any<string>()).Returns((IdempotencyEntry?)null);
        cache.TryWriteIfNotExistsAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int>()).Returns(false);

        (await new IdempotencyGuard(cache).BeginAsync(Scope, Key, Fingerprint)).State
            .Should().Be(EIdempotencyState.InProgress);
    }

    [Fact]
    public async Task Contended_lock_is_classified_by_the_record_that_appeared()
    {
        var cache = Substitute.For<ICacheService>();
        cache.ReadAsync<IdempotencyEntry>(Arg.Any<string>())
            .Returns(
                (IdempotencyEntry?)null,
                new IdempotencyEntry { Fingerprint = Fingerprint, Completed = true, StatusCode = 200 });
        cache.TryWriteIfNotExistsAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int>()).Returns(false);

        (await new IdempotencyGuard(cache).BeginAsync(Scope, Key, Fingerprint)).State
            .Should().Be(EIdempotencyState.Replay);
    }

    [Theory]
    [InlineData("", "k")]
    [InlineData("s", " ")]
    public async Task Blank_scope_or_key_is_rejected(string scope, string key)
    {
        var act = () => Guard.BeginAsync(scope, key, Fingerprint);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Execute_runs_once_and_replays_the_successful_result()
    {
        var calls = 0;
        Task<Result<int>> Operation()
        {
            calls++;
            return Task.FromResult(Result<int>.Success(42));
        }

        var first = await Guard.ExecuteAsync(Scope, Key, Fingerprint, Operation);
        var second = await Guard.ExecuteAsync(Scope, Key, Fingerprint, Operation);

        calls.Should().Be(1);
        first.Data.Should().Be(42);
        second.IsSuccess.Should().BeTrue();
        second.Data.Should().Be(42);
    }

    [Fact]
    public async Task Execute_releases_the_key_when_the_result_is_a_failure()
    {
        var calls = 0;
        Task<Result<int>> Operation()
        {
            calls++;
            return Task.FromResult(calls == 1
                ? Result<int>.Failure(EErrorCategory.Business, "nope", "failed")
                : Result<int>.Success(7));
        }

        var first = await Guard.ExecuteAsync(Scope, Key, Fingerprint, Operation);
        var second = await Guard.ExecuteAsync(Scope, Key, Fingerprint, Operation);

        first.IsSuccess.Should().BeFalse();
        second.Data.Should().Be(7);
        calls.Should().Be(2);
    }

    [Fact]
    public async Task Execute_keeps_the_key_claimed_when_the_operation_throws()
    {
        var act = () => Guard.ExecuteAsync<int>(Scope, Key, Fingerprint, () => throw new TimeoutException());
        await act.Should().ThrowAsync<TimeoutException>();

        var repeat = await Guard.ExecuteAsync(Scope, Key, Fingerprint, () => Task.FromResult(Result<int>.Success(1)));

        repeat.Error!.Code.Should().Be(IdempotencyGuard.InProgressCode);
    }

    [Fact]
    public async Task Execute_reports_a_reused_key_as_a_validation_failure()
    {
        await Guard.ExecuteAsync(Scope, Key, Fingerprint, () => Task.FromResult(Result<int>.Success(1)));

        var reused = await Guard.ExecuteAsync(
            Scope, Key, IdempotencyGuard.Fingerprint("other"), () => Task.FromResult(Result<int>.Success(2)));

        reused.Error!.Code.Should().Be(IdempotencyGuard.KeyReusedCode);
        reused.Error.Category.Should().Be(EErrorCategory.Validation);
    }

    [Fact]
    public async Task Completed_outcome_lives_for_the_requested_time_or_the_default()
    {
        var cache = Substitute.For<ICacheService>();
        var guard = new IdempotencyGuard(cache);

        await guard.CompleteAsync(Scope, "short", new IdempotencyEntry(), 30);
        await guard.CompleteAsync(Scope, "default", new IdempotencyEntry());

        await cache.Received(1).WriteAsync(Arg.Any<string>(), Arg.Any<object>(), 30);
        await cache.Received(1).WriteAsync(Arg.Any<string>(), Arg.Any<object>(), IdempotencyOptions.ResultSeconds);
    }

    [Fact]
    public void Fingerprint_is_stable_and_content_sensitive()
    {
        IdempotencyGuard.Fingerprint("a").Should().Be(IdempotencyGuard.Fingerprint("a"));
        IdempotencyGuard.Fingerprint("a").Should().NotBe(IdempotencyGuard.Fingerprint("b"));
    }

    [Fact]
    public async Task Cache_removal_also_deletes_the_raw_redis_key()
    {
        var redis = Substitute.For<IConnectionMultiplexer>();
        var db = Substitute.For<IDatabase>();
        redis.GetDatabase(Arg.Any<int>(), Arg.Any<object>()).Returns(db);
        var cache = new CacheService(
            new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
            NullLogger<CacheService>.Instance,
            [redis]);

        await cache.RemoveAsync("lock-key");
        cache.Remove("other-key");

        await db.Received(1).KeyDeleteAsync("lock-key", Arg.Any<CommandFlags>());
        db.Received(1).KeyDelete("other-key", Arg.Any<CommandFlags>());
    }
}
