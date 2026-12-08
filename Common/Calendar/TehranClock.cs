namespace OmidBank.Common.Calendar;

/// <summary>"Today" in Tehran time: due dates and daily penalties follow the Iranian calendar day.</summary>
public static class TehranClock
{
    private static readonly TimeZoneInfo Tehran = FindTehran();

    public static DateOnly Today(TimeProvider time) => ToTehranDate(time.GetUtcNow().UtcDateTime);

    public static DateTime ToTehranTime(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Tehran);

    public static DateOnly ToTehranDate(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Tehran));

    private static TimeZoneInfo FindTehran()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("Tehran", TimeSpan.FromMinutes(210), "Tehran", "Tehran");
    }
}
