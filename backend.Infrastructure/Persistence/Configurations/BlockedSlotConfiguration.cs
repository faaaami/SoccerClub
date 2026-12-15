using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Infrastructure.Persistence.Configurations;

public class BlockedSlotConfiguration : IEntityTypeConfiguration<BlockedSlot>
{
    public void Configure(EntityTypeBuilder<BlockedSlot> builder)
    {
        builder.ToTable("BlockedSlots", t =>
        {
            t.HasCheckConstraint("CK_BlockedSlots_EndAfterStart", "\"EndUtc\" > \"StartUtc\"");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Reason)
            .HasMaxLength(200);

        builder.HasIndex(s => new { s.GroundId, s.StartUtc });

        // Deleting a ground deletes its blocks. Users who created a block can't be deleted while it exists.
        builder.HasOne(s => s.Ground)
            .WithMany(g => g.BlockedSlots)
            .HasForeignKey(s => s.GroundId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.CreatedByUser)
            .WithMany()
            .HasForeignKey(s => s.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
