using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// The query parameters of every paged list (05-architecture.md API-57 to API-59), bound with
/// <c>[AsParameters]</c>.
/// </summary>
public sealed record PagedRequest
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 100;

    /// <summary>1-based page number.</summary>
    [Range(1, int.MaxValue)]
    public int? Page { get; init; }

    [Range(1, MaxPageSize)]
    public int? PageSize { get; init; }

    /// <summary>One sort key, optionally prefixed with <c>-</c> for descending.</summary>
    [StringLength(64)]
    public string? Sort
    {
        get;
        init => field = TextInput.Clean(value);
    }

    /// <summary>Case-insensitive "contains" search on the fields the list documents.</summary>
    [StringLength(MaxSearchLength)]
    public string? Q
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public int PageNumber => Page ?? 1;

    public int Size => PageSize ?? DefaultPageSize;
}
