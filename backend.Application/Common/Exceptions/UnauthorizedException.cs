namespace backend.Application.Common.Exceptions;

// Thrown when credentials are missing or invalid. Maps to HTTP 401.
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message)
    {
    }
}
