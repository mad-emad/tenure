using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>One holiday date in a holiday set (03-data-model.md DM-67).</summary>
public sealed class Holiday : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;

    private Holiday() { } // for EF Core

    public Holiday(Guid holidaySetId, DateOnly date, string name)
    {
        Id = Guid.CreateVersion7();
        HolidaySetId = holidaySetId;
        Date = date;
        Name = name;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid HolidaySetId { get; private set; }
    public DateOnly Date { get; private set; }
    public string Name { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void Rename(string name) => Name = name;
}
