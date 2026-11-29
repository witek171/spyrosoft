using EvCharging.Core.Reservations;
using static EvCharging.Core.Tests.TestData;

namespace EvCharging.Core.Tests.Reservations;

public class ReservationRulesTests
{
    private static readonly DateTimeOffset Now = Utc(2026, 12, 1, 10, 10);

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    public void Accepts_valid_reservation(int hours) =>
        ReservationRules.Validate(Utc(2026, 12, 1, 11), hours, Now).ShouldBeNull();

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-2)]
    public void Rejects_duration_outside_1_to_6_hours(int hours) =>
        ReservationRules.Validate(Utc(2026, 12, 1, 11), hours, Now)!.Code.ShouldBe("RESERVATION_DURATION_INVALID");

    [Fact]
    public void Rejects_start_in_the_past()
    {
        ReservationRules.Validate(Utc(2026, 12, 1, 10), 1, Now).ShouldBe(ReservationErrors.StartInPast);
        ReservationRules.Validate(Utc(2026, 11, 30, 12), 1, Now).ShouldBe(ReservationErrors.StartInPast);
    }

    [Fact]
    public void Accepts_start_right_now() =>
        ReservationRules.Validate(Utc(2026, 12, 1, 10, 30), 1, Utc(2026, 12, 1, 10, 30)).ShouldBeNull();

    [Fact]
    public void Rejects_start_not_on_full_or_half_hour()
    {
        ReservationRules.Validate(Utc(2026, 12, 1, 11, 15), 1, Now).ShouldBe(ReservationErrors.StartNotAligned);
        ReservationRules.Validate(Utc(2026, 12, 1, 11).AddSeconds(1), 1, Now).ShouldBe(ReservationErrors.StartNotAligned);
    }

    [Fact]
    public void Alignment_is_checked_in_utc_regardless_of_offset()
    {
        ReservationRules.Validate(new DateTimeOffset(2026, 12, 1, 12, 30, 0, TimeSpan.FromHours(1)), 1, Now).ShouldBeNull();

        ReservationRules.Validate(new DateTimeOffset(2026, 12, 2, 14, 0, 0, new TimeSpan(5, 45, 0)), 1, Now)
            .ShouldBe(ReservationErrors.StartNotAligned);
    }

    [Fact]
    public void Rejects_start_too_far_in_the_future() =>
        ReservationRules.Validate(Utc(2027, 6, 1), 1, Now)!.Code.ShouldBe("RESERVATION_START_TOO_FAR_AHEAD");
}
