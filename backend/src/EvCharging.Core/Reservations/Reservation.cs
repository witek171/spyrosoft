using EvCharging.Core.Chargers;
using EvCharging.Core.Common;

namespace EvCharging.Core.Reservations;

public enum ReservationStatus
{
    Active,
    Cancelled,
}

public sealed class Reservation
{
    private Reservation()
    {
        UserId = string.Empty;
    }

    private Reservation(Guid id, int chargerId, string userId, DateTimeOffset start, DateTimeOffset end, DateTimeOffset createdAt)
    {
        Id = id;
        ChargerId = chargerId;
        UserId = userId;
        Start = start;
        End = end;
        CreatedAt = createdAt;
        Status = ReservationStatus.Active;
    }

    public Guid Id { get; private set; }

    public int ChargerId { get; private set; }

    public Charger? Charger { get; private set; }

    public string UserId { get; private set; }

    public DateTimeOffset Start { get; private set; }

    public DateTimeOffset End { get; private set; }

    public ReservationStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public int DurationHours => (int)(End - Start).TotalHours;

    internal static Reservation Create(int chargerId, string userId, DateTimeOffset start, int durationHours, DateTimeOffset now)
    {
        DateTimeOffset startUtc = start.ToUniversalTime();
        return new Reservation(Guid.NewGuid(), chargerId, userId, startUtc, startUtc.AddHours(durationHours), now.ToUniversalTime());
    }

    public Result Cancel(DateTimeOffset now)
    {
        if (Status == ReservationStatus.Cancelled)
        {
            return ReservationErrors.AlreadyCancelled;
        }

        if (Start <= now)
        {
            return ReservationErrors.AlreadyStarted;
        }

        Status = ReservationStatus.Cancelled;
        CancelledAt = now.ToUniversalTime();
        return Result.Success();
    }
}
