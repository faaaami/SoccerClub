using Asp.Versioning;
using backend.Application.Common.Responses;
using backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;

namespace backend.Api.Controllers;

[ApiController]
[ApiVersionNeutral]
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

        if (!databaseReachable)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                ApiResponse<object>.Fail("Database is unavailable."));
        }

        var data = new
        {
            status = "Healthy",
            database = "Connected",
            timestampUtc = DateTime.UtcNow
        };

        return Ok(ApiResponse<object>.Ok(data, "Service is healthy."));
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
