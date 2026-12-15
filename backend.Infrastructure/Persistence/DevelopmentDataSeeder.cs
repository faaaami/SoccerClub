using backend.Domain.Entities;
using backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence;

public static class DevelopmentDataSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        // Only adds sample grounds when the table is empty.
        if (await db.Grounds.AnyAsync())
        {
            return;
        }

        db.Grounds.AddRange(
            new Ground
            {
                Name = "Al Nahda Arena",
                Description = "Floodlit 5-a-side pitch with artificial turf.",
                Address = "Al Nahda, Dubai",
                Emirate = UaeEmirate.Dubai,
                HourlyRate = 250m,
                OpeningTime = new TimeOnly(8, 0),
                ClosingTime = new TimeOnly(23, 0),
                Photos = { new GroundPhoto { ImageUrl = "https://picsum.photos/seed/nahda/800/500", SortOrder = 0 } }
            },
            new Ground
            {
                Name = "Corniche Sports Hub",
                Description = "Seaside pitches with changing rooms and parking.",
                Address = "Corniche Road, Abu Dhabi",
                Emirate = UaeEmirate.AbuDhabi,
                HourlyRate = 300m,
                OpeningTime = new TimeOnly(7, 0),
                ClosingTime = new TimeOnly(22, 0),
                Photos = { new GroundPhoto { ImageUrl = "https://picsum.photos/seed/corniche/800/500", SortOrder = 0 } }
            },
            new Ground
            {
                Name = "Sharjah Star Pitch",
                Description = "Indoor pitch, good for evening games.",
                Address = "Al Majaz, Sharjah",
                Emirate = UaeEmirate.Sharjah,
                HourlyRate = 200m,
                AllowsNinetyMinutes = false,
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(23, 30),
                Photos = { new GroundPhoto { ImageUrl = "https://picsum.photos/seed/sharjah/800/500", SortOrder = 0 } }
            },
            new Ground
            {
                Name = "Marina Kickers",
                Description = null,
                Address = "Dubai Marina",
                Emirate = UaeEmirate.Dubai,
                HourlyRate = 275m,
                OpeningTime = new TimeOnly(10, 0),
                ClosingTime = new TimeOnly(22, 0)
            });

        await db.SaveChangesAsync();
    }
}