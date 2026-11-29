using EvCharging.Core.Energy;
using static EvCharging.Core.Tests.TestData;

namespace EvCharging.Core.Tests.Energy;

public class DailyEnergyMixCalculatorTests
{
    private static readonly DateOnly Day = new(2026, 12, 1);

    [Fact]
    public void Averages_each_fuel_and_sums_clean_fuels()
    {
        DateTimeOffset start = UkTime.StartOfDayUtc(Day);
        GenerationInterval[] intervals =
        [
            new(start, start.AddMinutes(30),
            [
                new FuelShare("wind", 40), new FuelShare("solar", 10), new FuelShare("nuclear", 10),
                new FuelShare("gas", 30), new FuelShare("imports", 10),
            ]),
            new(start.AddMinutes(30), start.AddMinutes(60),
            [
                new FuelShare("wind", 20), new FuelShare("solar", 0), new FuelShare("nuclear", 20),
                new FuelShare("gas", 50), new FuelShare("imports", 10),
            ]),
        ];

        DailyEnergyMix day = DailyEnergyMixCalculator.Calculate(intervals, Day, 1).Single();

        day.Mix.ShouldContain(new FuelShare("wind", 30));
        day.Mix.ShouldContain(new FuelShare("gas", 40));
        day.Mix.ShouldContain(new FuelShare("solar", 5));
        day.Mix.First().Fuel.ShouldBe("gas");
        day.CleanEnergyPercentage.ShouldBe(50);
        day.IntervalCount.ShouldBe(2);
    }

    [Fact]
    public void Counts_biomass_nuclear_hydro_wind_and_solar_as_clean()
    {
        DateTimeOffset start = UkTime.StartOfDayUtc(Day);
        GenerationInterval[] intervals =
        [
            new(start, start.AddMinutes(30),
            [
                new FuelShare("biomass", 1), new FuelShare("nuclear", 2), new FuelShare("hydro", 3),
                new FuelShare("wind", 4), new FuelShare("solar", 5),
                new FuelShare("gas", 50), new FuelShare("coal", 10), new FuelShare("imports", 20), new FuelShare("other", 5),
            ]),
        ];

        DailyEnergyMix day = DailyEnergyMixCalculator.Calculate(intervals, Day, 1).Single();

        day.CleanEnergyPercentage.ShouldBe(15);
    }

    [Fact]
    public void Returns_one_entry_per_day_and_marks_missing_data()
    {
        DateTimeOffset start = UkTime.StartOfDayUtc(Day);
        List<GenerationInterval> intervals = Intervals(start, Enumerable.Repeat(60d, 48).ToArray());
        intervals.AddRange(Intervals(start.AddDays(1), 20, 20, 20, 20));
        IReadOnlyList<DailyEnergyMix> days = DailyEnergyMixCalculator.Calculate(intervals, Day, 3);

        days.Select(d => d.Date).ShouldBe([Day, Day.AddDays(1), Day.AddDays(2)]);

        days[0].IsComplete.ShouldBeTrue();
        days[0].CleanEnergyPercentage.ShouldBe(60);

        days[1].IsComplete.ShouldBeFalse();
        days[1].IntervalCount.ShouldBe(4);
        days[1].CleanEnergyPercentage.ShouldBe(20);

        days[2].IntervalCount.ShouldBe(0);
        days[2].CleanEnergyPercentage.ShouldBeNull();
        days[2].Mix.ShouldBeEmpty();
    }

    [Fact]
    public void Uses_uk_calendar_days_during_british_summer_time()
    {
        DateOnly summerDay = new DateOnly(2026, 7, 1);
        DateTimeOffset ukMidnight = Utc(2026, 6, 30, 23);
        List<GenerationInterval> intervals = new List<GenerationInterval>
        {
            Interval(ukMidnight.AddMinutes(-30), 0),
            Interval(ukMidnight, 80),
            Interval(ukMidnight.AddMinutes(30), 60),
        };

        DailyEnergyMix day = DailyEnergyMixCalculator.Calculate(intervals, summerDay, 1).Single();

        day.IntervalCount.ShouldBe(2);
        day.CleanEnergyPercentage.ShouldBe(70);
    }

    [Theory]
    [InlineData(2027, 3, 28, 46)]
    [InlineData(2026, 10, 25, 50)]
    [InlineData(2026, 12, 1, 48)]
    public void Expected_interval_count_accounts_for_daylight_saving_changes(int year, int month, int day, int expected)
    {
        DailyEnergyMix result = DailyEnergyMixCalculator.Calculate([], new DateOnly(year, month, day), 1).Single();

        result.ExpectedIntervalCount.ShouldBe(expected);
    }

    [Fact]
    public void Ignores_duplicate_intervals()
    {
        DateTimeOffset start = UkTime.StartOfDayUtc(Day);
        List<GenerationInterval> intervals = Intervals(start, 40, 60);
        intervals.Add(Interval(start, 40));

        DailyEnergyMix day = DailyEnergyMixCalculator.Calculate(intervals, Day, 1).Single();

        day.IntervalCount.ShouldBe(2);
        day.CleanEnergyPercentage.ShouldBe(50);
    }

    [Fact]
    public void Cleanest_day_is_the_one_with_highest_clean_share_and_ignores_days_without_data()
    {
        DailyEnergyMix[] days =
        [
            new(Day, 40, [], 48, 48),
            new(Day.AddDays(1), 65.5, [], 48, 48),
            new(Day.AddDays(2), null, [], 0, 48),
        ];

        DailyEnergyMixCalculator.FindCleanestDay(days).ShouldBe(Day.AddDays(1));
        DailyEnergyMixCalculator.FindCleanestDay([new DailyEnergyMix(Day, null, [], 0, 48)]).ShouldBeNull();
    }
}
