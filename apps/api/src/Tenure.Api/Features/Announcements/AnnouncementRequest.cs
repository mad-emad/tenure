using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>The fields of an announcement when creating or editing (ANN-02, ANN-03, ANN-07).</summary>
public sealed record AnnouncementRequest
{
    [Required, StringLength(Announcement.TitleMaxLength)]
    public required string Title
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [Required, StringLength(Announcement.BodyMaxLength)]
    public required string Body
    {
        get;
        init => field = TextInput.Clean(value);
    }

    [Required]
    public required AudienceScope? AudienceScope { get; init; }

    /// <summary>The companies, departments or people the scope names; empty for everyone.</summary>
    [MaxLength(AnnouncementsRules.MaxAudienceIds)]
    public IReadOnlyList<Guid>? AudienceIds { get; init; }
}

/// <summary>Paging parameters for ordered feeds that do not take search or custom sort.</summary>
public sealed record PageOnlyQuery
{
    [Range(1, int.MaxValue)]
    public int? Page { get; init; }

    [Range(1, PagedRequest.MaxPageSize)]
    public int? PageSize { get; init; }

    public PagedRequest ToPagedRequest(int defaultPageSize) =>
        new() { Page = Page, PageSize = PageSize ?? defaultPageSize };
}
