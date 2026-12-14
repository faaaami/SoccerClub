using backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;

namespace backend.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;

    public HealthController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var databaseReachable = await CanReachDatabaseAsync(cancellationToken);

        var body = new
        {
            status = databaseReachable ? "Healthy" : "Unhealthy",
            database = databaseReachable ? "Connected" : "Unavailable",
            timestampUtc = DateTime.UtcNow
        };

        return databaseReachable ? Ok(body) : StatusCode(StatusCodes.Status503ServiceUnavailable, body);
    }

    private async Task<bool> CanReachDatabaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _db.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            return false;
        }
    }
    
}
