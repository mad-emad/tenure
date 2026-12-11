using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring.Tasks;

/// <summary>
/// <c>GET /api/v1/me/feedback-requests</c>: candidate tasks assigned to the signed-in person as
/// feedback provider (HIRE-13, D63). Exposes only the task, candidate name and intended job title
/// (never email, phone or offer).
/// </summary>
public static class ListMyFeedbackRequests
{
    public sealed record Filter(CandidateTaskStatus? Status);

    public sealed record Item
    {
        public required Guid Id { get; init; }
        public required Guid CandidateId { get; init; }
        public required string CandidateName { get; init; }
        public required string CandidateJobTitle { get; init; }
        public required string Name { get; init; }
        public required string Description { get; init; }
        public required DateOnly StartsOn { get; init; }
        public required DateOnly EndsOn { get; init; }
        public required CandidateTaskStatus Status { get; init; }
        public required string Feedback { get; init; }
        public required bool CanRecordFeedback { get; init; }
    }

    private static readonly SortKeys<Item> Sorts = new("endsOn")
    {
        ["endsOn"] = t => t.EndsOn,
        ["startsOn"] = t => t.StartsOn,
        ["name"] = t => t.Name,
        ["status"] = t => t.Status,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListMyFeedbackRequests))
            .WithDescription(
                "`q` searches the task name, candidate name and intended job title. `sort` accepts `endsOn` (default), `startsOn`, `name` or `status`."
            )
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        [AsParameters] Filter filter,
        AppDbContext db,
        CurrentUser user,
        CancellationToken ct
    )
    {
        var me = user.EmployeeId;
        var query =
            from task in db.Set<CandidateTask>().AsNoTracking()
            join candidate in db.Set<Candidate>().AsNoTracking()
                on task.CandidateId equals candidate.Id
            where task.FeedbackProviderId == me
            select new Item
            {
                Id = task.Id,
                CandidateId = task.CandidateId,
                CandidateName = candidate.Name,
                CandidateJobTitle = candidate.JobTitle,
                Name = task.Name,
                Description = task.Description,
                StartsOn = task.StartsOn,
                EndsOn = task.EndsOn,
                Status = task.Status,
                Feedback = task.Feedback,
                CanRecordFeedback = candidate.HiredEmployeeId == null,
            };

        if (filter.Status is { } status)
        {
            query = query.Where(t => t.Status == status);
        }

        var page = await query
            .WhereSearch(paging.Q, t => t.Name, t => t.CandidateName, t => t.CandidateJobTitle)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(page);
    }
}
