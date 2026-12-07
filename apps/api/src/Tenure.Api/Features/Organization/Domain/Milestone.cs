using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Organization.Domain;

/// <summary>A dated event on the About page (03-data-model.md DM-32).</summary>
public sealed class Milestone : ITenantOwned, IAudited
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int MinYear = 1800;
    public const int MaxYear = 2200;

    private Milestone() { } // for EF Core

    public Milestone(int year, string title, string description)
    {
        Id = Guid.CreateVersion7();
        Change(year, title, description);
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public int Year { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Sets the editable fields; the handler has checked the year (ORG-42).</summary>
    public void Change(int year, string title, string description)
    {
        Year = year;
        Title = title;
        Description = description;
    }
}
