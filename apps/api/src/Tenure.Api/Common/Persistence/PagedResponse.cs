namespace Tenure.Api.Common.Persistence;

/// <summary>One page of a list (05-architecture.md API-57).</summary>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
