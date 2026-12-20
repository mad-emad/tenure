using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The Organization module's test builders (07-testing.md TEST-14): departments, and the records
/// that put a department in use (02-rules/organization.md ORG-23).
/// </summary>
public static class DepartmentBuilders
{
    public static async Task<Guid> AddDepartmentAsync(
        this TestOrganization organization,
        string name,
        CancellationToken ct,
        string description = ""
    )
    {
        var department = new Department(name, description);
        await organization.WriteAsync((_, db) => Task.FromResult(db.Add(department)), ct);
        return department.Id;
    }

    /// <summary>Places the person in the department.</summary>
    public static Task PlaceInDepartmentAsync(
        this TestOrganization organization,
        TestPerson person,
        Guid departmentId,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            async (_, db) =>
                (await db.Set<Employee>().SingleAsync(e => e.Id == person.Id, ct)).AssignDepartment(
                    departmentId
                ),
            ct
        );

    public static Task EndEmploymentAsync(
        this TestOrganization organization,
        TestPerson person,
        DateOnly endDate,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            async (_, db) =>
                (await db.Set<Employee>().SingleAsync(e => e.Id == person.Id, ct)).EndEmployment(
                    endDate,
                    EmploymentEndReason.Resigned
                ),
            ct
        );

    /// <summary>A candidate who applies to the department.</summary>
    public static Task AddCandidateAsync(
        this TestOrganization organization,
        Guid departmentId,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            (_, db) =>
            {
                var candidate = new Candidate("Cara Candidate", "cara@example.test");
                db.Add(candidate);
                db.Entry(candidate).Property(c => c.DepartmentId).CurrentValue = departmentId;
                return Task.CompletedTask;
            },
            ct
        );

    /// <summary>A job offer in the department, for a candidate who names no department.</summary>
    public static Task AddJobOfferAsync(
        this TestOrganization organization,
        Guid departmentId,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            (_, db) =>
            {
                var candidate = new Candidate("Otto Offered", "otto@example.test");
                db.Add(candidate);
                db.Add(
                    new JobOffer(
                        candidate.Id,
                        "Analyst",
                        organization.CompanyId,
                        departmentId,
                        organization.Today.AddDays(30),
                        organization.Today.AddDays(10)
                    )
                );
                return Task.CompletedTask;
            },
            ct
        );

    /// <summary>An unpaid leave policy whose audience is the department.</summary>
    public static Task AddLeavePolicyForAsync(
        this TestOrganization organization,
        Guid departmentId,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            (_, db) =>
            {
                var policy = LeavePolicy.Unpaid("Study leave", organization.Today);
                db.Add(policy);
                SetAudience(db.Entry(policy), departmentId);
                return Task.CompletedTask;
            },
            ct
        );

    /// <summary>An announcement whose audience is the department.</summary>
    public static Task AddAnnouncementForAsync(
        this TestOrganization organization,
        Guid departmentId,
        CancellationToken ct
    ) =>
        organization.WriteAsync(
            (_, db) =>
            {
                var announcement = new Announcement(
                    organization.Admin.Id,
                    "Team day",
                    "Friday.",
                    AudienceScope.Everyone,
                    []
                );
                db.Add(announcement);
                SetAudience(db.Entry(announcement), departmentId);
                return Task.CompletedTask;
            },
            ct
        );

    // The Leave and Announcements modules own the methods that set an audience; until they exist,
    // the builder sets the two mapped properties through the change tracker.
    private static void SetAudience(
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry,
        Guid departmentId
    )
    {
        entry.Property("AudienceScope").CurrentValue = AudienceScope.Department;
        entry.Property("AudienceIds").CurrentValue = new[] { departmentId };
    }
}
