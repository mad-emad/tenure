using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Hiring.Domain;

/// <summary>
/// A person being hired; not an employee until "Hire". The stage is derived, never stored
/// (03-data-model.md DM-120, DM-125).
/// </summary>
public sealed class Candidate : ITenantOwned, IAudited
{
    public const int NameMaxLength = 200;
    public const int EmailMaxLength = 256;
    public const int PhoneMaxLength = 30;
    public const int JobTitleMaxLength = 100;

    private Candidate() { } // for EF Core

    public Candidate(string name, string email)
    {
        Id = Guid.CreateVersion7();
        Name = name;
        Email = email;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";

    /// <summary>Becomes the new employee's sign-in email on "Hire".</summary>
    public string Email { get; private set; } = "";

    public string Phone { get; private set; } = "";

    /// <summary>The role applied for.</summary>
    public string JobTitle { get; private set; } = "";

    public Guid? DepartmentId { get; private set; }

    /// <summary>Set by "Hire" to the employee it created.</summary>
    public Guid? HiredEmployeeId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}
