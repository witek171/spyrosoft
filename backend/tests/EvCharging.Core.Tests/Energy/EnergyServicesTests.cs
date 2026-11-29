using EvCharging.Core.Common;
using EvCharging.Core.Energy;
using Microsoft.Extensions.Time.Testing;
using static EvCharging.Core.Tests.TestData;

namespace EvCharging.Core.Tests.Energy;

public class EnergyServicesTests
{
    private readonly FakeTimeProvider _time = new(Utc(2026, 12, 1, 15, 10));
    private readonly FakeGenerationDataSource _source = new();

    [Fact]
    public async Task Energy_mix_requests_today_tomorrow_and_day_after_and_reports_cleanest_day()
    {
        _source.Data = Intervals(Utc(2026, 12, 1), Enumerable.Repeat(30d, 48).ToArray());
        _source.Data.AddRange(Intervals(Utc(2026, 12, 2), Enumerable.Repeat(70d, 48).ToArray()));
        _source.Data.AddRange(Intervals(Utc(2026, 12, 3), Enumerable.Repeat(50d, 48).ToArray()));

        EnergyMixSummary summary = await new EnergyMixService(_source, _time).GetDailyMixAsync(CancellationToken.None);

        _source.LastRequest.ShouldBe((Utc(2026, 12, 1), Utc(2026, 12, 4)));
        summary.Days.Count.ShouldBe(3);
        summary.CleanestDate.ShouldBe(new DateOnly(2026, 12, 2));
    }

    [Fact]
    public async Task Charging_window_searches_tomorrow_and_the_day_after_only()
    {
        _source.Data = Intervals(Utc(2026, 12, 1, 16), Enumerable.Repeat(99d, 8).ToArray());
        _source.Data.AddRange(Intervals(Utc(2026, 12, 2), Enumerable.Repeat(20d, 96).ToArray()));
        _source.Data[8 + 47] = Interval(Utc(2026, 12, 2, 23, 30), 90);
        _source.Data[8 + 48] = Interval(Utc(2026, 12, 3), 90);

        Result<ChargingWindowRecommendation> result = await new ChargingWindowService(_source, _time).FindCleanestAsync(1, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        _source.LastRequest.ShouldBe((Utc(2026, 12, 2), Utc(2026, 12, 4)));
        result.Value.Window.Start.ShouldBe(Utc(2026, 12, 2, 23, 30));
        result.Value.Window.End.ShouldBe(Utc(2026, 12, 3, 0, 30));
        result.Value.Window.CleanEnergyPercentage.ShouldBe(90);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public async Task Charging_window_rejects_duration_outside_1_to_6_hours(int hours)
    {
        Result<ChargingWindowRecommendation> result = await new ChargingWindowService(_source, _time).FindCleanestAsync(hours, CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("CHARGING_DURATION_INVALID");
        _source.LastRequest.ShouldBeNull();
    }

    [Fact]
    public async Task Charging_window_reports_missing_forecast()
    {
        _source.Data = Intervals(Utc(2026, 12, 2), 50, 50);

        Result<ChargingWindowRecommendation> result = await new ChargingWindowService(_source, _time).FindCleanestAsync(3, CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldBe(EnergyErrors.NotEnoughForecastData);
    }

    private sealed class FakeGenerationDataSource : IGenerationDataSource
    {
        public List<GenerationInterval> Data { get; set; } = [];

        public (DateTimeOffset From, DateTimeOffset To)? LastRequest { get; private set; }

        public Task<IReadOnlyList<GenerationInterval>> GetGenerationAsync(
            DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken)
        {
            LastRequest = (fromUtc, toUtc);
            return Task.FromResult<IReadOnlyList<GenerationInterval>>(Data);
        }
    }
}
