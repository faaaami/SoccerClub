using System.Globalization;
using backend.Application.Common.Responses;
using backend.Application.DTOs.Availability;
using backend.Application.DTOs.Grounds;
using backend.Application.Interfaces.Services;
using backend.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Api.Controllers;

[ApiController]
[Route("api/grounds")]
public class GroundsController : ControllerBase
{
    private readonly IGroundService _groundService;
    private readonly IAvailabilityService _availabilityService;

    public GroundsController(IGroundService groundService, IAvailabilityService availabilityService)
    {
        _groundService = groundService;
        _availabilityService = availabilityService;
    }

    [HttpGet]
    public async Task<IActionResult> GetGrounds([FromQuery] string? emirate, CancellationToken cancellationToken)
    {
        UaeEmirate? filter = null;

        if (!string.IsNullOrWhiteSpace(emirate))
        {
            if (!Enum.TryParse<UaeEmirate>(emirate, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            {
                throw new ValidationException("Unknown emirate.");
            }

            filter = parsed;
        }

        var grounds = await _groundService.GetGroundsAsync(filter, cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<GroundSummaryResponse>>.Ok(grounds, "Grounds loaded."));
    }

    // A malformed ID doesn't match this route, so it returns 404.
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetGround(Guid id, CancellationToken cancellationToken)
    {
        var ground = await _groundService.GetGroundAsync(id, cancellationToken);

        return Ok(ApiResponse<GroundDetailResponse>.Ok(ground, "Ground loaded."));
    }

    [HttpGet("{id:guid}/availability")]
    public async Task<IActionResult> GetAvailability(
        Guid id,
        [FromQuery] string? date,
        [FromQuery] int duration = 60,
        CancellationToken cancellationToken = default)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            throw new ValidationException("Date must be in yyyy-MM-dd format.");
        }

        if (duration != 60 && duration != 90)
        {
            throw new ValidationException("Duration must be 60 or 90 minutes.");
        }

        var availability = await _availabilityService.GetAvailabilityAsync(id, day, duration, cancellationToken);

        return Ok(ApiResponse<AvailabilityResponse>.Ok(availability, "Availability loaded."));
    }
}