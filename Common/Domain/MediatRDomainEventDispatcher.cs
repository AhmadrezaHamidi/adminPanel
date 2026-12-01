using MediatR;
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Domain;

/// <summary>
/// Template: publishes each event as <see cref="DomainEventNotification{TEvent}"/>. The change is already saved, so a
/// failing handler is logged and does not fail the request.
/// </summary>
public sealed class MediatRDomainEventDispatcher(IPublisher publisher, ILogger<MediatRDomainEventDispatcher> logger)
    : IDomainEventDispatcher
{
    public async Task DispatchAsync(IReadOnlyList<IDomainEvent> events, CancellationToken ct)
    {
        foreach (var domainEvent in events)
        {
            var notification = (INotification)Activator.CreateInstance(
                typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType()), domainEvent)!;
            try
            {
                await publisher.Publish(notification, ct);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Domain event {EventType} handler failed", domainEvent.GetType().Name);
            }
        }
    }
}
