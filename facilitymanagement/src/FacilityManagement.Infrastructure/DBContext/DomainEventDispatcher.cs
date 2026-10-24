using FacilityManagement.Contracts.Transaction;
using FacilityManagement.Domain.Events;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityManagement.Infrastructure.Contexts;

/// <summary>
/// رویدادهای Entityهای tracked را به ترتیب وقوع به Handlerها می‌رساند. اگر Handler خودش Entity تازه‌ای اضافه کند
/// که رویداد دارد، دور بعد پردازش می‌شود (سقف ۱۰ دور برای جلوگیری از حلقه). خطای Handler، Command را شکست می‌دهد،
/// چون نتیجهٔ آن (مثل ChangeLog) بخشی از همان تراکنش است.
/// </summary>
internal static class DomainEventDispatcher
{
    private const int MaxRounds = 10;

    public static async Task DispatchAsync(FacilityDBContext db, IServiceProvider services, CancellationToken ct)
    {
        for (var round = 0; round < MaxRounds; round++)
        {
            var events = db.ChangeTracker.Entries<DomainEntity>()
                .SelectMany(e => e.Entity.DrainEvents())
                .OrderBy(e => e.Sequence)
                .ToList();
            if (events.Count == 0) return;
            foreach (var @event in events)
            {
                var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(@event.GetType());
                var method = handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.HandleAsync))!;
                foreach (var handler in services.GetServices(handlerType))
                    await (Task)method.Invoke(handler, new object[] { @event, ct })!;
            }
        }
        throw new InvalidOperationException("پردازش رویدادهای دامین بیش از حد تو در تو شد.");
    }
}
