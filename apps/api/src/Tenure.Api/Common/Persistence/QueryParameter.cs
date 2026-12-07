using System.Linq.Expressions;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// A per-request value inside a hand-built expression. EF Core inlines an
/// <see cref="Expression.Constant(object)"/> into the SQL as a literal, which makes every value
/// a new query plan; a captured variable becomes a SQL parameter instead (05-architecture.md
/// API-35).
/// </summary>
public static class QueryParameter
{
    public static Expression Of<TValue>(TValue value)
    {
        Expression<Func<TValue>> captured = () => value;
        return captured.Body;
    }
}
