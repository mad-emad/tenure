using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Announcements.Domain;

/// <summary>One person's like of an announcement; the key is the one-like rule (03-data-model.md DM-132).</summary>
public sealed class AnnouncementLike : ITenantOwned
{
    private AnnouncementLike() { } // for EF Core

    public AnnouncementLike(Guid announcementId, Guid employeeId, DateTimeOffset createdAt)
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
