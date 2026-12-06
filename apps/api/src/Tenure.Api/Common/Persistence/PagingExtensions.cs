using Microsoft.EntityFrameworkCore;

namespace Tenure.Api.Common.Persistence;

public static class PagingExtensions
{
    /// <summary>The page with the real total; a page past the end has empty items (API-57).</summary>
    public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(
        this IQueryable<T> query,
        PagedRequest paging,
        CancellationToken ct
    )
    {
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((paging.PageNumber - 1) * paging.Size)
            .Take(paging.Size)
            .ToListAsync(ct);
        return new PagedResponse<T>(items, total, paging.PageNumber, paging.Size);
    }
}
