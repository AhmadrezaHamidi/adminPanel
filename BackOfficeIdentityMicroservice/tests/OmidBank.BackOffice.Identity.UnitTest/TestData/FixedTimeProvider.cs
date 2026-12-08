namespace OmidBank.BackOffice.Identity.UnitTest.TestData;

/// <summary>A clock that always reads <see cref="Make.Now"/> (or a time set by the test), with local time equal to UTC.</summary>
internal sealed class FixedTimeProvider(DateTime now) : TimeProvider
{
    public DateTime Now { get; set; } = now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Unspecified), TimeSpan.Zero);
}
