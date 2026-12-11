using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>
/// <c>POST /api/v1/exits/{id}/reject</c>: an eligible Admin rejects a Waiting exit request with a
/// required reason; nothing changes on the employee (EXIT-10, EXIT-12, EXIT-33).
/// </summary>
public static class RejectExit
{
    public sealed record Request
    {
        [Required, StringLength(ExitRequest.DecisionNoteMaxLength, MinimumLength = 1)]
        public required string Reason
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/reject", Handle)
            .WithName(nameof(RejectExit))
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
        var employee = await db.RequireAsync<Employee>(exit.EmployeeId, ct);
        exit.Reject(user.EmployeeId, clock.Now, request.Reason);

        activity.Record(ActivityAction.Rejected, exit, request.Reason);
        ExitApproval.NotifyDecided(notifier, exit, employee.Name);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var detail = await ExitDetailResponse.BuildAsync(db, access, exit, clock.Today, ct);
        return TypedResults.Ok(detail);
    }
}
