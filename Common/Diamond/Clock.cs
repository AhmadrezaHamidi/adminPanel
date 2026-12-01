namespace OmidBank.Diamond.Common;

/// <summary>
/// Time as the services use it. Every stored time is UTC: DayaToken's times are converted to UTC by the adapters, and "today" (for
/// due dates and daily penalties) is the calendar day in Tehran.
/// </summary>
/// <remarks>تمام زمان‌های ذخیره‌شده UTC هستند و زمان‌های دایادیاموند توسط مبدل‌ها به UTC تبدیل می‌شوند. امروز برای سررسید و جریمه، روز تقویمی تهران است.</remarks>
public static class Clock
{
    public static DateTime UtcNow(this TimeProvider time) => time.GetUtcNow().UtcDateTime;

    public static DateOnly Today(this TimeProvider time) => TehranClock.Today(time);

    /// <summary>The UTC span of "today in Tehran" (Iran has no daylight saving time since 1401).</summary>
    /// <remarks>بازهٔ UTC روز جاری تهران؛ از سال ۱۴۰۱ ساعت تابستانی در ایران اعمال نمی‌شود.</remarks>
    public static (DateTime Start, DateTime End) TodayRangeUtc(this TimeProvider time)
    {
        var offset = TimeSpan.FromHours(3.5);
        var localMidnight = (time.UtcNow() + offset).Date;
        return (localMidnight - offset, localMidnight - offset + TimeSpan.FromDays(1));
    }
}
