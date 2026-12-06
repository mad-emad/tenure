using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Announcements.Domain;

/// <summary>One person's like of an announcement comment; the key is the one-like rule (03-data-model.md DM-132).</summary>
public sealed class AnnouncementCommentLike : ITenantOwned
{
    private AnnouncementCommentLike() { } // for EF Core

    public AnnouncementCommentLike(
        Guid announcementCommentId,
        Guid employeeId,
        DateTimeOffset createdAt
    )
    {
        AnnouncementCommentId = announcementCommentId;
        EmployeeId = employeeId;
        CreatedAt = createdAt;
    }

    public Guid AnnouncementCommentId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public DateTimeOffset CreatedAt { get; private set; }
}
