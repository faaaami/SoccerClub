namespace backend.Domain.Entities;

public class BlockedSlot
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroundId { get; set; }
    public Ground Ground { get; set; } = null!;

    // UTC.
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }

    public string? Reason { get; set; }

    public Guid CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
