using FacilityService.Domain.Events;

namespace FacilityService.Domain.Entity.Common;

/// <summary>
/// ریشهٔ Aggregate که رویدادهای دامین را جمع می‌کند. EF فقط Propertyها را Map می‌کند؛ فهرست رویدادها ستون ندارد.
/// رویدادها هنگام SaveChanges (پیش از ذخیره، در همان تراکنش) به Handlerها می‌رسند.
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _events = [];

    protected void Raise(IDomainEvent @event) => _events.Add(@event);

    public IReadOnlyList<IDomainEvent> DrainEvents()
    {
        var drained = _events.ToArray();
        _events.Clear();
        return drained;
    }
}
