namespace backend.Domain.Entities;

public class GroundPhoto
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid GroundId { get; set; }
    public Ground Ground { get; set; } = null!;

    public string ImageUrl { get; set; } = string.Empty;

    // Lowest number is the main photo.
    public int SortOrder { get; set; }
}