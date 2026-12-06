using System.Linq.Expressions;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// A list's allowed sort keys and its default (05-architecture.md API-58). An unknown key is 400
/// on <c>sort</c>; every sort ends with the id, so paging is stable.
/// </summary>
public sealed class SortKeys<T>(string defaultKey)
    : Dictionary<string, Expression<Func<T, object?>>>(StringComparer.Ordinal)
{
    public string DefaultKey { get; } = defaultKey;
}
