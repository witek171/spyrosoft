using EvCharging.Core.Chargers;
using EvCharging.Core.Reservations;

namespace EvCharging.Api.Contracts;

public sealed record ChargerResponse(int Id, string Code, string Name, string Location, decimal PowerKw, string ConnectorType);

public sealed record CreateReservationRequest(int ChargerId, DateTimeOffset Start, int DurationHours);

public sealed record ReservationResponse(
    Guid Id,
    ChargerResponse Charger,
    DateTimeOffset Start,
    DateTimeOffset End,
    int DurationHours,
    ReservationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CancelledAt);

public sealed record ScheduleEntryResponse(Guid Id, int ChargerId, DateTimeOffset Start, DateTimeOffset End, bool IsMine);

internal static class ReservationMappings
{
    public static ChargerResponse ToResponse(this Charger c) =>
        new(c.Id, c.Code, c.Name, c.Location, c.PowerKw, c.ConnectorType);

    public static ReservationResponse ToResponse(this Reservation r) => new(
        r.Id,
        (r.Charger ?? throw new InvalidOperationException("Reservation charger was not loaded.")).ToResponse(),
        r.Start,
        r.End,
        r.DurationHours,
        r.Status,
        r.CreatedAt,
        r.CancelledAt);

    public static ScheduleEntryResponse ToScheduleEntry(this Reservation r, string? currentUserId) =>
        new(r.Id, r.ChargerId, r.Start, r.End, currentUserId is not null && r.UserId == currentUserId);
}
