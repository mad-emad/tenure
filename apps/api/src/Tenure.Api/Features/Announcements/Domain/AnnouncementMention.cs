using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Announcements.Domain;

/// <summary>A person mentioned in an announcement; the stored set is the recipient list of its mention notifications (03-data-model.md DM-133).</summary>
public sealed class AnnouncementMention : ITenantOwned
{
    private AnnouncementMention() { } // for EF Core

    public AnnouncementMention(Guid announcementId, Guid employeeId, DateTimeOffset createdAt)
    {
        AnnouncementId = announcementId;
        EmployeeId = employeeId;
        CreatedAt = createdAt;
    }

    public Guid AnnouncementId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public DateTimeOffset CreatedAt { get; private set; }
}
