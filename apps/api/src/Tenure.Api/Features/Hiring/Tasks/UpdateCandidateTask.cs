using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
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

namespace Tenure.Api.Features.Hiring.Tasks;

/// <summary>
/// <c>PUT /api/v1/candidates/{id}/tasks/{taskId}</c>: an Admin edits a task while the candidate is
/// not hired, notifying the new feedback provider when changed (HIRE-10, HIRE-11, HIRE-13).
/// </summary>
public static class UpdateCandidateTask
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
            .MapPut("/{id:guid}/tasks/{taskId:guid}", Handle)
            .WithName(nameof(UpdateCandidateTask))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<CandidateTaskResponse>> Handle(
        Guid id,
        Guid taskId,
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

        var task = await db.Set<CandidateTask>()
            .SingleOrDefaultAsync(t => t.Id == taskId && t.CandidateId == id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);

        var provider = await CreateCandidateTask.ResolveProviderAsync(
            db,
            request.FeedbackProviderId,
            clock.Today,
            ct,
            keptProviderId: task.FeedbackProviderId
        );
        var description = request.Description ?? "";
        var previousProviderId = task.FeedbackProviderId;
        var changes = CollectChanges(task, request, description, provider?.Id);

        // Edit validates EndsOn >= StartsOn even when nothing else changed.
        task.Edit(request.Name, description, request.StartsOn, request.EndsOn, provider?.Id);

        if (changes.Count > 0)
        {
            activity.Record(ActivityAction.Updated, task, new ActivityDetails(changes));
            if (provider is not null && provider.Id != previousProviderId)
            {
                notifier.Notify(
                    provider.Id,
                    NotificationKind.CandidateTaskAssigned,
                    CreateCandidateTask.TaskNotificationTarget(task, candidate)
                );
            }

            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return TypedResults.Ok(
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

    private static List<FieldChange> CollectChanges(
        CandidateTask task,
        Request request,
        string description,
        Guid? providerId
    )
    {
        List<FieldChange> changes = [];
        AddChange(changes, "name", task.Name, request.Name);
        AddChange(changes, "description", task.Description, description);
        AddChange(
            changes,
            "startsOn",
            task.StartsOn.ToString("O", CultureInfo.InvariantCulture),
            request.StartsOn.ToString("O", CultureInfo.InvariantCulture)
        );
        AddChange(
            changes,
            "endsOn",
            task.EndsOn.ToString("O", CultureInfo.InvariantCulture),
            request.EndsOn.ToString("O", CultureInfo.InvariantCulture)
        );
        AddChange(
            changes,
            "feedbackProviderId",
            task.FeedbackProviderId?.ToString(),
            providerId?.ToString()
        );
        return changes;
    }

    private static void AddChange(List<FieldChange> changes, string field, string? from, string? to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }
}
