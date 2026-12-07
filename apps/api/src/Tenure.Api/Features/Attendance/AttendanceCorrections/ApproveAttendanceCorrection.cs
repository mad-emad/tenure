using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>
/// <c>POST /api/v1/attendance-corrections/{id}/approve</c>: the manager of the person or an Admin,
/// never the requester, approves a Waiting correction; its proposed punches replace the day's
/// punches in one transaction (02-rules/attendance.md ATT-54 to ATT-56). The decision is a
/// conditional update on Waiting (X-43).
/// </summary>
public static class ApproveAttendanceCorrection
{
    public sealed record Request
    {
        [StringLength(AttendanceCorrection.DecisionNoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/approve", Handle)
            .WithName(nameof(ApproveAttendanceCorrection))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<CorrectionResponse>> Handle(
        Guid id,
        Request? request,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        RowLocks locks,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        var correction = await CorrectionDecision.RequireDecidableAsync(db, access, id, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Employee>(correction.EmployeeId, ct);

        var details = await CorrectionApproval.ApplyAsync(db, clock, correction, ct);
        correction.Approve(user.EmployeeId, clock.Now, request?.Note);
        activity.Record(ActivityAction.Approved, correction, details with { Note = request?.Note });
        notifier.Notify(
            correction.EmployeeId,
            NotificationKind.CorrectionDecided,
            CorrectionApproval.Target(correction)
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Ok(
            await CorrectionResponse.LoadAsync(db, access, clock, correction, ct)
        );
    }
}
