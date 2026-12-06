using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Announcements.Domain;

/// <summary>A person mentioned in an announcement comment (03-data-model.md DM-133).</summary>
public sealed class AnnouncementCommentMention : ITenantOwned
{
    private AnnouncementCommentMention() { } // for EF Core

    public AnnouncementCommentMention(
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
