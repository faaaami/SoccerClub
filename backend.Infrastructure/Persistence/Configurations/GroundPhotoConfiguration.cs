using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Infrastructure.Persistence.Configurations;

public class GroundPhotoConfiguration : IEntityTypeConfiguration<GroundPhoto>
{
    public void Configure(EntityTypeBuilder<GroundPhoto> builder)
    {
        builder.ToTable("GroundPhotos");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.ImageUrl)
            .IsRequired()
            .HasMaxLength(500);

        // No two photos on the same ground can have the same position.
        builder.HasIndex(p => new { p.GroundId, p.SortOrder })
            .IsUnique();

        // Deleting a ground also deletes its photos.
        builder.HasOne(p => p.Ground)
            .WithMany(g => g.Photos)
            .HasForeignKey(p => p.GroundId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}