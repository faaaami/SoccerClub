using Asp.Versioning;
using System.Security.Claims;
using backend.Application.Common.Responses;
using backend.Application.DTOs.Admin.BlockedSlots;
using backend.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/blocked-slots")]
[Authorize(Policy = "AdminOnly")]
public class AdminBlockedSlotsController : ControllerBase
{
    private readonly IAdminBlockedSlotService _slots;

    public AdminBlockedSlotsController(IAdminBlockedSlotService slots)
    {
        _slots = slots;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid? groundId, [FromQuery] string? date, CancellationToken cancellationToken)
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

        var slots = await _slots.ListAsync(groundId, day, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<BlockedSlotResponse>>.Ok(slots, "Blocked slots loaded."));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var slot = await _slots.GetAsync(id, cancellationToken);
        return Ok(ApiResponse<BlockedSlotResponse>.Ok(slot, "Blocked slot loaded."));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BlockedSlotRequest request, CancellationToken cancellationToken)
    {
        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var slot = await _slots.CreateAsync(adminId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<BlockedSlotResponse>.Ok(slot, "Block created."));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] BlockedSlotRequest request, CancellationToken cancellationToken)
    {
        var slot = await _slots.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<BlockedSlotResponse>.Ok(slot, "Block updated."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _slots.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Block removed."));
    }
}