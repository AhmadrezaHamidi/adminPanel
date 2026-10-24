using FacilityManagement.Domain.Events;

namespace FacilityManagement.Domain.Entity;

/// <summary>
/// پایهٔ Entityهایی که رویداد دامین می‌دهند. Entityها ساده می‌مانند؛ فقط Rules (در همین اسمبلی) با Raise رویداد ثبت می‌کند.
/// EF فقط Propertyها را Map می‌کند؛ فهرست رویدادها ستون ندارد. رویدادها هنگام UnitOfWork.SaveChangesAsync
/// (پیش از ذخیره، در همان تراکنش) به Handlerها می‌رسند.
/// </summary>
public abstract class DomainEntity
{
    private readonly List<IDomainEvent> _events = new List<IDomainEvent>();

    internal void Raise(IDomainEvent @event) => _events.Add(@event);

    public IReadOnlyList<IDomainEvent> DrainEvents()
    {
        var drained = _events.ToArray();
        _events.Clear();
        return drained;
    }
}
