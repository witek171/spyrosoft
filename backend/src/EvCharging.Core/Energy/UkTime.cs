namespace EvCharging.Core.Energy;

public static class UkTime
{
    public static readonly TimeZoneInfo Zone = ResolveZone();

    public static DateOnly Today(TimeProvider time) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), Zone).DateTime);

    public static DateTimeOffset StartOfDayUtc(DateOnly day)
    {
        DateTime localMidnight = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localMidnight, Zone), TimeSpan.Zero);
    }

    private static TimeZoneInfo ResolveZone()
    {
        foreach (string? id in new[] { "Europe/London", "GMT Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out TimeZoneInfo? zone))
            {
                return zone;
            }
        }

        throw new InvalidOperationException("UK time zone (Europe/London) is not available on this host.");
    }
}
