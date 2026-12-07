using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Organization.Departments;

/// <summary>
/// <c>DELETE /api/v1/departments/{id}</c>: an Admin deletes a department nothing refers to; while
/// it is in use the delete is refused with the counts (02-rules/organization.md ORG-23, X-32).
/// </summary>
public static class DeleteDepartment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteDepartment))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Results<NoContent, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var department = await db.Set<Department>().SingleOrDefaultAsync(d => d.Id == id, ct);
        if (department is null)
        {
            return TypedResults.NotFound();
        }

        // Audiences are arrays without foreign keys (DM-23), so for them this count is the only guard.
        var references = EntityReferences.Of(
            ("Employee", await db.Set<Employee>().CountAsync(e => e.DepartmentId == id, ct)),
            ("Candidate", await db.Set<Candidate>().CountAsync(c => c.DepartmentId == id, ct)),
            ("JobOffer", await db.Set<JobOffer>().CountAsync(o => o.DepartmentId == id, ct)),
            (
                "LeavePolicy",
                CountNaming(
                    id,
                    await db.Set<LeavePolicy>()
                        .Where(p => p.AudienceScope == AudienceScope.Department)
                        .Select(p => p.AudienceIds)
                        .ToListAsync(ct)
                )
            ),
            (
                "Announcement",
                CountNaming(
                    id,
                    await db.Set<Announcement>()
                        .Where(a => a.AudienceScope == AudienceScope.Department)
                        .Select(a => a.AudienceIds)
                        .ToListAsync(ct)
                )
            )
        );
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.Remove(department);
        activity.Record(ActivityAction.Deleted, department);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    // The audience columns are mapped as plain arrays, not primitive collections, so EF Core cannot
    // test membership in SQL; the department audiences are counted here. They are few per
    // organization. Once the mapping is a primitive collection, this becomes a CountAsync.
    private static int CountNaming(Guid id, List<Guid[]> audiences) =>
        audiences.Count(ids => ids.Contains(id));
}
