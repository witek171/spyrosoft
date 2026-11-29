using EvCharging.Core.Energy;

namespace EvCharging.Api.Contracts;

public sealed record EnergyMixResponse(IReadOnlyList<DailyEnergyMixResponse> Days, DateOnly? CleanestDate);

public sealed record DailyEnergyMixResponse(
    DateOnly Date,
    double? CleanEnergyPercentage,
    IReadOnlyList<FuelShareResponse> Mix,
    int IntervalCount,
    int ExpectedIntervalCount,
    bool IsComplete);

public sealed record FuelShareResponse(string Fuel, double Percentage, bool IsClean);

public sealed record EnergyIntervalResponse(
    DateTimeOffset From,
    DateTimeOffset To,
    double CleanEnergyPercentage,
    IReadOnlyList<FuelShareResponse> Mix);

public sealed record ChargingWindowResponse(
    int DurationHours,
    DateTimeOffset Start,
    DateTimeOffset End,
    double CleanEnergyPercentage,
    DateTimeOffset SearchFrom,
    DateTimeOffset SearchTo);

internal static class EnergyMappings
{
    public static EnergyMixResponse ToResponse(this EnergyMixSummary summary) => new(
        summary.Days.Select(d => new DailyEnergyMixResponse(
            d.Date,
            d.CleanEnergyPercentage,
            d.Mix.Select(ToResponse).ToList(),
            d.IntervalCount,
            d.ExpectedIntervalCount,
            d.IsComplete)).ToList(),
        summary.CleanestDate);

    public static EnergyIntervalResponse ToResponse(this GenerationInterval interval) => new(
        interval.From,
        interval.To,
        Math.Round(interval.CleanEnergyPercentage, 2),
        interval.Mix.Select(ToResponse).ToList());

    public static ChargingWindowResponse ToResponse(this ChargingWindowRecommendation r) => new(
        r.DurationHours,
        r.Window.Start,
        r.Window.End,
        r.Window.CleanEnergyPercentage,
        r.SearchFrom,
        r.SearchTo);

    private static FuelShareResponse ToResponse(FuelShare f) => new(f.Fuel, f.Percentage, f.IsClean);
}
