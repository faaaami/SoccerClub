using backend.Domain.Enums;

namespace backend.Domain.Entities;

public class Ground
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Address { get; set; } = string.Empty;
    public UaeEmirate Emirate { get; set; }

    // AED per hour.
    public decimal HourlyRate { get; set; }

    public bool AllowsSixtyMinutes { get; set; } = true;
    public bool AllowsNinetyMinutes { get; set; } = true;

    // UAE local time.
    public TimeOnly OpeningTime { get; set; }
    public TimeOnly ClosingTime { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<GroundPhoto> Photos { get; set; } = new List<GroundPhoto>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<BlockedSlot> BlockedSlots { get; set; } = new List<BlockedSlot>();
}