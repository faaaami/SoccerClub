using Asp.Versioning;
using System.Globalization;
using backend.Application.Common.Exceptions;
using backend.Application.Common.Responses;
using backend.Application.DTOs.Admin;
using backend.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/dashboard")]
[Authorize(Policy = "AdminOnly")]
public class AdminDashboardController : ControllerBase
{
    private readonly IAdminDashboardService _dashboard;

    public AdminDashboardController(IAdminDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? from, [FromQuery] string? to, CancellationToken cancellationToken)
    {
        var result = await _dashboard.GetDashboardAsync(
            ParseDate(from, "from"),
            ParseDate(to, "to"),
            cancellationToken);

        return Ok(ApiResponse<AdminDashboardResponse>.Ok(result, "Dashboard loaded."));
    }

    private static DateOnly? ParseDate(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new ValidationException($"'{name}' must be in yyyy-MM-dd format.");
        }

        return date;
    }
}