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
            .ProducesProblem(StatusCodes.Status409Conflict)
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
                await db.Set<LeavePolicy>()
                    .CountAsync(
                        p =>
                            p.AudienceScope == AudienceScope.Department
                            && p.AudienceIds.Contains(id),
                        ct
                    )
            ),
            (
                "Announcement",
                await db.Set<Announcement>()
                    .CountAsync(
                        a =>
                            a.AudienceScope == AudienceScope.Department
                            && a.AudienceIds.Contains(id),
                        ct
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
}
