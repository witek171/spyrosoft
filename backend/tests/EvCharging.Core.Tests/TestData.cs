using EvCharging.Core.Energy;

namespace EvCharging.Core.Tests;

internal static class TestData
{
    public static List<GenerationInterval> Intervals(DateTimeOffset start, params double[] cleanShares) =>
        cleanShares
            .Select((clean, i) => Interval(start.AddMinutes(30 * i), clean))
            .ToList();

    public static GenerationInterval Interval(DateTimeOffset from, double cleanShare) => new(
        from,
        from.AddMinutes(30),
        [new FuelShare("wind", cleanShare), new FuelShare("gas", 100 - cleanShare)]);

    public static DateTimeOffset Utc(int year, int month, int day, int hour = 0, int minute = 0) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);
}
