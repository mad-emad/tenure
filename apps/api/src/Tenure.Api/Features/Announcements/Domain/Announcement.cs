using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Announcements.Domain;

/// <summary>A post by an Admin to everyone or to an audience, evaluated live (03-data-model.md DM-130).</summary>
public sealed class Announcement : ITenantOwned, IAudited
{
    public const int TitleMaxLength = 200;
    public const int BodyMaxLength = 5000;

    private Announcement() { } // for EF Core

    public Announcement(Guid authorId, string title, string body)
        : this(authorId, title, body, AudienceScope.Everyone, []) { }

    public Announcement(
        Guid authorId,
        string title,
        string body,
        AudienceScope audienceScope,
        Guid[] audienceIds
    )
    {
        Id = Guid.CreateVersion7();
        AuthorId = authorId;
        Change(title, body, audienceScope, audienceIds);
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor

    /// <summary>Only the author edits.</summary>
    public Guid AuthorId { get; private set; }

    public string Title { get; private set; } = "";

    /// <summary>Plain text; rendered as text, never as HTML.</summary>
    public string Body { get; private set; } = "";

    public AudienceScope AudienceScope { get; private set; } = AudienceScope.Everyone;
    public Guid[] AudienceIds { get; private set; } = [];

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Updates the editable fields; the handler has validated the audience (ANN-03, ANN-07).</summary>
    public void Change(string title, string body, AudienceScope audienceScope, Guid[] audienceIds)
    {
        Title = title;
        Body = body;
        AudienceScope = audienceScope;
        AudienceIds = audienceIds;
    }
}
