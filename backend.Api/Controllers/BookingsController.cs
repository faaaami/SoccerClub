using Asp.Versioning;
using backend.Application.Common.Paging;
using System.Security.Claims;
using backend.Application.Common.Exceptions;
using backend.Application.Common.Responses;
using backend.Application.DTOs.Bookings;
using backend.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/bookings")]
[Authorize(Policy = "VerifiedUser")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var booking = await _bookingService.CreateAsync(CurrentUserId(), request, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<BookingResponse>.Ok(booking, "Booking confirmed."));
    }

    // GET /api/v1/bookings/mine?scope=upcoming&page=1&pageSize=10
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(
        [FromQuery] string scope = "upcoming",
        [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null,
        CancellationToken cancellationToken = default)
    {
        var bookings = await _bookingService.GetMineAsync(CurrentUserId(), scope, new PageRequest(page, pageSize), cancellationToken);

        return Ok(ApiResponse<PagedResult<BookingResponse>>.Ok(bookings, "Bookings loaded."));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var booking = await _bookingService.CancelAsync(CurrentUserId(), id, cancellationToken);

        return Ok(ApiResponse<BookingResponse>.Ok(booking, "Booking cancelled."));
    }

    private Guid CurrentUserId()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            throw new UnauthorizedException("Invalid token.");
        }

        return userId;
    }
}
