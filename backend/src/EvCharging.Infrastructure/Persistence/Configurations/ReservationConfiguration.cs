using EvCharging.Core.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EvCharging.Infrastructure.Persistence.Configurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public const string NoOverlapConstraint = "ex_reservations_no_overlap";

    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.UserId).HasMaxLength(64).IsRequired();
        builder.Property(r => r.Start).HasColumnName("start_time");
        builder.Property(r => r.End).HasColumnName("end_time");
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
        builder.Ignore(r => r.DurationHours);

        builder.HasOne(r => r.Charger)
            .WithMany()
            .HasForeignKey(r => r.ChargerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.UserId);
        builder.HasIndex(r => new { r.ChargerId, r.Start });

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_reservations_end_after_start", "end_time > start_time");
            t.HasCheckConstraint("ck_reservations_status", "status IN ('Active', 'Cancelled')");
        });
    }
}
