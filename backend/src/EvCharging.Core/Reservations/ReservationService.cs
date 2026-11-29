using EvCharging.Core.Chargers;
using EvCharging.Core.Common;

namespace EvCharging.Core.Reservations;

public sealed record CreateReservationCommand(string UserId, int ChargerId, DateTimeOffset Start, int DurationHours);

public sealed class ReservationService(
    IReservationRepository reservations,
    IChargerRepository chargers,
    TimeProvider time)
{
    public const int MaxScheduleRangeDays = 62;

    public async Task<Result<Reservation>> CreateAsync(CreateReservationCommand command, CancellationToken cancellationToken)
    {
        DateTimeOffset now = time.GetUtcNow();

        if (ReservationRules.Validate(command.Start, command.DurationHours, now) is { } validationError)
        {
            return validationError;
        }

        if (await chargers.GetByIdAsync(command.ChargerId, cancellationToken) is null)
        {
            return ReservationErrors.ChargerNotFound(command.ChargerId);
        }

        Reservation reservation = Reservation.Create(command.ChargerId, command.UserId, command.Start, command.DurationHours, now);

        if (await reservations.HasOverlapAsync(reservation.ChargerId, reservation.Start, reservation.End, cancellationToken))
        {
            return ReservationErrors.SlotTaken;
        }

        if (!await reservations.TryAddAsync(reservation, cancellationToken))
        {
            return ReservationErrors.SlotTaken;
        }

        return reservation;
    }

    public async Task<Result<Reservation>> GetForUserAsync(Guid id, string userId, CancellationToken cancellationToken)
    {
        Reservation? reservation = await reservations.GetByIdAsync(id, cancellationToken);

        return reservation is not null && reservation.UserId == userId
            ? reservation
            : ReservationErrors.NotFound;
    }

    public Task<IReadOnlyList<Reservation>> GetAllForUserAsync(string userId, CancellationToken cancellationToken) =>
        reservations.GetByUserAsync(userId, cancellationToken);

    public async Task<Result<IReadOnlyList<Reservation>>> GetScheduleAsync(
        int? chargerId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        if (from >= to || to - from > TimeSpan.FromDays(MaxScheduleRangeDays))
        {
            return ReservationErrors.InvalidRange(MaxScheduleRangeDays);
        }

        if (chargerId is { } id && await chargers.GetByIdAsync(id, cancellationToken) is null)
        {
            return ReservationErrors.ChargerNotFound(id);
        }

        IReadOnlyList<Reservation> result = await reservations.GetActiveInRangeAsync(chargerId, from.ToUniversalTime(), to.ToUniversalTime(), cancellationToken);
        return Result<IReadOnlyList<Reservation>>.Success(result);
    }

    public async Task<Result<Reservation>> CancelAsync(Guid id, string userId, CancellationToken cancellationToken)
    {
        Result<Reservation> found = await GetForUserAsync(id, userId, cancellationToken);
        if (!found.IsSuccess)
        {
            return found;
        }

        Reservation reservation = found.Value;
        Result cancelled = reservation.Cancel(time.GetUtcNow());
        if (!cancelled.IsSuccess)
        {
            return cancelled.Error;
        }

        await reservations.SaveChangesAsync(cancellationToken);
        return reservation;
    }
}
