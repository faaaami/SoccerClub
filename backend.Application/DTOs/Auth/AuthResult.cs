namespace backend.Application.DTOs.Auth;

// Returned by the service. The controller sends the refresh token as an httpOnly cookie, not in the body.
public record AuthResult(LoginResponse Response, string RefreshToken);
