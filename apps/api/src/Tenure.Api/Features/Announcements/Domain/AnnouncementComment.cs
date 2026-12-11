using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Announcements.Domain;

/// <summary>
/// A comment on an announcement, or a reply to a comment one level deep (03-data-model.md DM-131;
/// the depth is an application rule, DM-158).
/// </summary>
public sealed class AnnouncementComment : ITenantOwned, IAudited
{
    public const int BodyMaxLength = 2000;

    private AnnouncementComment() { } // for EF Core

    public AnnouncementComment(
        Guid announcementId,
        Guid? parentCommentId,
        Guid authorId,
        string body
    )
    {
        Id = Guid.CreateVersion7();
        AnnouncementId = announcementId;
        ParentCommentId = parentCommentId;
        AuthorId = authorId;
        Body = body;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid AnnouncementId { get; private set; }

    /// <summary>Set for a reply.</summary>
    public Guid? ParentCommentId { get; private set; }

    public Guid AuthorId { get; private set; }

    /// <summary>Plain text.</summary>
    public string Body { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Updates the comment body (ANN-12).</summary>
    public void Change(string body) => Body = body;
}
