using Tenure.Api.Common.Errors;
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

    public Candidate(string name, string email, string? phone, string jobTitle, Guid? departmentId)
        : this(name, email)
    {
        Phone = phone ?? "";
        JobTitle = jobTitle;
        DepartmentId = departmentId;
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

    /// <summary>Whether the candidate has already become an employee (HIRE-05).</summary>
    public bool IsHired => HiredEmployeeId is not null;

    /// <summary>Refuses any edit, task change, offer change or delete after hiring (HIRE-05, HIRE-44).</summary>
    public void EnsureNotHired()
    {
        if (IsHired)
        {
            throw DomainException.StateChanged(CandidateStage.Hired);
        }
    }

    /// <summary>Updates candidate details while not yet hired (HIRE-01, HIRE-05).</summary>
    public void Change(
        string name,
        string email,
        string? phone,
        string jobTitle,
        Guid? departmentId
    )
    {
        EnsureNotHired();
        Name = name;
        Email = email;
        Phone = phone ?? "";
        JobTitle = jobTitle;
        DepartmentId = departmentId;
    }

    /// <summary>Links the candidate to the newly created employee in the same transaction (HIRE-42).</summary>
    public void MarkHired(Guid employeeId)
    {
        EnsureNotHired();
        HiredEmployeeId = employeeId;
    }
}
