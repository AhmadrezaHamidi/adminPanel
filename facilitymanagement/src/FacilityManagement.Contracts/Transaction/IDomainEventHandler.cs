using FacilityManagement.Domain.Events;

namespace FacilityManagement.Contracts.Transaction;

/// <summary>
/// Handler رویداد دامین. هنگام IUnitOfWork.SaveChangesAsync و پیش از ذخیره صدا زده می‌شود، روی همان DbContext و همان تراکنش؛
/// پس هرچه اینجا از طریق Repository اضافه شود (مثل ChangeLog) همراه تغییر اصلی ذخیره می‌شود یا با هم برنمی‌گردد.
/// SaveChanges را اینجا صدا نزن. رویداد بدون Handler مجاز است.
/// </summary>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken);
}
