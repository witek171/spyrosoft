using EvCharging.Core.Common;

namespace EvCharging.Core.Energy;

public static class DailyEnergyMixCalculator
{
    public static IReadOnlyList<DailyEnergyMix> Calculate(
        IEnumerable<GenerationInterval> intervals,
        DateOnly firstDay,
        int dayCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dayCount);

        List<GenerationInterval> unique = intervals.DistinctBy(i => i.From).ToList();
        List<DailyEnergyMix> days = new List<DailyEnergyMix>(dayCount);

        for (int offset = 0; offset < dayCount; offset++)
        {
            DateOnly day = firstDay.AddDays(offset);
            DateTimeOffset start = UkTime.StartOfDayUtc(day);
            DateTimeOffset end = UkTime.StartOfDayUtc(day.AddDays(1));
            int expected = (int)((end - start) / GenerationInterval.Length);

            List<GenerationInterval> dayIntervals = unique.Where(i => i.From >= start && i.From < end).ToList();

            days.Add(Summarize(day, dayIntervals, expected));
        }

        return days;
    }

    public static DateOnly? FindCleanestDay(IEnumerable<DailyEnergyMix> days) =>
        days.Where(d => d.CleanEnergyPercentage.HasValue)
            .MaxBy(d => d.CleanEnergyPercentage)
            ?.Date;

    private static DailyEnergyMix Summarize(DateOnly day, List<GenerationInterval> intervals, int expected)
    {
        if (intervals.Count == 0)
        {
            return new DailyEnergyMix(day, null, [], 0, expected);
        }

        List<FuelShare> mix = intervals
            .SelectMany(i => i.Mix)
            .GroupBy(f => f.Fuel.ToLowerInvariant())
            .Select(g => new FuelShare(g.Key, Percentage.Round(g.Sum(f => f.Percentage) / intervals.Count)))
            .OrderByDescending(f => f.Percentage)
            .ThenBy(f => f.Fuel, StringComparer.Ordinal)
            .ToList();

        double clean = intervals.Average(i => i.CleanEnergyPercentage);

        return new DailyEnergyMix(day, Percentage.Round(clean), mix, intervals.Count, expected);
    }
}
