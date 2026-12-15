namespace backend.Application.DTOs.Availability;

// Times are UAE local time.
public record SlotResponse(TimeOnly Start, TimeOnly End, decimal Price, string Status);
