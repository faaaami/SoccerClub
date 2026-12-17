using Asp.Versioning;
using backend.Application.Common.Paging;
using System.Security.Claims;
using backend.Application.Common.Responses;
using backend.Application.DTOs.Admin.Bookings;
using backend.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/bookings")]
[Authorize(Policy = "AdminOnly")]
public class AdminBookingsController : ControllerBase
{
    private readonly IAdminBookingService _bookings;

    public AdminBookingsController(IAdminBookingService bookings)
    {
        _bookings = bookings;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? groundId,
        [FromQuery] string? date,
        [FromQuery] Guid? userId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        DateOnly? day = null;
        if (!string.IsNullOrEmpty(date))
        {
            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var parsed))
            {
                return BadRequest(ApiResponse<object>.Fail("'date' must be in yyyy-MM-dd format."));
            }
            day = parsed;
        }

        var rows = await _bookings.ListPageAsync(groundId, day, userId, status, search, new PageRequest(page, pageSize), cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminBookingResponse>>.Ok(rows, "Bookings loaded."));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var booking = await _bookings.GetAsync(id, cancellationToken);
        return Ok(ApiResponse<AdminBookingResponse>.Ok(booking, "Booking loaded."));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Reschedule(Guid id, [FromBody] RescheduleBookingRequest request, CancellationToken cancellationToken)
    {
        var booking = await _bookings.RescheduleAsync(id, request, cancellationToken);
        return Ok(ApiResponse<AdminBookingResponse>.Ok(booking, "Booking moved."));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var booking = await _bookings.CancelAsync(adminId, id, cancellationToken);
        return Ok(ApiResponse<AdminBookingResponse>.Ok(booking, "Booking cancelled."));
    }
}
