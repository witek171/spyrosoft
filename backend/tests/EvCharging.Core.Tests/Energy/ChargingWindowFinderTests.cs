using EvCharging.Core.Energy;
using static EvCharging.Core.Tests.TestData;

namespace EvCharging.Core.Tests.Energy;

public class ChargingWindowFinderTests
{
    private static readonly DateTimeOffset Start = Utc(2026, 12, 1);
    private static readonly DateTimeOffset End = Start.AddDays(2);

    [Fact]
    public void Returns_window_with_highest_average_clean_share()
    {
        List<GenerationInterval> intervals = Intervals(Start, 10, 20, 80, 90, 30, 10);

        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, 1, Start, End);

        window.ShouldNotBeNull();
        window.Start.ShouldBe(Start.AddHours(1));
        window.End.ShouldBe(Start.AddHours(2));
        window.CleanEnergyPercentage.ShouldBe(85);
    }

    [Fact]
    public void Average_covers_every_half_hour_of_the_window()
    {
        List<GenerationInterval> intervals = Intervals(Start, 10, 20, 30, 40);

        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, 2, Start, End);

        window.ShouldNotBeNull();
        window.CleanEnergyPercentage.ShouldBe(25);
        (window.End - window.Start).ShouldBe(TimeSpan.FromHours(2));
    }

    [Fact]
    public void Window_can_start_on_one_day_and_end_on_the_next()
    {
        DateTimeOffset eveningStart = Start.AddHours(22);
        List<GenerationInterval> intervals = Intervals(eveningStart, 10, 10, 10, 90, 90, 90, 90, 10);

        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, 2, Start, End);

        window.ShouldNotBeNull();
        window.Start.ShouldBe(Start.AddHours(23.5));
        window.End.ShouldBe(Start.AddHours(25.5));
        window.Start.Day.ShouldNotBe(window.End.Day);
    }

    [Fact]
    public void Does_not_bridge_gaps_in_the_data()
    {
        List<GenerationInterval> intervals = Intervals(Start, 10, 95);
        intervals.AddRange(Intervals(Start.AddHours(1.5), 95, 20, 30));

        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, 1, Start, End);

        window.ShouldNotBeNull();
        window.Start.ShouldBe(Start.AddHours(1.5));
        window.CleanEnergyPercentage.ShouldBe(57.5);
    }

    [Fact]
    public void Picks_earliest_window_when_several_are_equally_clean()
    {
        List<GenerationInterval> intervals = Intervals(Start, 50, 50, 50, 50, 50, 50);

        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, 1, Start, End);

        window.ShouldNotBeNull();
        window.Start.ShouldBe(Start);
    }

    [Fact]
    public void Returns_null_when_there_is_not_enough_contiguous_data()
    {
        List<GenerationInterval> intervals = Intervals(Start, 90, 90, 90);

        ChargingWindowFinder.FindCleanest(intervals, 2, Start, End).ShouldBeNull();
        ChargingWindowFinder.FindCleanest([], 1, Start, End).ShouldBeNull();
    }

    [Fact]
    public void Ignores_intervals_outside_the_search_range()
    {
        List<GenerationInterval> intervals = Intervals(Start.AddHours(-1), 100, 100, 40, 40, 30, 30);
        intervals.AddRange(Intervals(End, 100, 100));

        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, 1, Start, End);

        window.ShouldNotBeNull();
        window.Start.ShouldBe(Start);
        window.CleanEnergyPercentage.ShouldBe(40);
    }

    [Fact]
    public void Handles_unsorted_and_duplicated_input()
    {
        List<GenerationInterval> intervals = Intervals(Start, 10, 20, 90, 90, 10);
        intervals.Reverse();
        intervals.Add(Interval(Start.AddHours(1), 90));

        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, 1, Start, End);

        window.ShouldNotBeNull();
        window.Start.ShouldBe(Start.AddHours(1));
        window.CleanEnergyPercentage.ShouldBe(90);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(6)]
    public void Window_length_matches_requested_hours(int hours)
    {
        List<GenerationInterval> intervals = Intervals(Start, Enumerable.Range(0, 96).Select(i => (double)(i % 7) * 10).ToArray());

        ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, hours, Start, End);

        window.ShouldNotBeNull();
        (window.End - window.Start).ShouldBe(TimeSpan.FromHours(hours));
    }

    [Fact]
    public void Running_sum_matches_brute_force_on_random_data()
    {
        Random random = new Random(42);
        List<GenerationInterval> intervals = Intervals(Start, Enumerable.Range(0, 96).Select(_ => random.NextDouble() * 100).ToArray());

        for (int hours = 1; hours <= 6; hours++)
        {
            int size = hours * 2;
            (DateTimeOffset Start, double Avg) expectedBest = Enumerable.Range(0, intervals.Count - size + 1)
                .Select(i => (Start: intervals[i].From, Avg: intervals.Skip(i).Take(size).Average(x => x.CleanEnergyPercentage)))
                .OrderByDescending(x => x.Avg)
                .ThenBy(x => x.Start)
                .First();

            ChargingWindow? window = ChargingWindowFinder.FindCleanest(intervals, hours, Start, End);

            window.ShouldNotBeNull();
            window.Start.ShouldBe(expectedBest.Start);
            window.CleanEnergyPercentage.ShouldBe(Math.Round(expectedBest.Avg, 2), 0.001);
        }
    }
}
