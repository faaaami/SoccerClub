using Microsoft.EntityFrameworkCore;
using backend.Domain.Entities;
using backend.Infrastructure.Persistence.Configurations;

namespace backend.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }


    public DbSet<User> Users => Set<User>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens => Set<EmailVerificationToken>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Ground> Grounds => Set<Ground>();
    public DbSet<GroundPhoto> GroundPhotos => Set<GroundPhoto>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BlockedSlot> BlockedSlots => Set<BlockedSlot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new EmailVerificationTokenConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new PasswordResetTokenConfiguration());
        modelBuilder.ApplyConfiguration(new BookingConfiguration());
        modelBuilder.ApplyConfiguration(new BlockedSlotConfiguration());
        modelBuilder.ApplyConfiguration(new GroundConfiguration());
        modelBuilder.ApplyConfiguration(new GroundPhotoConfiguration());
        
    }
}