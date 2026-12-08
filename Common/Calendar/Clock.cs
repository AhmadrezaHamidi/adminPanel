namespace OmidBank.Common.Calendar;

/// <summary>
/// Time as the services use it. Every stored time is UTC, and "today" (for due dates and
/// daily penalties) is the calendar day in Tehran.
/// </summary>
public static class Clock
{
    public static DateTime UtcNow(this TimeProvider time) => time.GetUtcNow().UtcDateTime;

    public static DateOnly Today(this TimeProvider time) => TehranClock.Today(time);

    /// <summary>The UTC span of "today in Tehran" (Iran has no daylight saving time since 1401).</summary>
    public static (DateTime Start, DateTime End) TodayRangeUtc(this TimeProvider time)
    {
        var offset = TimeSpan.FromHours(3.5);
        var localMidnight = (time.UtcNow() + offset).Date;
        return (localMidnight - offset, localMidnight - offset + TimeSpan.FromDays(1));
    }
}
