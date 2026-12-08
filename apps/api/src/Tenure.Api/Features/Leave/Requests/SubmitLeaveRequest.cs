using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public static class SubmitLeaveRequest
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(SubmitLeaveRequest))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<LeaveRequestResponse>> Handle(
        LeaveRequestInput input,
        AppDbContext db,
        IWorkCalendar calendar,
        LeaveRequestChecks checks,
        CurrentUser user,
        Access access,
        OrgClock clock,
        RowLocks locks,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Employee>(user.EmployeeId, ct);
        var prepared = await checks.PrepareAsync(input, user.EmployeeId, clock.Today, ct);
        var request = new LeaveRequest(
            user.EmployeeId,
            prepared.Policy.Id,
            input.StartDate!.Value,
            input.EndDate!.Value,
            input.Reason ?? ""
        );
        db.Add(request);
        db.AddRange(
            prepared.Plan.Days.SelectMany(day =>
                day.Halves.Select(half => new LeaveRequestDay(request, day.Date, half))
            )
        );
        activity.Record(ActivityAction.Created, request);
        var deciders = await access.EligibleDecidersAsync(
            DecisionKind.Leave,
            request.EmployeeId,
            ct
        );
        if (deciders.Count == 0)
        {
            LeaveWorkflow.ApproveAutomatically(request, clock, activity);
        }
        else
        {
            await LeaveWorkflow.NotifyApproversAsync(db, notifier, request, deciders, ct);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        var result = await LeaveRequestResponse.ReadAsync(
            request,
            db,
            calendar,
            access,
            clock.Today,
            ct
        );
        return TypedResults.Created($"/api/v1/leave-requests/{request.Id}", result);
    }
}
