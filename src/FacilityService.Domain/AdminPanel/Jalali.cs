using System.Globalization;

namespace FacilityService.Domain.AdminPanel;

/// <summary>تاریخ شمسی برای قواعد طرح (ماه قرارداد، روز انتقال اعتبار، ماه‌های میانگین). ذخیره همیشه میلادی است.</summary>
public static class Jalali
{
    private static readonly PersianCalendar Calendar = new();

    public static (int Year, int Month, int Day) Of(DateOnly date)
    {
        var dt = date.ToDateTime(TimeOnly.MinValue);
        return (Calendar.GetYear(dt), Calendar.GetMonth(dt), Calendar.GetDayOfMonth(dt));
    }

    public static DateOnly ToDate(int year, int month, int day) =>
        DateOnly.FromDateTime(Calendar.ToDateTime(year, month, Math.Min(day, Calendar.GetDaysInMonth(year, month)), 0, 0, 0, 0));

    public static int DayOf(DateOnly date) => Of(date).Day;

    /// <summary>«۱۴۰۵/۰۷» با ارقام لاتین (کلید ماه در API و دیتابیس).</summary>
    public static string MonthKey(DateOnly date)
    {
        var (y, m, _) = Of(date);
        return MonthKey(y, m);
    }

    public static string MonthKey(int year, int month) => $"{year:D4}/{month:D2}";

    public static bool TryParseMonthKey(string? key, out int year, out int month)
    {
        year = month = 0;
        if (key is not { Length: 7 } || key[4] != '/') return false;
        return int.TryParse(key[..4], out year) && int.TryParse(key[5..], out month) && month is >= 1 and <= 12;
    }

    /// <summary>n ماه شمسی جلو/عقب با حفظ روز (اگر ماه مقصد کوتاه‌تر است، آخرین روزش).</summary>
    public static DateOnly AddMonths(DateOnly date, int months)
    {
        var (y, m, d) = Of(date);
        var index = y * 12 + (m - 1) + months;
        return ToDate(index / 12, index % 12 + 1, d);
    }

    /// <summary>تعداد ماه‌های کامل شمسی از from تا to.</summary>
    public static int WholeMonthsBetween(DateOnly from, DateOnly to)
    {
        var (fy, fm, fd) = Of(from);
        var (ty, tm, td) = Of(to);
        var months = (ty - fy) * 12 + (tm - fm);
        return td < fd ? months - 1 : months;
    }

    /// <summary>۱۲ ماه شمسی سال جاری قرارداد از ماه انعقاد (ردیف‌های جدول میانگین موجودی).</summary>
    public static IReadOnlyList<string> ContractMonths(DateOnly contractDate)
    {
        var (y, m, _) = Of(contractDate);
        return Enumerable.Range(0, 12).Select(i =>
        {
            var index = y * 12 + (m - 1) + i;
            return MonthKey(index / 12, index % 12 + 1);
        }).ToList();
    }

    public static string Format(DateOnly date)
    {
        var (y, m, d) = Of(date);
        return PersianText.Digits($"{y:D4}/{m:D2}/{d:D2}");
    }
}
