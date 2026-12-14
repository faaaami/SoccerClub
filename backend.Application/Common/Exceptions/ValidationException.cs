namespace backend.Application.Common.Exceptions;

// Thrown when input breaks a business rule. Maps to HTTP 400.
public class ValidationException : Exception
{
    public ValidationException(string message) : base(message)
    {
    }
}
