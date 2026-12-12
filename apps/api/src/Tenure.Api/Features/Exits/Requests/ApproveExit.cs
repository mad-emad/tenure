using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>
/// <c>POST /api/v1/exits/{id}/approve</c>: an eligible Admin approves a Waiting exit request and
/// ends the employee's employment in the same transaction (EXIT-10, EXIT-11, EXIT-15, EXIT-20,
/// EXIT-23, EXIT-33).
/// </summary>
public static class ApproveExit
{
    public sealed record Request
    {
        [StringLength(ExitRequest.DecisionNoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/approve", Handle)
            .WithName(nameof(ApproveExit))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<ExitDetailResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        RowLocks locks,
        CurrentUser user,
        Access access,
        IEmployeeDirectory directory,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<ExitRequest>(id, ct);
        var exit = await db.RequireAsync<ExitRequest>(id, ct);

        await access.EnsureMayDecideAsync(DecisionKind.Exit, exit.EmployeeId, ct, exit.FiledById);
        exit.EnsureWaiting();
        await ExitApproval.EnsureNotDemoPersonAsync(db, exit.EmployeeId, ct);

        // EXIT-15: re-check last Admin / last compensation holder at approval, also for terminations.
        await directory.EnsureMayLeaveAsync(exit.EmployeeId, ct);

        // Read after the organization lock, which "End employment" also takes (DM-151), so an end
        // date recorded meanwhile is seen and never overwritten (EXIT-04, EXIT-14, PPL-44).
        var employee = await db.RequireAsync<Employee>(exit.EmployeeId, ct);
        ExitApproval.EnsureNoEndDate(employee);

        if (!ExitsRules.CanApproveOnDate(exit.LastWorkingDate, clock.Today))
        {
            throw new DomainException(ExitsErrors.LastDayPassed);
        }

        exit.Approve(user.EmployeeId, clock.Now, clock.Today, request.Note);
        await directory.EndEmploymentAsync(
            exit.EmployeeId,
            exit.LastWorkingDate,
            ExitsRules.EndReasonFor(exit.Kind),
            ct
        );

        activity.Record(ActivityAction.Approved, exit, request.Note);
        ExitApproval.NotifyDecided(notifier, exit, employee.Name);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var detail = await ExitDetailResponse.BuildAsync(db, access, exit, clock.Today, ct);
        return TypedResults.Ok(detail);
    }
}
