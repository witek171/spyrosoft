namespace EvCharging.Core.Energy;

public sealed class EnergyMixService(IGenerationDataSource dataSource, TimeProvider time)
{
    public const int DayCount = 3;

    public async Task<EnergyMixSummary> GetDailyMixAsync(CancellationToken cancellationToken)
    {
        (DateOnly today, IReadOnlyList<GenerationInterval> intervals) = await LoadAsync(cancellationToken);
        IReadOnlyList<DailyEnergyMix> days = DailyEnergyMixCalculator.Calculate(intervals, today, DayCount);

        return new EnergyMixSummary(days, DailyEnergyMixCalculator.FindCleanestDay(days));
    }

    public async Task<IReadOnlyList<GenerationInterval>> GetIntervalsAsync(CancellationToken cancellationToken)
    {
        (DateOnly today, IReadOnlyList<GenerationInterval> intervals) = await LoadAsync(cancellationToken);
        DateTimeOffset from = UkTime.StartOfDayUtc(today);
        DateTimeOffset to = UkTime.StartOfDayUtc(today.AddDays(DayCount));

        return intervals
            .Where(i => i.From >= from && i.From < to)
            .DistinctBy(i => i.From)
            .OrderBy(i => i.From)
            .ToList();
    }

    private async Task<(DateOnly Today, IReadOnlyList<GenerationInterval> Intervals)> LoadAsync(
        CancellationToken cancellationToken)
    {
        DateOnly today = UkTime.Today(time);
        IReadOnlyList<GenerationInterval> intervals = await dataSource.GetGenerationAsync(
            UkTime.StartOfDayUtc(today),
            UkTime.StartOfDayUtc(today.AddDays(DayCount)),
            cancellationToken);

        return (today, intervals);
    }
}
