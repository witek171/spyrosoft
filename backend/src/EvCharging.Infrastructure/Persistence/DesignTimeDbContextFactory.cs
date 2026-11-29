using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EvCharging.Infrastructure.Persistence;

internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EvChargingDbContext>
{
    public EvChargingDbContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<EvChargingDbContext> options = new DbContextOptionsBuilder<EvChargingDbContext>();
        DependencyInjection.ConfigureDbContext(options, "Host=localhost;Database=evcharging;Username=postgres;Password=postgres");
        return new EvChargingDbContext(options.Options);
    }
}
