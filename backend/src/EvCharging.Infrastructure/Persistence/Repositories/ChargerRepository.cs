using EvCharging.Core.Chargers;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Infrastructure.Persistence.Repositories;

internal sealed class ChargerRepository(EvChargingDbContext db) : IChargerRepository
{
    public async Task<IReadOnlyList<Charger>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Chargers.AsNoTracking().OrderBy(c => c.Code).ToListAsync(cancellationToken);

    public Task<Charger?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Chargers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
}
