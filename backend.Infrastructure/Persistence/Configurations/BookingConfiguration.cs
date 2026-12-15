using backend.Domain.Entities;
using backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", t =>
        {
            t.HasCheckConstraint("CK_Bookings_DurationValid", "\"DurationMinutes\" IN (60, 90)");
            t.HasCheckConstraint("CK_Bookings_SlotLength",
                "\"SlotEndUtc\" = \"SlotStartUtc\" + (\"DurationMinutes\" * INTERVAL '1 minute')");
        });

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Price)
            .HasPrecision(10, 2);

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        // Only one confirmed booking can start at the same time on the same ground.
        // Overlaps of different start times are checked in the booking transaction (Module 4).
        builder.HasIndex(b => new { b.GroundId, b.SlotStartUtc })
            .IsUnique()
            .HasFilter("\"Status\" = 'Confirmed'");

        builder.HasIndex(b => new { b.UserId, b.Status });

        // Bookings are never deleted, so related rows are restricted, not cascaded.
        builder.HasOne(b => b.User)
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Ground)
            .WithMany(g => g.Bookings)
            .HasForeignKey(b => b.GroundId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.CancelledByUser)
            .WithMany()
            .HasForeignKey(b => b.CancelledByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
