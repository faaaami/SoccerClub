namespace backend.Application.Common.Exceptions;

// Thrown when an action clashes with existing data, e.g. a duplicate email. Maps to HTTP 409.
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
