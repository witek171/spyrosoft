using EvCharging.Core.Chargers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EvCharging.Infrastructure.Persistence.Configurations;

internal sealed class ChargerConfiguration : IEntityTypeConfiguration<Charger>
{
    public void Configure(EntityTypeBuilder<Charger> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedOnAdd();
        builder.Property(c => c.Code).HasMaxLength(16).IsRequired();
        builder.HasIndex(c => c.Code).IsUnique();
        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Location).HasMaxLength(200).IsRequired();
        builder.Property(c => c.PowerKw).HasPrecision(5, 1);
        builder.Property(c => c.ConnectorType).HasMaxLength(20).IsRequired();

        builder.HasData(ChargerSeed.All);
    }
}

internal static class ChargerSeed
{
    public static readonly Charger[] All =
    [
        new() { Id = 1, Code = "LDN-01", Name = "London King's Cross", Location = "Goods Way, London N1C 4UR", PowerKw = 150m, ConnectorType = "CCS2" },
        new() { Id = 2, Code = "LDN-02", Name = "London Canary Wharf", Location = "Canada Square, London E14 5AB", PowerKw = 50m, ConnectorType = "CCS2" },
        new() { Id = 3, Code = "MAN-01", Name = "Manchester Piccadilly", Location = "Ducie Street, Manchester M1 2JW", PowerKw = 22m, ConnectorType = "Type 2" },
        new() { Id = 4, Code = "EDI-01", Name = "Edinburgh Waverley", Location = "Market Street, Edinburgh EH1 1BB", PowerKw = 100m, ConnectorType = "CCS2" },
        new() { Id = 5, Code = "BRS-01", Name = "Bristol Temple Meads", Location = "Station Approach, Bristol BS1 6QF", PowerKw = 7.4m, ConnectorType = "Type 2" },
    ];
}
