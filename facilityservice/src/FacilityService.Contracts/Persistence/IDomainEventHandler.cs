using FacilityService.Domain.Events;

namespace FacilityService.Contracts.Persistence;

/// <summary>
/// Handler رویداد دامین. هنگام SaveChanges و پیش از ذخیره صدا زده می‌شود، در همان DbContext و همان تراکنش؛
/// پس هرچه اینجا به DbContext اضافه شود (مثل ChangeLog) همراه تغییر اصلی ذخیره می‌شود یا با هم برنمی‌گردد.
/// SaveChanges را اینجا صدا نزن. رویداد بدون Handler مجاز است.
/// </summary>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent @event, CancellationToken ct);
}
