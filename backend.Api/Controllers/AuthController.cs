using backend.Application.Common.Responses;
using backend.Application.DTOs.Auth;
using backend.Application.Interfaces.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<RegisterRequest> _registerValidator;

    public AuthController(IAuthService authService, IValidator<RegisterRequest> registerValidator)
    {
        _authService = authService;
        _registerValidator = registerValidator;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var validation = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)));
        }

        await _authService.RegisterAsync(request, cancellationToken);

        return Ok(ApiResponse<object>.Ok(null, "Registration successful. Check your email to verify your account."));
    }

    [HttpGet("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromQuery] string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ValidationException("Verification token is required.");
        }

        await _authService.VerifyEmailAsync(token, cancellationToken);

        return Ok(ApiResponse<object>.Ok(null, "Email verified. You can now log in."));
    }
}
