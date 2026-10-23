namespace FacilityManagement.Domain.Events;

/// <summary>رویداد دامین: واقعیتی که در بیزنس رخ داده (گذشتهٔ ساده). فقط داده‌ی لازم را دارد، نه Entity کامل.</summary>
public interface IDomainEvent
{
    Guid EventId { get; }

    /// <summary>ترتیب وقوع در کل فرایند؛ Dispatcher بر اساس آن مرتب می‌کند تا ترتیب ثبت (مثلاً گزارش تغییرات) حفظ شود.</summary>
    long Sequence { get; }
}

public abstract record DomainEvent : IDomainEvent
{
    private static long _sequence;

    public Guid EventId { get; } = Guid.NewGuid();

    public long Sequence { get; } = Interlocked.Increment(ref _sequence);
}
