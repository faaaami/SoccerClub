using backend.Domain.Enums;

namespace backend.Domain.Entities;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid GroundId { get; set; }
    public Ground Ground { get; set; } = null!;

    // UTC.
    public DateTime SlotStartUtc { get; set; }
    public DateTime SlotEndUtc { get; set; }

    public int DurationMinutes { get; set; }

    // Price at the time of booking, in AED.
    public decimal Price { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAtUtc { get; set; }

    public Guid? CancelledByUserId { get; set; }
    public User? CancelledByUser { get; set; }
}
