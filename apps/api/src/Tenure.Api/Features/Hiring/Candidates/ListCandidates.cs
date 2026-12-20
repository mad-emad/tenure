using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Hiring.Candidates;

/// <summary>
/// <c>GET /api/v1/candidates</c>: paged candidate list with derived stage filter in the query,
/// department filter, search on name and email, and sort by name or last updated (HIRE-02,
/// HIRE-03, HIRE-06).
/// </summary>
public static class ListCandidates
{
    public sealed record Filter(CandidateStage? Stage, Guid? DepartmentId);

    public sealed record Item(
        Guid Id,
        string Name,
        string Email,
        string Phone,
        string JobTitle,
        NamedReference? Department,
        CandidateStage Stage,
        int TaskCount,
        Guid? HiredEmployeeId,
        DateTimeOffset UpdatedAt
    );

    private sealed record Row
    {
        public required Guid Id { get; init; }
        public required string Name { get; init; }
        public required string Email { get; init; }
        public required string Phone { get; init; }
        public required string JobTitle { get; init; }
        public required Guid? DepartmentId { get; init; }
        public required string? DepartmentName { get; init; }
        public required Guid? HiredEmployeeId { get; init; }
        public required JobOfferStatus? OfferStatus { get; init; }
        public required DateOnly? OfferValidUntil { get; init; }
        public required int TaskCount { get; init; }
        public required DateTimeOffset UpdatedAt { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("-updatedAt")
    {
        ["name"] = r => r.Name,
        ["updatedAt"] = r => r.UpdatedAt,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListCandidates))
            .WithDescription(
                "`q` searches the candidate's name and email. `sort` accepts `name` or `updatedAt` (default `-updatedAt`)."
            )
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        [AsParameters] Filter filter,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var query = BuildQuery(db, filter, today);
        var page = await query
            .WhereSearch(paging.Q, r => r.Name, r => r.Email)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        var items = page.Items.Select(r => ToItem(r, today)).ToList();
        return TypedResults.Ok(
            new PagedResponse<Item>(items, page.Total, page.Page, page.PageSize)
        );
    }

    private static IQueryable<Row> BuildQuery(AppDbContext db, Filter filter, DateOnly today)
    {
        var query =
            from candidate in db.Set<Candidate>().AsNoTracking()
            join department in db.Set<Department>().AsNoTracking()
                on candidate.DepartmentId equals department.Id
                into departments
            from department in departments.DefaultIfEmpty()
            join offer in db.Set<JobOffer>().AsNoTracking()
                on candidate.Id equals offer.CandidateId
                into offers
            from offer in offers.DefaultIfEmpty()
            select new Row
            {
                Id = candidate.Id,
                Name = candidate.Name,
                Email = candidate.Email,
                Phone = candidate.Phone,
                JobTitle = candidate.JobTitle,
                DepartmentId = candidate.DepartmentId,
                DepartmentName = department != null ? department.Name : null,
                HiredEmployeeId = candidate.HiredEmployeeId,
                OfferStatus = offer != null ? offer.Status : null,
                OfferValidUntil = offer != null ? offer.ValidUntil : null,
                TaskCount = db.Set<CandidateTask>().Count(t => t.CandidateId == candidate.Id),
                UpdatedAt = candidate.UpdatedAt,
            };

        if (filter.DepartmentId is { } departmentId)
        {
            query = query.Where(r => r.DepartmentId == departmentId);
        }

        if (filter.Stage is { } stage)
        {
            query = ApplyStageFilter(query, stage, today);
        }

        return query;
    }

    private static Item ToItem(Row r, DateOnly today) =>
        new(
            r.Id,
            r.Name,
            r.Email,
            r.Phone,
            r.JobTitle,
            r.DepartmentId is { } did && r.DepartmentName is not null
                ? new NamedReference(did, r.DepartmentName)
                : null,
            HiringRules.StageOf(
                r.HiredEmployeeId,
                r.OfferStatus,
                r.OfferValidUntil,
                r.TaskCount > 0,
                today
            ),
            r.TaskCount,
            r.HiredEmployeeId,
            r.UpdatedAt
        );

    // HIRE-03 & HIRE-06: identical stage derivation evaluated inside the SQL query.
    private static IQueryable<Row> ApplyStageFilter(
        IQueryable<Row> query,
        CandidateStage stage,
        DateOnly today
    ) =>
        stage switch
        {
            CandidateStage.Hired => query.Where(r => r.HiredEmployeeId != null),
            CandidateStage.OfferAccepted => query.Where(r =>
                r.HiredEmployeeId == null && r.OfferStatus == JobOfferStatus.Accepted
            ),
            CandidateStage.OfferDeclined => query.Where(r =>
                r.HiredEmployeeId == null && r.OfferStatus == JobOfferStatus.Rejected
            ),
            CandidateStage.OfferExpired => query.Where(r =>
                r.HiredEmployeeId == null
                && r.OfferStatus == JobOfferStatus.Released
                && r.OfferValidUntil < today
            ),
            CandidateStage.OfferReleased => query.Where(r =>
                r.HiredEmployeeId == null
                && r.OfferStatus == JobOfferStatus.Released
                && r.OfferValidUntil >= today
            ),
            CandidateStage.OfferInProgress => query.Where(r =>
                r.HiredEmployeeId == null && r.OfferStatus == JobOfferStatus.Draft
            ),
            CandidateStage.Preboarding => query.Where(r =>
                r.HiredEmployeeId == null && r.OfferStatus == null && r.TaskCount > 0
            ),
            CandidateStage.NotStarted => query.Where(r =>
                r.HiredEmployeeId == null && r.OfferStatus == null && r.TaskCount == 0
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null),
        };
}
