using System.Net;
using EvCharging.Api.Contracts;
using EvCharging.Api.IntegrationTests.Infrastructure;

namespace EvCharging.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class EnergyApiTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly DateTimeOffset Today = ApiFactory.Today;

    public Task InitializeAsync() => factory.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Energy_mix_returns_three_days_and_the_cleanest_one()
    {
        factory.Energy.Fill(Today, 48, _ => 30);
        factory.Energy.Fill(Today.AddDays(1), 48, _ => 70);
        factory.Energy.Fill(Today.AddDays(2), 10, _ => 50);

        EnergyMixResponse mix = await (await factory.CreateClient().GetAsync("/api/energy-mix")).ReadAsync<EnergyMixResponse>();

        mix.Days.Select(d => d.Date).ShouldBe([new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3)]);
        mix.Days.Select(d => d.CleanEnergyPercentage).ShouldBe([30d, 70d, 50d]);
        mix.CleanestDate.ShouldBe(new DateOnly(2026, 12, 2));
        mix.Days[2].IsComplete.ShouldBeFalse();
        mix.Days[2].IntervalCount.ShouldBe(10);
        mix.Days[0].Mix.Single(f => f.Fuel == "wind").ShouldSatisfyAllConditions(
            f => f.Percentage.ShouldBe(18),
            f => f.IsClean.ShouldBeTrue());
    }

    [Fact]
    public async Task Charging_window_returns_cleanest_period_across_midnight()
    {
        DateTimeOffset cleanFrom = Today.AddDays(1).AddHours(22);
        factory.Energy.Fill(Today, 48 * 3, t => t >= cleanFrom && t < cleanFrom.AddHours(4) ? 90 : 20);

        ChargingWindowResponse window = await (await factory.CreateClient().GetAsync("/api/charging-window?durationHours=4"))
            .ReadAsync<ChargingWindowResponse>();

        window.Start.ShouldBe(cleanFrom);
        window.End.ShouldBe(cleanFrom.AddHours(4));
        window.CleanEnergyPercentage.ShouldBe(90);
        window.DurationHours.ShouldBe(4);
        window.SearchFrom.ShouldBe(Today.AddDays(1));
        window.SearchTo.ShouldBe(Today.AddDays(3));
    }

    [Theory]
    [InlineData("?durationHours=0")]
    [InlineData("?durationHours=7")]
    [InlineData("")]
    public async Task Charging_window_validates_duration(string query)
    {
        HttpResponseMessage response = await factory.CreateClient().GetAsync("/api/charging-window" + query);

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).ShouldBe("CHARGING_DURATION_INVALID");
    }

    [Fact]
    public async Task Charging_window_reports_missing_forecast_with_422()
    {
        factory.Energy.Fill(Today.AddDays(1), 3, _ => 50);

        HttpResponseMessage response = await factory.CreateClient().GetAsync("/api/charging-window?durationHours=2");

        (await response.ShouldBeProblemAsync(HttpStatusCode.UnprocessableEntity)).ShouldBe("FORECAST_DATA_INSUFFICIENT");
    }

    [Fact]
    public async Task Upstream_outage_is_reported_as_503()
    {
        factory.Energy.Unavailable = true;

        HttpResponseMessage response = await factory.CreateClient().GetAsync("/api/energy-mix");

        (await response.ShouldBeProblemAsync(HttpStatusCode.ServiceUnavailable)).ShouldBe("ENERGY_DATA_UNAVAILABLE");
    }

    [Fact]
    public async Task Intervals_endpoint_returns_sorted_half_hours_of_the_three_days()
    {
        factory.Energy.Fill(Today.AddMinutes(-30), 48 * 3 + 1, _ => 40);

        List<EnergyIntervalResponse> intervals = await (await factory.CreateClient().GetAsync("/api/energy-mix/intervals"))
            .ReadAsync<List<EnergyIntervalResponse>>();

        intervals.Count.ShouldBe(144);
        intervals[0].From.ShouldBe(Today);
        intervals.ShouldBeInOrder(SortDirection.Ascending, Comparer<EnergyIntervalResponse>.Create((a, b) => a.From.CompareTo(b.From)));
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy_database()
    {
        HttpResponseMessage response = await factory.CreateClient().GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
