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
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring.Tasks;

/// <summary>
/// <c>POST /api/v1/candidates/{id}/tasks</c>: an Admin adds a preboarding task to a candidate who
/// is not hired, notifying any assigned feedback provider (HIRE-04, HIRE-10, HIRE-11, HIRE-13).
/// </summary>
public static class CreateCandidateTask
{
    public sealed record Request
    {
        [Required, StringLength(CandidateTask.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(CandidateTask.DescriptionMaxLength)]
        public string? Description
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public required DateOnly StartsOn { get; init; }
        public required DateOnly EndsOn { get; init; }
        public Guid? FeedbackProviderId { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/tasks", Handle)
            .WithName(nameof(CreateCandidateTask))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<CandidateTaskResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        RowLocks locks,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // HIRE-05, HIRE-44: lock the candidate row and re-read it, so this waits for a concurrent
        // "Hire" and then refuses a now-hired candidate instead of changing it.
        await locks.LockAsync<Candidate>(id, ct);
        var candidate = await db.RequireAsync<Candidate>(id, ct);
        candidate.EnsureNotHired();

        var provider = await ResolveProviderAsync(db, request.FeedbackProviderId, clock.Today, ct);
        var task = new CandidateTask(
            candidate.Id,
            request.Name,
            request.Description ?? "",
            request.StartsOn,
            request.EndsOn,
            provider?.Id
        );
        db.Add(task);
        activity.Record(ActivityAction.Created, task);
        if (provider is not null)
        {
            notifier.Notify(
                provider.Id,
                NotificationKind.CandidateTaskAssigned,
                TaskNotificationTarget(task, candidate)
            );
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Created(
            $"/api/v1/candidates/{candidate.Id}",
            new CandidateTaskResponse(
                task.Id,
                task.CandidateId,
                task.Name,
                task.Description,
                task.StartsOn,
                task.EndsOn,
                provider is null ? null : new NamedReference(provider.Id, provider.Name),
                task.Status,
                task.Feedback,
                CanEdit: true,
                CanDelete: true,
                CanRecordFeedback: true
            )
        );
    }

    /// <summary>
    /// The feedback provider a request names (HIRE-10). "Employment has not ended" is a rule of
    /// assignment: a provider the task already has (<paramref name="keptProviderId"/>) is kept
    /// unchecked, so the task stays editable after that person leaves.
    /// </summary>
    internal static async Task<Employee?> ResolveProviderAsync(
        AppDbContext db,
        Guid? providerId,
        DateOnly today,
        CancellationToken ct,
        Guid? keptProviderId = null
    )
    {
        if (providerId is not { } id)
        {
            return null;
        }

        var employee = await db.RequireReferenceAsync<Employee>(id, "feedbackProviderId", ct);
        if (id != keptProviderId && employee.HasEnded(today))
        {
            throw new InvalidRequestException(
                "feedbackProviderId",
                "Choose an employee whose employment has not ended."
            );
        }

        return employee;
    }

    internal static NotificationTarget TaskNotificationTarget(
        CandidateTask task,
        Candidate candidate
    ) =>
        new(
            nameof(CandidateTask),
            task.Id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["taskName"] = task.Name,
                ["candidateName"] = candidate.Name,
            }
        );
}
