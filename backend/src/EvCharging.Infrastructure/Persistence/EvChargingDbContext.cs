using EvCharging.Core.Chargers;
using EvCharging.Core.Reservations;
using Microsoft.EntityFrameworkCore;

namespace EvCharging.Infrastructure.Persistence;

public sealed class EvChargingDbContext(DbContextOptions<EvChargingDbContext> options) : DbContext(options)
{
    public DbSet<Charger> Chargers => Set<Charger>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EvChargingDbContext).Assembly);
    }
}
