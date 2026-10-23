using FacilityService.Contracts.Persistence;
using FacilityService.Domain.Events;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityService.Infrastructure.DBContext;

/// <summary>
/// رویدادهای Aggregateهای tracked را به ترتیب وقوع به Handlerها می‌رساند. اگر Handler خودش Aggregate تازه‌ای اضافه کند
/// که رویداد دارد، دور بعد پردازش می‌شود (سقف ۱۰ دور برای جلوگیری از حلقه). خطای Handler Command را شکست می‌دهد،
/// چون نتیجهٔ آن (مثل ChangeLog) بخشی از همان تراکنش است.
/// </summary>
internal static class DomainEventDispatcher
{
    private const int MaxRounds = 10;

    public static async Task DispatchAsync(FacilityPanelDbContext db, IServiceProvider services, bool enabled, CancellationToken ct)
    {
        for (var round = 0; round < MaxRounds; round++)
        {
            var events = db.ChangeTracker.Entries<AggregateRoot>()
                .SelectMany(e => e.Entity.DrainEvents())
                .OrderBy(e => e.Sequence)
                .ToList();
            if (events.Count == 0 || !enabled) return;
            foreach (var @event in events)
            {
                var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(@event.GetType());
                foreach (var handler in services.GetServices(handlerType))
                    await (Task)handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.HandleAsync))!
                        .Invoke(handler, [@event, ct])!;
            }
        }
        throw new InvalidOperationException("پردازش رویدادهای دامین بیش از حد تو در تو شد.");
    }
}
