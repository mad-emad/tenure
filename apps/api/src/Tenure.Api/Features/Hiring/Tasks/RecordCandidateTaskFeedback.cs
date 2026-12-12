using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Tasks;

/// <summary>
/// <c>POST /api/v1/candidates/{id}/tasks/{taskId}/feedback</c>: the assigned feedback provider or
/// an Admin records status and feedback while the candidate is not hired (HIRE-12, HIRE-13, D63).
/// The response carries only task details plus the candidate's name and intended job title.
/// </summary>
public static class RecordCandidateTaskFeedback
{
    public sealed record Request
    {
        public required CandidateTaskStatus Status { get; init; }

        [StringLength(CandidateTask.FeedbackMaxLength)]
        public string? Feedback
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public sealed record Response(
        Guid Id,
        Guid CandidateId,
        string CandidateName,
        string CandidateJobTitle,
        string Name,
        string Description,
        DateOnly StartsOn,
        DateOnly EndsOn,
        CandidateTaskStatus Status,
        string Feedback,
        bool CanRecordFeedback
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/tasks/{taskId:guid}/feedback", Handle)
            .WithName(nameof(RecordCandidateTaskFeedback))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        Guid id,
        Guid taskId,
        Request request,
        AppDbContext db,
        RowLocks locks,
        Access access,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // HIRE-05, HIRE-44: lock the candidate row and re-read it, so this waits for a concurrent
        // "Hire" and then refuses a now-hired candidate instead of changing it.
        await locks.LockAsync<Candidate>(id, ct);
        var candidate = await db.RequireAsync<Candidate>(id, ct);
        var task = await db.Set<CandidateTask>()
            .SingleOrDefaultAsync(t => t.Id == taskId && t.CandidateId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);

        // Authorization before state check (AUTHZ-05): a stranger gets 403 even after hiring,
        // while an authorized caller gets 409 common.state_changed if the candidate is hired.
        var isAssignedProvider =
            task.FeedbackProviderId is { } providerId && access.IsSelf(providerId);
        if (!access.IsAdmin && !isAssignedProvider)
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        candidate.EnsureNotHired();

        var previousStatus = task.Status;
        var previousFeedback = task.Feedback;
        task.RecordFeedback(request.Status, request.Feedback);
        var changes = CollectChanges(task, previousStatus, previousFeedback);

        activity.Record(
            ActivityAction.FeedbackRecorded,
            task,
            new ActivityDetails(changes, task.Feedback)
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Ok(
            new Response(
                task.Id,
                task.CandidateId,
                candidate.Name,
                candidate.JobTitle,
                task.Name,
                task.Description,
                task.StartsOn,
                task.EndsOn,
                task.Status,
                task.Feedback,
                CanRecordFeedback: true
            )
        );
    }

    private static List<FieldChange> CollectChanges(
        CandidateTask task,
        CandidateTaskStatus previousStatus,
        string previousFeedback
    )
    {
        List<FieldChange> changes = [];
        if (previousStatus != task.Status)
        {
            changes.Add(
                new FieldChange("status", previousStatus.ToString(), task.Status.ToString())
            );
        }

        if (!string.Equals(previousFeedback, task.Feedback, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("feedback", previousFeedback, task.Feedback));
        }

        return changes;
    }
}
