using EvCharging.Core.Reservations;
using EvCharging.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Npgsql;

namespace EvCharging.Infrastructure.Persistence.Repositories;

internal sealed class ReservationRepository(EvChargingDbContext db) : IReservationRepository
{
    public Task<Reservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Reservations.Include(r => r.Charger).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Reservation>> GetByUserAsync(string userId, CancellationToken cancellationToken) =>
        await db.Reservations
            .AsNoTracking()
            .Include(r => r.Charger)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Start)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Reservation>> GetActiveInRangeAsync(
        int? chargerId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        IQueryable<Reservation> query = db.Reservations
            .AsNoTracking()
            .Include(r => r.Charger)
            .Where(r => r.Status == ReservationStatus.Active && r.Start < to && r.End > from);

        if (chargerId is { } id)
        {
            query = query.Where(r => r.ChargerId == id);
        }

        return await query.OrderBy(r => r.Start).ToListAsync(cancellationToken);
    }

    public Task<bool> HasOverlapAsync(int chargerId, DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken) =>
        db.Reservations.AnyAsync(
            r => r.ChargerId == chargerId
                 && r.Status == ReservationStatus.Active
                 && r.Start < end
                 && r.End > start,
            cancellationToken);

    public async Task<bool> TryAddAsync(Reservation reservation, CancellationToken cancellationToken)
    {
        EntityEntry<Reservation> entry = db.Reservations.Add(reservation);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsOverlapViolation(ex))
        {
            entry.State = EntityState.Detached;
            return false;
        }

        await entry.Reference(r => r.Charger).LoadAsync(cancellationToken);
        return true;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private static bool IsOverlapViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException postgres
        && postgres.SqlState == PostgresErrorCodes.ExclusionViolation
        && postgres.ConstraintName == ReservationConfiguration.NoOverlapConstraint;
}
