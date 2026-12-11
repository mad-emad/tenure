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
/// <c>POST /api/v1/exits</c>: an Admin proposes a termination for another employee (EXIT-02,
/// EXIT-03, EXIT-04, EXIT-10, EXIT-33). Auto-approved under X-47 when no other Admin exists.
/// </summary>
public static class FileTermination
{
    public sealed record Request
    {
        [Required]
        public required Guid EmployeeId { get; init; }

        [Required]
        public required DateOnly LastWorkingDate { get; init; }

        [Required, StringLength(ExitRequest.ReasonMaxLength, MinimumLength = 1)]
        public required string Reason
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required]
        public required bool? DiscussedWithEmployee { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(FileTermination))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<ExitDetailResponse>> Handle(
        Request request,
        AppDbContext db,
        CurrentUser user,
        Access access,
        IEmployeeDirectory directory,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        access.EnsureNotSelf(request.EmployeeId);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var employee = await db.RequireReferenceAsync<Employee>(
            request.EmployeeId,
            "employeeId",
            ct
        );
        await ExitApproval.EnsureNotDemoPersonAsync(db, employee.Id, ct);

        if (employee.EndDate is not null)
        {
            throw DomainException.StateChanged("endDateSet");
        }

        ExitsRules.ValidateLastWorkingDate(
            request.LastWorkingDate,
            employee.JoiningDate,
            clock.Today
        );

        await ExitApproval.EnsureNoWaitingRequestAsync(db, employee.Id, ct);

        var exit = new ExitRequest(
            employee.Id,
            user.EmployeeId,
            ExitKind.Termination,
            request.LastWorkingDate,
            request.Reason,
            request.DiscussedWithEmployee!.Value
        );
        db.Add(exit);
        activity.Record(ActivityAction.Created, exit);

        var autoApproved = await ExitApproval.TryAutoApproveAsync(
            db,
            access,
            directory,
            clock,
            activity,
            exit,
            skipIfBlocked: false,
            ct
        );
        if (!autoApproved)
        {
            await ExitApproval.NotifySubmittedAsync(access, notifier, exit, employee.Name, ct);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var detail = await ExitDetailResponse.BuildAsync(db, access, exit, clock.Today, ct);
        return TypedResults.Created($"/api/v1/exits/{exit.Id}", detail);
    }
}
