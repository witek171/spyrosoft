namespace EvCharging.Core.Reservations;

public interface IReservationRepository
{
    Task<Reservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Reservation>> GetByUserAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Reservation>> GetActiveInRangeAsync(
        int? chargerId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken);

    Task<bool> HasOverlapAsync(int chargerId, DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken);

    Task<bool> TryAddAsync(Reservation reservation, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
