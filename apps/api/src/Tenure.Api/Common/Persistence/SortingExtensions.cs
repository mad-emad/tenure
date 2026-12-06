using System.Linq.Expressions;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.Persistence;

public static class SortingExtensions
{
    /// <summary>Applies <c>sort</c> (<c>name</c> or <c>-name</c>) and the id tie-breaker (API-58).</summary>
    public static IOrderedQueryable<T> SortBy<T>(
        this IQueryable<T> query,
        string? sort,
        SortKeys<T> keys
    )
    {
        var requested = string.IsNullOrWhiteSpace(sort) ? keys.DefaultKey : sort.Trim();
        var descending = requested.Length > 0 && requested[0] == '-';
        var key = descending ? requested[1..] : requested;
        if (!keys.TryGetValue(key, out var selector))
        {
            throw new InvalidRequestException(
                "sort",
                $"Sort by one of: {string.Join(", ", keys.Keys.Order(StringComparer.Ordinal))}."
            );
        }

        var ordered = descending ? query.OrderByDescending(selector) : query.OrderBy(selector);
        var parameter = Expression.Parameter(typeof(T), "x");
        var id = Expression.Lambda<Func<T, Guid>>(Expression.Property(parameter, "Id"), parameter);
        return descending ? ordered.ThenByDescending(id) : ordered.ThenBy(id);
    }
}
