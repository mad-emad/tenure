using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>POST /api/v1/employees/{id}/end-employment</c>: "End employment" for an Invited or Active
/// person, or a change of a recorded end date that is still in the future (PPL-44, PPL-80 to
/// PPL-84). Direct reports may be given a new manager in the same transaction (PPL-81).
/// </summary>
public static class EndEmployment
{
    public const int MaxReassignments = 500;

    public sealed record Request
    {
        public required DateOnly EndDate { get; init; }

        public required EmploymentEndReason Reason { get; init; }

        [StringLength(PeopleRules.EndNoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }

        /// <summary>New managers for some of the person's direct reports; null means "no manager".</summary>
        [MaxLength(MaxReassignments)]
        public IReadOnlyList<Reassignment>? Reassignments { get; init; }
    }

    public sealed record Reassignment(Guid EmployeeId, Guid? ReportingManagerId);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/end-employment", Handle)
            .WithName(nameof(EndEmployment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        Access access,
        PeopleGuards guards,
        OrphanedApprovals approvals,
        PersonWriter writer,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        access.EnsureNotSelf(id);
        var person = await guards.LoadAsync(id, ct);
        PeopleGuards.EnsureState(person, LifecycleState.Invited, LifecycleState.Active);
        await guards.EnsureNotDemoPersonAsync(id, ct);
        var employee = person.Employee;
        EnsureEndDate(request.EndDate, employee.JoiningDate, clock.Today);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await guards.EnsureNoCheckInsAfterAsync(id, request.EndDate, ct);
        await guards.EnsureLeavesAdminsAsync(id, false, false, ct);
        await ReassignAsync(id, request.Reassignments ?? [], db, guards, activity, ct);

        var changes = new ChangeSet();
        changes.Add("endDate", employee.EndDate, request.EndDate);
        changes.Add("endReason", employee.EndReason, request.Reason);
        await writer.EndAsync(employee, request.EndDate, request.Reason, ct);
        activity.Record(
            ActivityAction.EmploymentEnded,
            employee,
            new ActivityDetails(changes.Changes, request.Note)
        );
        await db.SaveChangesAsync(ct);

        // Without them as an Admin or a manager, a Waiting step may have no decider left (X-47).
        await approvals.TakeOrphanedStepsAsync(ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    /// <summary>PPL-80: not before the joining date and at most 365 days after today.</summary>
    internal static void EnsureEndDate(DateOnly endDate, DateOnly joiningDate, DateOnly today)
    {
        if (endDate < joiningDate)
        {
            throw new InvalidRequestException(
                "endDate",
                "The end date cannot be before the joining date."
            );
        }

        if (endDate > today.AddDays(PeopleRules.MaxDaysAhead))
        {
            throw new InvalidRequestException(
                "endDate",
                "The end date can be at most 365 days from today."
            );
        }
    }

    private static async Task ReassignAsync(
        Guid managerId,
        IReadOnlyList<Reassignment> reassignments,
        AppDbContext db,
        PeopleGuards guards,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var seen = new HashSet<Guid>();
        for (var i = 0; i < reassignments.Count; i++)
        {
            var (reportId, newManagerId) = reassignments[i];
            if (!seen.Add(reportId))
            {
                throw new InvalidRequestException(
                    $"reassignments[{i}].employeeId",
                    "This person is listed more than once."
                );
            }

            var report = await db.Set<Employee>()
                .SingleOrDefaultAsync(
                    e => e.Id == reportId && e.ReportingManagerId == managerId,
                    ct
                )
                ?? throw new InvalidRequestException(
                    $"reassignments[{i}].employeeId",
                    "This person does not report to the person whose employment ends."
                );

            // DEMO-22: a demo person's manager stays as the story set it.
            await guards.EnsureNotDemoPersonAsync(report.Id, ct);
            var field = $"reassignments[{i}].reportingManagerId";
            if (newManagerId == managerId)
            {
                throw new InvalidRequestException(field, "Choose a different manager.");
            }

            if (newManagerId is { } chosen)
            {
                await guards.EnsureManagerAsync(report.Id, chosen, field, ct);
            }

            var changes = new ChangeSet();
            changes.Add("reportingManagerId", report.ReportingManagerId, newManagerId);
            report.ReportTo(newManagerId);
            activity.Record(
                ActivityAction.Updated,
                report,
                new ActivityDetails(await changes.NamedAsync(db, ct))
            );
        }
    }
}
