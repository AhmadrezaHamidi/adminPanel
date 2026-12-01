namespace OmidBank.Common.Domain;

/// <summary>Template: publishes the events of the aggregates a unit of work saved. Called only after a successful save.</summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IReadOnlyList<IDomainEvent> events, CancellationToken ct);
}
