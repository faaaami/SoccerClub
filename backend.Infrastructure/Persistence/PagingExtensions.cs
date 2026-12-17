using backend.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence;

public static class PagingExtensions
{
    // Runs two queries: COUNT(*) for the total, then OFFSET/LIMIT for the rows.
    // The query must already be ordered, and the order must be unique (end with Id),
    // otherwise rows with equal sort values can repeat or go missing between pages.
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var total = await query.CountAsync(cancellationToken);

        // Past the last page: return an empty page, but still the real total.
        if (total == 0 || page.Skip >= total)
        {
            return new PagedResult<T>([], page.Page, page.PageSize, total);
        }

        var items = await query
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, page.Page, page.PageSize, total);
    }
}
