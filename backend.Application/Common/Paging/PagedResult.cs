namespace backend.Application.Common.Paging;

// One page of a list, plus what the client needs to draw page controls.
// Sent inside ApiResponse.Data, so every list response keeps the usual envelope.
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    // Converts the rows (entities or query rows) into response DTOs, keeping the paging numbers.
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) =>
        new(Items.Select(map).ToList(), Page, PageSize, TotalCount);
}
