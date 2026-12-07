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
        // In 64 bits, because any page number up to int.MaxValue is valid (X-20).
        var offset = (long)(paging.PageNumber - 1) * paging.Size;
        if (offset >= total)
        {
            return new PagedResponse<T>([], total, paging.PageNumber, paging.Size);
        }

        var items = await query.Skip((int)offset).Take(paging.Size).ToListAsync(ct);
        return new PagedResponse<T>(items, total, paging.PageNumber, paging.Size);
    }
}
