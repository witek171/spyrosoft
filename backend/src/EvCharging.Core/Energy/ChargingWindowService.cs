using EvCharging.Core.Common;

namespace EvCharging.Core.Energy;

public sealed record ChargingWindowRecommendation(
    int DurationHours,
    ChargingWindow Window,
    DateTimeOffset SearchFrom,
    DateTimeOffset SearchTo);

public sealed class ChargingWindowService(IGenerationDataSource dataSource, TimeProvider time)
{
    public const int MinDurationHours = 1;
    public const int MaxDurationHours = 6;

    public async Task<Result<ChargingWindowRecommendation>> FindCleanestAsync(
        int durationHours,
        CancellationToken cancellationToken)
    {
        if (durationHours is < MinDurationHours or > MaxDurationHours)
        {
            return EnergyErrors.InvalidChargingDuration(MinDurationHours, MaxDurationHours);
        }

        DateOnly tomorrow = UkTime.Today(time).AddDays(1);
        DateTimeOffset searchFrom = UkTime.StartOfDayUtc(tomorrow);
        DateTimeOffset searchTo = UkTime.StartOfDayUtc(tomorrow.AddDays(2));

        IReadOnlyList<GenerationInterval> intervals = await dataSource.GetGenerationAsync(searchFrom, searchTo, cancellationToken);
        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, durationHours, searchFrom, searchTo);

        if (window is null)
        {
            return EnergyErrors.NotEnoughForecastData;
        }

        return new ChargingWindowRecommendation(durationHours, window, searchFrom, searchTo);
    }
}
