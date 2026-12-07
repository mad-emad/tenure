using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// Id resolution (05-architecture.md §3.6 item 5, 04-security.md ISO-12, ISO-13) and the
/// search helper (API-35). Every lookup goes through the filtered context, so an id of another
/// organization is not found.
/// </summary>
public static class QueryableExtensions
{
    /// <summary>Resolves a route id; 404 <c>common.not_found</c> when it does not resolve.</summary>
    public static async Task<T> RequireAsync<T>(this AppDbContext db, Guid id, CancellationToken ct)
        where T : class =>
        await db.Set<T>().SingleOrDefaultAsync(ById<T>(id), ct)
        ?? throw new DomainException(CommonErrors.NotFound);

    /// <summary>Resolves an id from the body; 422 <c>common.invalid_reference</c> naming <paramref name="field"/>.</summary>
    public static async Task<T> RequireReferenceAsync<T>(
        this AppDbContext db,
        Guid id,
        string field,
        CancellationToken ct
    )
        where T : class =>
        await db.Set<T>().SingleOrDefaultAsync(ById<T>(id), ct)
        ?? throw DomainException.InvalidReference(field);

    /// <summary>
    /// Resolves a list of body ids as a set: duplicates removed, every member must resolve, and
    /// the resolved rows are returned (ISO-12).
    /// </summary>
    public static async Task<IReadOnlyList<T>> RequireReferencesAsync<T>(
        this AppDbContext db,
        IEnumerable<Guid> ids,
        string field,
        CancellationToken ct
    )
        where T : class
    {
        var wanted = ids.Distinct().ToList();
        if (wanted.Count == 0)
        {
            return [];
        }

        var found = await db.Set<T>().Where(IdIn<T>(wanted)).ToListAsync(ct);
        if (found.Count != wanted.Count)
        {
            throw DomainException.InvalidReference(field);
        }

        return found;
    }

    /// <summary>
    /// Case-insensitive "contains" on any of the columns; a no-op for an empty <paramref name="q"/>
    /// (API-35). Each column is compared under the default collation, because PostgreSQL does not
    /// apply ILIKE to a non-deterministic one (DM-25). A nullable column may be searched; a null
    /// value never matches.
    /// </summary>
    public static IQueryable<T> WhereSearch<T>(
        this IQueryable<T> query,
        string? q,
        params Expression<Func<T, string?>>[] columns
    )
    {
        var text = q?.Trim();
        if (string.IsNullOrEmpty(text) || columns.Length == 0)
        {
            return query;
        }

        var pattern = SearchPattern.Contains(text);
        var parameter = Expression.Parameter(typeof(T), "x");
        Expression? any = null;
        foreach (var column in columns)
        {
            var value = new ParameterReplacer(column.Parameters[0], parameter).Visit(column.Body);
            var collated = Expression.Call(
                typeof(RelationalDbFunctionsExtensions),
                nameof(RelationalDbFunctionsExtensions.Collate),
                [typeof(string)],
                Expression.Constant(EF.Functions),
                value,
                Expression.Constant("default")
            );
            var like = Expression.Call(
                typeof(NpgsqlDbFunctionsExtensions),
                nameof(NpgsqlDbFunctionsExtensions.ILike),
                Type.EmptyTypes,
                Expression.Constant(EF.Functions),
                collated,
                QueryParameter.Of(pattern),
                Expression.Constant(SearchPattern.Escape)
            );
            any = any is null ? like : Expression.OrElse(any, like);
        }

        return query.Where(Expression.Lambda<Func<T, bool>>(any!, parameter));
    }

    internal static Expression<Func<T, bool>> IdIn<T>(List<Guid> ids)
    {
        var parameter = Expression.Parameter(typeof(T), "e");
        return Expression.Lambda<Func<T, bool>>(
            Expression.Call(
                typeof(Enumerable),
                nameof(Enumerable.Contains),
                [typeof(Guid)],
                QueryParameter.Of(ids),
                Expression.Property(parameter, "Id")
            ),
            parameter
        );
    }

    internal static Expression<Func<T, bool>> ById<T>(Guid id)
    {
        var parameter = Expression.Parameter(typeof(T), "e");
        return Expression.Lambda<Func<T, bool>>(
            Expression.Equal(Expression.Property(parameter, "Id"), QueryParameter.Of(id)),
            parameter
        );
    }

    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to)
        : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            node == from ? to : node;
    }
}
