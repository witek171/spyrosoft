using EvCharging.Core.Common;

namespace EvCharging.Core.Reservations;

public static class ReservationRules
{
    public const int MinDurationHours = 1;
    public const int MaxDurationHours = 6;

    public const int MaxDaysAhead = 60;

    public static readonly TimeSpan StartGranularity = TimeSpan.FromMinutes(30);

    public static Error? Validate(DateTimeOffset start, int durationHours, DateTimeOffset now)
    {
        if (durationHours is < MinDurationHours or > MaxDurationHours)
        {
            return ReservationErrors.InvalidDuration(MinDurationHours, MaxDurationHours);
        }

        if (start.Ticks % StartGranularity.Ticks != 0 || start.Offset.Ticks % StartGranularity.Ticks != 0)
        {
            return ReservationErrors.StartNotAligned;
        }

        if (start < now)
        {
            return ReservationErrors.StartInPast;
        }

        if (start > now.AddDays(MaxDaysAhead))
        {
            return ReservationErrors.StartTooFarAhead(MaxDaysAhead);
        }

        return null;
    }
}
