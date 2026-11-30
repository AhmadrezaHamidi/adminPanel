namespace OmidBank.AdminPanel.Core.Domain.Common;

/// <summary>Template: something that happened in an aggregate, published after the change is saved.</summary>
public interface IDomainEvent
{
    DateTime OccurredAt { get; }
}

/// <summary>
/// Template: an aggregate that raises events. The unit of work reads <see cref="DomainEvents"/> after a successful
/// <c>SaveChanges</c>, clears them and publishes them; nothing is published when the save fails.
/// </summary>
public interface IHasDomainEvents
{
    IReadOnlyList<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}

/// <summary>Template: the event list an aggregate keeps (composition, so the common <c>AggregateRoot</c> stays as it is).</summary>
public sealed class DomainEvents
{
    private readonly List<IDomainEvent> _items = [];

    public IReadOnlyList<IDomainEvent> Items => _items;

    public void Raise(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _items.Add(domainEvent);
    }

    public void Clear() => _items.Clear();
}
