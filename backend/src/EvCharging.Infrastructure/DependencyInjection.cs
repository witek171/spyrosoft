using EvCharging.Core.Chargers;
using EvCharging.Core.Energy;
using EvCharging.Core.Reservations;
using EvCharging.Infrastructure.CarbonIntensity;
using EvCharging.Infrastructure.Persistence;
using EvCharging.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EvCharging.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Database";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<EvChargingDbContext>(options =>
        {
            string connectionString = configuration.GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is missing. Set ConnectionStrings__{ConnectionStringName}.");
            ConfigureDbContext(options, connectionString);
        });

        services.AddScoped<IChargerRepository, ChargerRepository>();
        services.AddScoped<IReservationRepository, ReservationRepository>();

        services.AddOptions<CarbonIntensityOptions>()
            .Bind(configuration.GetSection(CarbonIntensityOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMemoryCache();
        services.AddHttpClient<CarbonIntensityClient>((sp, client) =>
            {
                client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<CarbonIntensityOptions>>().Value.BaseUrl);
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            })
            .AddStandardResilienceHandler();
        services.AddTransient<IGenerationDataSource, CachedGenerationDataSource>();

        return services;
    }

    internal static void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention();

    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        EvChargingDbContext db = scope.ServiceProvider.GetRequiredService<EvChargingDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
