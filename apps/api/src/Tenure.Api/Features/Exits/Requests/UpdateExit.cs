using System.ComponentModel.DataAnnotations;
using System.Globalization;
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
/// <c>PUT /api/v1/exits/{id}</c>: the filer edits the last working day, reason and discussed flag
/// while the request is Waiting; kind, employee and status never change (EXIT-05, EXIT-13).
/// </summary>
public static class UpdateExit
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

        public bool? DiscussedWithEmployee { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateExit))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<ExitDetailResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        RowLocks locks,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<ExitRequest>(id, ct);
        var exit = await db.RequireAsync<ExitRequest>(id, ct);

        // Authorization runs before state check so strangers get 403 and the filer gets 409 on decided requests.
        if (!access.IsSelf(exit.FiledById))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        exit.EnsureWaiting();
        if (exit.Kind == ExitKind.Termination && request.DiscussedWithEmployee is null)
        {
            throw new InvalidRequestException(
                "discussedWithEmployee",
                "Indicate whether this was discussed with the employee."
            );
        }

        var employee = await db.RequireAsync<Employee>(exit.EmployeeId, ct);
        ExitsRules.ValidateLastWorkingDate(
            request.LastWorkingDate,
            employee.JoiningDate,
            clock.Today
        );

        var discussed = exit.Kind == ExitKind.Termination && request.DiscussedWithEmployee!.Value;
        var changes = CollectChanges(exit, request.LastWorkingDate, request.Reason, discussed);
        exit.Edit(request.LastWorkingDate, request.Reason, discussed);

        if (changes.Count > 0)
        {
            activity.Record(ActivityAction.Updated, exit, new ActivityDetails(changes));
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var detail = await ExitDetailResponse.BuildAsync(db, access, exit, clock.Today, ct);
        return TypedResults.Ok(detail);
    }

    private static List<FieldChange> CollectChanges(
        ExitRequest exit,
        DateOnly lastWorkingDate,
        string reason,
        bool discussed
    )
    {
        List<FieldChange> changes = [];
        if (exit.LastWorkingDate != lastWorkingDate)
        {
            changes.Add(
                new FieldChange(
                    "lastWorkingDate",
                    exit.LastWorkingDate.ToString("O", CultureInfo.InvariantCulture),
                    lastWorkingDate.ToString("O", CultureInfo.InvariantCulture)
                )
            );
        }

        if (!string.Equals(exit.Reason, reason, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("reason", exit.Reason, reason));
        }

        if (exit.Kind == ExitKind.Termination && exit.DiscussedWithEmployee != discussed)
        {
            changes.Add(
                new FieldChange(
                    "discussedWithEmployee",
                    exit.DiscussedWithEmployee.ToString(),
                    discussed.ToString()
                )
            );
        }

        return changes;
    }
}
