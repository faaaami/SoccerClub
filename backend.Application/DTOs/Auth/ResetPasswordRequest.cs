namespace backend.Application.DTOs.Auth;

// Token is the one from the emailed link.
public record ResetPasswordRequest(string Token, string NewPassword);
