using OmidBank.AdminPanel.Core.Domain.Common;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Persistence;

/// <summary>
/// Template: the domain objects a repository inserted or updated in this scope. EF tracks the entities, not the
/// domain objects, so repositories register their aggregates here and the unit of work takes their events after saving.
/// </summary>
public sealed class AggregateTracker
{
    private readonly HashSet<IHasDomainEvents> _aggregates = new(ReferenceEqualityComparer.Instance);

    public void Track(IHasDomainEvents aggregate) => _aggregates.Add(aggregate);

    /// <summary>Every pending event, in the order raised per aggregate; the aggregates' lists are cleared.</summary>
    public IReadOnlyList<IDomainEvent> TakeEvents()
    {
        var events = _aggregates.SelectMany(aggregate => aggregate.DomainEvents).ToList();
        foreach (var aggregate in _aggregates)
            aggregate.ClearDomainEvents();
        _aggregates.Clear();
        return events;
    }
}
