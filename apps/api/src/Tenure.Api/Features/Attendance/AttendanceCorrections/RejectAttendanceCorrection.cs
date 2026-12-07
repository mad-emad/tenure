using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>
/// <c>POST /api/v1/attendance-corrections/{id}/reject</c>: the manager of the person or an Admin,
/// never the requester, rejects a Waiting correction with a note; attendance is unchanged
/// (02-rules/attendance.md ATT-54). The decision is a conditional update on Waiting (X-43).
/// </summary>
public static class RejectAttendanceCorrection
{
    // The note is required, but its absence is reported after the access check, so a caller who
    // may not decide gets 403 rather than 400 (AUTHZ-18): no policy covers "manager or Admin".
    public sealed record Request
    {
        [StringLength(AttendanceCorrection.DecisionNoteMaxLength)]
        public string? Note
        {
            get;
            init => field = value is null ? null : TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/reject", Handle)
            .WithName(nameof(RejectAttendanceCorrection))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<CorrectionResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        var correction = await CorrectionDecision.RequireDecidableAsync(db, access, id, ct);
        if (string.IsNullOrEmpty(request.Note))
        {
            throw new InvalidRequestException("note", "A rejection needs a note.");
        }

        correction.Reject(user.EmployeeId, clock.Now, request.Note);
        activity.Record(ActivityAction.Rejected, correction, request.Note);
        notifier.Notify(
            correction.EmployeeId,
            NotificationKind.CorrectionDecided,
            CorrectionApproval.Target(correction)
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(
            await CorrectionResponse.LoadAsync(db, access, clock, correction, ct)
        );
    }
}
