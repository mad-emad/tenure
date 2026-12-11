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
/// <c>POST /api/v1/me/exit</c>: the signed-in employee files their own resignation (EXIT-01,
/// EXIT-03, EXIT-04, EXIT-15, EXIT-33, ISO-03).
/// </summary>
public static class FileResignation
{
    public sealed record Request
    {
        [Required]
        public required DateOnly LastWorkingDate { get; init; }

        [Required, StringLength(ExitRequest.ReasonMaxLength, MinimumLength = 1)]
        public required string Reason
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(FileResignation))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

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
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var employee = await db.RequireAsync<Employee>(user.EmployeeId, ct);
        if (employee.EndDate is not null)
        {
            throw DomainException.StateChanged("endDateSet");
        }

        ExitsRules.ValidateLastWorkingDate(
            request.LastWorkingDate,
            employee.JoiningDate,
            clock.Today
        );

        // EXIT-15: last Admin and last compensation holder cannot resign.
        await directory.EnsureMayLeaveAsync(employee.Id, ct);

        await ExitApproval.EnsureNoWaitingRequestAsync(db, employee.Id, ct);

        var exit = new ExitRequest(
            employee.Id,
            employee.Id,
            ExitKind.Resignation,
            request.LastWorkingDate,
            request.Reason,
            discussedWithEmployee: false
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
