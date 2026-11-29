namespace EvCharging.Core.Energy;

public sealed record DailyEnergyMix(
    DateOnly Date,
    double? CleanEnergyPercentage,
    IReadOnlyList<FuelShare> Mix,
    int IntervalCount,
    int ExpectedIntervalCount)
{
    public bool IsComplete => IntervalCount >= ExpectedIntervalCount;
}

public sealed record EnergyMixSummary(IReadOnlyList<DailyEnergyMix> Days, DateOnly? CleanestDate);
