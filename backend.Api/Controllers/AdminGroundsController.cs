using Asp.Versioning;
using backend.Application.Common.Paging;
using backend.Application.Common.Responses;
using backend.Application.DTOs.Admin.Grounds;
using backend.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/grounds")]
[Authorize(Policy = "AdminOnly")]
public class AdminGroundsController : ControllerBase
{
    private readonly IAdminGroundService _grounds;

    public AdminGroundsController(IAdminGroundService grounds)
    {
        _grounds = grounds;
    }

    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string? search,
        [FromQuery] string? emirate,
        [FromQuery] string? active,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        var grounds = await _grounds.SearchAsync(search, emirate, active, new PageRequest(page, pageSize), cancellationToken);

        return Ok(ApiResponse<PagedResult<AdminGroundSummary>>.Ok(grounds, "Grounds loaded."));
    }

    // Id and name of every ground, for dropdowns (bookings filter, blocked slots).
    // Not paged: a dropdown needs them all, and each row is tiny.
    [HttpGet("options")]
    public async Task<IActionResult> Options(CancellationToken cancellationToken)
    {
        var options = await _grounds.GetOptionsAsync(cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<AdminGroundOption>>.Ok(options, "Ground options loaded."));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var ground = await _grounds.GetAsync(id, cancellationToken);

        return Ok(ApiResponse<AdminGroundDetail>.Ok(ground, "Ground loaded."));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] GroundDetailsRequest request, CancellationToken cancellationToken)
    {
        var ground = await _grounds.CreateAsync(request, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<AdminGroundDetail>.Ok(ground, "Ground created."));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] GroundDetailsRequest request, CancellationToken cancellationToken)
    {
        var ground = await _grounds.UpdateAsync(id, request, cancellationToken);

        return Ok(ApiResponse<AdminGroundDetail>.Ok(ground, "Ground updated."));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetGroundStatusRequest request, CancellationToken cancellationToken)
    {
        var ground = await _grounds.SetStatusAsync(id, request.IsActive, cancellationToken);

        var message = ground.IsActive ? "Ground activated." : "Ground deactivated.";
        return Ok(ApiResponse<AdminGroundDetail>.Ok(ground, message));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _grounds.DeleteAsync(id, cancellationToken);

        return Ok(ApiResponse<object>.Ok(null, "Ground deleted."));
    }

    [HttpGet("{id:guid}/photos")]
    public async Task<IActionResult> ListPhotos(Guid id, CancellationToken cancellationToken)
    {
        var photos = await _grounds.ListPhotosAsync(id, cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<AdminGroundPhoto>>.Ok(photos, "Photos loaded."));
    }

    [HttpPost("{id:guid}/photos")]
    public async Task<IActionResult> AddPhoto(Guid id, [FromBody] GroundPhotoRequest request, CancellationToken cancellationToken)
    {
        var photo = await _grounds.AddPhotoAsync(id, request, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<AdminGroundPhoto>.Ok(photo, "Photo added."));
    }

    [HttpPut("{id:guid}/photos/{photoId:guid}")]
    public async Task<IActionResult> UpdatePhoto(Guid id, Guid photoId, [FromBody] GroundPhotoRequest request, CancellationToken cancellationToken)
    {
        var photo = await _grounds.UpdatePhotoAsync(id, photoId, request, cancellationToken);

        return Ok(ApiResponse<AdminGroundPhoto>.Ok(photo, "Photo updated."));
    }

    [HttpDelete("{id:guid}/photos/{photoId:guid}")]
    public async Task<IActionResult> DeletePhoto(Guid id, Guid photoId, CancellationToken cancellationToken)
    {
        await _grounds.DeletePhotoAsync(id, photoId, cancellationToken);

        return Ok(ApiResponse<object>.Ok(null, "Photo removed."));
    }
}
