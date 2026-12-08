using System.Net;
using StackExchange.Redis;

namespace OmidBank.ResourceSample.Tests;

/// <summary>با Redis واقعی: دو نمونه از سرویس یک L2 مشترک دارند و پیام لغو نشست به هر دو می‌رسد.</summary>
public class RedisTests
{
    [RedisFact]
    public async Task Second_instance_reads_the_shared_cache_without_calling_BackOfficeIdentity()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user));
        using var first = new SampleApp(fake, RedisFact.Connection, "a");
        using var second = new SampleApp(fake, RedisFact.Connection, "a");

        Assert.Equal(HttpStatusCode.OK, (await first.ClientWith(token).GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await second.ClientWith(token).GetAsync("api/v1/me")).StatusCode);

        Assert.Equal(1, fake.Calls);
    }

    [RedisFact]
    public async Task Revocation_published_on_Redis_reaches_every_instance()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user));
        var channel = Guid.NewGuid().ToString("N");
        using var first = new SampleApp(fake, RedisFact.Connection, channel);
        using var second = new SampleApp(fake, RedisFact.Connection, channel);
        await first.ClientWith(token).GetAsync("api/v1/me");
        await second.ClientWith(token).GetAsync("api/v1/me");
        Assert.Equal(1, fake.Calls);

        // کاری که BackOfficeIdentity بعد از خروج یا غیرفعال‌سازی می‌کند.
        fake.Deny(token);
        await using (var redis = await ConnectionMultiplexer.ConnectAsync(RedisFact.Connection!))
            await redis.GetSubscriber().PublishAsync(RedisChannel.Literal($"test:revoked:{channel}"), user.ToString());
        await Task.Delay(500);

        Assert.Equal(HttpStatusCode.Unauthorized, (await first.ClientWith(token).GetAsync("api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.ClientWith(token).GetAsync("api/v1/me")).StatusCode);
    }

    [RedisFact]
    public async Task Raw_token_is_never_written_to_Redis()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user));
        using var app = new SampleApp(fake, RedisFact.Connection, "raw");
        await app.ClientWith(token).GetAsync("api/v1/me");

        await using var redis = await ConnectionMultiplexer.ConnectAsync(RedisFact.Connection! + ",allowAdmin=true");
        var server = redis.GetServer(redis.GetEndPoints()[0]);
        await foreach (var key in server.KeysAsync(pattern: "*"))
        {
            Assert.DoesNotContain(token, key.ToString());
            var type = await redis.GetDatabase().KeyTypeAsync(key);
            if (type == RedisType.Hash)
                foreach (var entry in await redis.GetDatabase().HashGetAllAsync(key))
                    Assert.DoesNotContain(token, entry.Value.ToString());
        }
    }
}

internal static class RedisFact
{
    public static string? Connection => RedisFactAttribute.Connection;
}
