using Asp.Versioning;
using System.Security.Claims;
using backend.Application.Common.Exceptions;
using backend.Application.Common.Responses;
using backend.Application.DTOs.Auth;
using backend.Application.Interfaces.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Hosting;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IWebHostEnvironment _environment;

    private const string RefreshCookieName = "refreshToken";
    private const string RefreshCookiePath = "/api/v1/auth";
    private static readonly TimeSpan RefreshCookieLifetime = TimeSpan.FromDays(30);
    private readonly IValidator<ResendVerificationRequest> _resendValidator;
    private readonly IValidator<ForgotPasswordRequest> _forgotValidator;
    private readonly IValidator<ResetPasswordRequest> _resetValidator;
    private readonly IValidator<ChangePasswordRequest> _changeValidator;

    public AuthController(
        IAuthService authService,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<ResendVerificationRequest> resendValidator,
        IValidator<ForgotPasswordRequest> forgotValidator,
        IValidator<ResetPasswordRequest> resetValidator,
        IValidator<ChangePasswordRequest> changeValidator,
        IWebHostEnvironment environment)
    {
        _forgotValidator = forgotValidator;
        _resetValidator = resetValidator;
        _changeValidator = changeValidator;
        _environment = environment;
        _authService = authService;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _resendValidator = resendValidator;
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
    
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var validation = await _loginValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)));
        }

        var result = await _authService.LoginAsync(request, cancellationToken);
        SetRefreshCookie(result.RefreshToken);

        return Ok(ApiResponse<LoginResponse>.Ok(result.Response, "Login successful."));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        // The refresh token comes from the httpOnly cookie, so scripts on the page never see it.
        var refreshToken = Request.Cookies[RefreshCookieName] ?? string.Empty;

        var result = await _authService.RefreshAsync(refreshToken, cancellationToken);
        SetRefreshCookie(result.RefreshToken);

        return Ok(ApiResponse<LoginResponse>.Ok(result.Response, "Token refreshed."));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[RefreshCookieName] ?? string.Empty;
        await _authService.LogoutAsync(refreshToken, cancellationToken);
        DeleteRefreshCookie();

        return Ok(ApiResponse<object>.Ok(null, "Logged out."));
    }

    private void SetRefreshCookie(string refreshToken)
    {
        Response.Cookies.Append(RefreshCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            // Secure requires HTTPS. Local development runs over HTTP, so it's only on outside development.
            Secure = !_environment.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            Path = RefreshCookiePath,
            Expires = DateTimeOffset.UtcNow.Add(RefreshCookieLifetime)
        });
    }

    private void DeleteRefreshCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = !_environment.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            Path = RefreshCookiePath
        });
    }

    [HttpPost("resend-verification")]
    [EnableRateLimiting("resend-verification")]
    public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequest request, CancellationToken cancellationToken)
    {
        var validation = await _resendValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)));
        }

        await _authService.ResendVerificationAsync(request.Email, cancellationToken);

        // Same message whether or not the email exists, so this can't be used to find accounts.
        return Ok(ApiResponse<object>.Ok(null, "If an unverified account exists for that email, a new verification link has been sent."));
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(_forgotValidator, request, cancellationToken);

        await _authService.ForgotPasswordAsync(request.Email, cancellationToken);

        // Same message whether or not the email exists, so this can't be used to find accounts.
        return Ok(ApiResponse<object>.Ok(null, "If an account exists for that email, a password reset link has been sent."));
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(_resetValidator, request, cancellationToken);

        await _authService.ResetPasswordAsync(request.Token, request.NewPassword, cancellationToken);

        // Every session was logged out, including any in this browser.
        DeleteRefreshCookie();

        return Ok(ApiResponse<object>.Ok(null, "Your password has been reset. You can now log in."));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(_changeValidator, request, cancellationToken);

        var result = await _authService.ChangePasswordAsync(CurrentUserId(), request.CurrentPassword, request.NewPassword, cancellationToken);

        // Other sessions are logged out. This one gets fresh tokens so it stays signed in.
        SetRefreshCookie(result.RefreshToken);

        return Ok(ApiResponse<LoginResponse>.Ok(result.Response, "Password changed. You were logged out on other devices."));
    }

    private static async Task ValidateAsync<T>(IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)));
        }
    }

    private Guid CurrentUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedException("Invalid token.");

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId))
        {
            throw new UnauthorizedException("Invalid token.");
        }

        var profile = await _authService.GetCurrentUserAsync(userId, cancellationToken);

        return Ok(ApiResponse<UserProfileResponse>.Ok(profile, "Profile loaded."));
    }
}
