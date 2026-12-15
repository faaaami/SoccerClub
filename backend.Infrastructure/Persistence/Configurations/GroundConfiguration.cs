using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Infrastructure.Persistence.Configurations;

public class GroundConfiguration : IEntityTypeConfiguration<Ground>
{
    public void Configure(EntityTypeBuilder<Ground> builder)
    {
        builder.ToTable("Grounds", t =>
        {
            t.HasCheckConstraint("CK_Grounds_HourlyRate_Positive", "\"HourlyRate\" > 0");
            t.HasCheckConstraint("CK_Grounds_AtLeastOneDuration", "\"AllowsSixtyMinutes\" OR \"AllowsNinetyMinutes\"");
            t.HasCheckConstraint("CK_Grounds_ClosingAfterOpening", "\"ClosingTime\" > \"OpeningTime\"");
        });

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(g => g.Description)
            .HasMaxLength(2000);

        builder.Property(g => g.Address)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(g => g.Emirate)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(g => g.HourlyRate)
            .HasPrecision(10, 2);

        builder.Property(g => g.OpeningTime)
            .HasColumnType("time");

        builder.Property(g => g.ClosingTime)
            .HasColumnType("time");

        // Speeds up the list page, which filters by active status and emirate.
        builder.HasIndex(g => new { g.IsActive, g.Emirate });
    }
}