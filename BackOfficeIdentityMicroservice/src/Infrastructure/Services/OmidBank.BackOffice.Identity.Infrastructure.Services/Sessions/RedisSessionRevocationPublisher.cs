using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelSessions.Abstractions;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Sessions.Options;
using StackExchange.Redis;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Sessions;

/// <summary>Redis Pub/Sub؛ بدنهٔ پیام فقط شناسهٔ کاربر است (نه توکن).</summary>
public sealed class RedisSessionRevocationPublisher(IConnectionMultiplexer redis, IOptions<SessionRevocationOptions> options)
    : ISessionRevocationPublisher
{
    public Task PublishAsync(Guid panelUserId, CancellationToken ct) =>
        redis.GetSubscriber().PublishAsync(RedisChannel.Literal(options.Value.Channel), panelUserId.ToString());
}

/// <summary>بدون Redis (Development، تک‌نمونه): کاری نمی‌کند.</summary>
public sealed class NoSessionRevocationPublisher : ISessionRevocationPublisher
{
    public Task PublishAsync(Guid panelUserId, CancellationToken ct) => Task.CompletedTask;
}
