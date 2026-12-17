using backend.Application.Common.Exceptions;

namespace backend.Application.Common.Paging;

// Which page of a list the client wants. Pages start at 1.
public sealed record PageRequest
{
    public const int DefaultPageSize = 12;
    public const int MaxPageSize = 100;

    public int Page { get; }
    public int PageSize { get; }

    // How many rows the database skips before this page starts.
    public int Skip => (Page - 1) * PageSize;

    // Null values use the defaults. Out-of-range values are a 400, not silently changed,
    // so a client bug shows up instead of returning a page the client didn't ask for.
    public PageRequest(int? page = null, int? pageSize = null)
    {
        var requestedPage = page ?? 1;
        var requestedSize = pageSize ?? DefaultPageSize;

        if (requestedPage < 1)
        {
            throw new ValidationException("Page must be 1 or more.");
        }

        if (requestedSize < 1 || requestedSize > MaxPageSize)
        {
            throw new ValidationException($"Page size must be between 1 and {MaxPageSize}.");
        }

        Page = requestedPage;
        PageSize = requestedSize;
    }
}
