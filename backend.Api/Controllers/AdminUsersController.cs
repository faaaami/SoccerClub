using Asp.Versioning;
using backend.Application.Common.Paging;
using System.Security.Claims;
using backend.Application.Common.Responses;
using backend.Application.DTOs.Admin.Users;
using backend.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/users")]
[Authorize(Policy = "AdminOnly")]
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _users;

    public AdminUsersController(IAdminUserService users)
    {
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] string? verified,
        [FromQuery] string? active,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        if (!TryParseOptionalBool(verified, out var isVerified) || !TryParseOptionalBool(active, out var isActive))
        {
            return BadRequest(ApiResponse<object>.Fail("'verified' and 'active' must be true or false."));
        }

        var users = await _users.ListAsync(search, role, isVerified, isActive, new PageRequest(page, pageSize), cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminUserResponse>>.Ok(users, "Users loaded."));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var detail = await _users.GetAsync(id, cancellationToken);
        return Ok(ApiResponse<AdminUserDetailResponse>.Ok(detail, "User loaded."));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await _users.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AdminUserResponse>.Ok(user, "User created."));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await _users.UpdateAsync(CurrentAdminId(), id, request, cancellationToken);
        return Ok(ApiResponse<AdminUserResponse>.Ok(user, "User updated."));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetUserStatusRequest request, CancellationToken cancellationToken)
    {
        var user = await _users.SetStatusAsync(CurrentAdminId(), id, request.IsActive, cancellationToken);
        var message = request.IsActive ? "User activated." : "User deactivated.";
        return Ok(ApiResponse<AdminUserResponse>.Ok(user, message));
    }

    [HttpPost("{id:guid}/resend-verification")]
    public async Task<IActionResult> ResendVerification(Guid id, CancellationToken cancellationToken)
    {
        await _users.ResendVerificationAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Verification email sent."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _users.DeleteAsync(CurrentAdminId(), id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "User deleted."));
    }

    private Guid CurrentAdminId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Missing is fine (no filter). Anything other than true or false is a bad request.
    private static bool TryParseOptionalBool(string? value, out bool? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (bool.TryParse(value, out var parsed))
        {
            result = parsed;
            return true;
        }

        return false;
    }
}
