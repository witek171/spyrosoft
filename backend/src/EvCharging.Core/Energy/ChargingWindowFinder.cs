using EvCharging.Core.Common;

namespace EvCharging.Core.Energy;

public sealed record ChargingWindow(DateTimeOffset Start, DateTimeOffset End, double CleanEnergyPercentage);

public static class ChargingWindowFinder
{
    public const int IntervalsPerHour = 2;

    public static ChargingWindow? FindCleanest(
        IEnumerable<GenerationInterval> intervals,
        int durationHours,
        DateTimeOffset searchFrom,
        DateTimeOffset searchTo)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationHours);

        int windowSize = durationHours * IntervalsPerHour;
        List<GenerationInterval> slots = intervals
            .Where(i => i.From >= searchFrom && i.To <= searchTo)
            .DistinctBy(i => i.From)
            .OrderBy(i => i.From)
            .ToList();

        ChargingWindow? best = null;
        double bestSum = double.NegativeInfinity;
        double runningSum = 0d;
        int runStart = 0;

        for (int i = 0; i < slots.Count; i++)
        {
            if (i > 0 && slots[i].From != slots[i - 1].To)
            {
                runStart = i;
                runningSum = 0;
            }

            runningSum += slots[i].CleanEnergyPercentage;
            int runLength = i - runStart + 1;

            if (runLength > windowSize)
            {
                runningSum -= slots[i - windowSize].CleanEnergyPercentage;
            }

            if (runLength >= windowSize && runningSum > bestSum + 1e-9)
            {
                bestSum = runningSum;
                best = new ChargingWindow(
                    slots[i - windowSize + 1].From,
                    slots[i].To,
                    Percentage.Round(runningSum / windowSize));
            }
        }

        return best;
    }
}
