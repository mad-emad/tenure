using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring.Candidates;

/// <summary>A named reference (department, company, person) shown on hiring responses.</summary>
public sealed record NamedReference(Guid Id, string Name);

/// <summary>The employee created when a candidate was hired.</summary>
public sealed record HiredEmployeeSummary(Guid Id, string Name, string EmployeeNumber);

/// <summary>One document attached to a job offer (X-60, X-62).</summary>
public sealed record JobOfferDocumentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Url
);

/// <summary>Actions an Admin may take on a job offer (API-25).</summary>
public sealed record JobOfferAccess(
    bool Edit,
    bool Release,
    bool RecordAnswer,
    bool Delete,
    bool ViewPay,
    bool EditPay,
    bool ManageDocuments
);

/// <summary>
/// A job offer without its pay fields (HIRE-21, AUTHZ-34): basic salary and payment method are
/// read and set only through <c>/api/v1/job-offers/{id}/pay</c>.
/// </summary>
public sealed record JobOfferResponse(
    Guid Id,
    Guid CandidateId,
    string JobTitle,
    NamedReference Company,
    NamedReference? Department,
    WorkType WorkType,
    TimeType TimeType,
    DateOnly JoiningDate,
    DateOnly ValidUntil,
    JobOfferStatus Status,
    bool IsExpired,
    DateTimeOffset? ReleasedAt,
    NamedReference? ReleasedBy,
    DateTimeOffset? RespondedAt,
    NamedReference? ResponseRecordedBy,
    string ResponseNote,
    IReadOnlyList<JobOfferDocumentResponse> Documents,
    JobOfferAccess Can
);

/// <summary>A candidate task shown on the candidate detail page (HIRE-10 to HIRE-12).</summary>
public sealed record CandidateTaskResponse(
    Guid Id,
    Guid CandidateId,
    string Name,
    string Description,
    DateOnly StartsOn,
    DateOnly EndsOn,
    NamedReference? FeedbackProvider,
    CandidateTaskStatus Status,
    string Feedback,
    bool CanEdit,
    bool CanDelete,
    bool CanRecordFeedback
);

/// <summary>Actions an Admin may take on a candidate (API-25).</summary>
public sealed record CandidateAccess(
    bool Edit,
    bool Delete,
    bool AddTask,
    bool CreateOffer,
    bool Hire
);

/// <summary>Compact candidate response returned by create and update.</summary>
public sealed record CandidateResponse(
    Guid Id,
    string Name,
    string Email,
    string Phone,
    string JobTitle,
    NamedReference? Department,
    CandidateStage Stage,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

/// <summary>Full candidate detail including tasks and offer (HIRE-01 to HIRE-45).</summary>
public sealed record CandidateDetailResponse(
    Guid Id,
    string Name,
    string Email,
    string Phone,
    string JobTitle,
    NamedReference? Department,
    CandidateStage Stage,
    HiredEmployeeSummary? HiredEmployee,
    IReadOnlyList<CandidateTaskResponse> Tasks,
    JobOfferResponse? Offer,
    CandidateAccess Can,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
)
{
    public static string FileUrl(Guid fileId) => $"/api/v1/files/{fileId}";

    public static async Task<CandidateDetailResponse?> LoadAsync(
        AppDbContext db,
        Access access,
        Guid id,
        DateOnly today,
        CancellationToken ct
    )
    {
        var candidate = await db.Set<Candidate>()
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == id, ct);
        if (candidate is null)
        {
            return null;
        }

        var department = await LoadDepartmentAsync(db, candidate.DepartmentId, ct);
        var hiredEmployee = await LoadHiredEmployeeAsync(db, candidate.HiredEmployeeId, ct);
        var editable = !candidate.IsHired;
        var tasks = await LoadTasksAsync(db, id, editable, ct);
        var offer = await LoadOfferForCandidateAsync(db, access, candidate, today, ct);
        var stage = HiringRules.StageOf(
            candidate.HiredEmployeeId,
            offer?.Status,
            offer?.ValidUntil,
            tasks.Count > 0,
            today
        );

        return new CandidateDetailResponse(
            candidate.Id,
            candidate.Name,
            candidate.Email,
            candidate.Phone,
            candidate.JobTitle,
            department,
            stage,
            hiredEmployee,
            tasks,
            offer,
            new CandidateAccess(
                Edit: editable,
                Delete: editable,
                AddTask: editable,
                CreateOffer: editable && offer is null,
                Hire: editable && offer?.Status == JobOfferStatus.Accepted
            ),
            candidate.CreatedAt,
            candidate.UpdatedAt
        );
    }

    public static async Task<JobOfferResponse?> LoadOfferByIdAsync(
        AppDbContext db,
        Access access,
        Guid offerId,
        DateOnly today,
        CancellationToken ct
    )
    {
        var offer = await db.Set<JobOffer>()
            .AsNoTracking()
            .SingleOrDefaultAsync(o => o.Id == offerId, ct);
        if (offer is null)
        {
            return null;
        }

        var hired = await db.Set<Candidate>()
            .AsNoTracking()
            .Where(c => c.Id == offer.CandidateId)
            .Select(c => c.HiredEmployeeId != null)
            .SingleAsync(ct);

        return await BuildOfferResponseAsync(db, access, offer, hired, today, ct);
    }

    private static Task<NamedReference?> LoadDepartmentAsync(
        AppDbContext db,
        Guid? departmentId,
        CancellationToken ct
    ) =>
        departmentId is { } id
            ? db.Set<Department>()
                .AsNoTracking()
                .Where(d => d.Id == id)
                .Select(d => new NamedReference(d.Id, d.Name))
                .SingleOrDefaultAsync(ct)
            : Task.FromResult<NamedReference?>(null);

    private static Task<HiredEmployeeSummary?> LoadHiredEmployeeAsync(
        AppDbContext db,
        Guid? employeeId,
        CancellationToken ct
    ) =>
        employeeId is { } id
            ? db.Set<Employee>()
                .AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new HiredEmployeeSummary(e.Id, e.Name, e.EmployeeNumber))
                .SingleOrDefaultAsync(ct)
            : Task.FromResult<HiredEmployeeSummary?>(null);

    private static async Task<List<CandidateTaskResponse>> LoadTasksAsync(
        AppDbContext db,
        Guid candidateId,
        bool editable,
        CancellationToken ct
    )
    {
        var rows = await (
            from task in db.Set<CandidateTask>().AsNoTracking()
            join provider in db.Set<Employee>().AsNoTracking()
                on task.FeedbackProviderId equals provider.Id
                into providers
            from provider in providers.DefaultIfEmpty()
            where task.CandidateId == candidateId
            orderby task.StartsOn, task.CreatedAt, task.Id
            select new
            {
                task.Id,
                task.CandidateId,
                task.Name,
                task.Description,
                task.StartsOn,
                task.EndsOn,
                ProviderId = task.FeedbackProviderId,
                ProviderName = provider != null ? provider.Name : null,
                task.Status,
                task.Feedback,
            }
        ).ToListAsync(ct);

        return rows.Select(t => new CandidateTaskResponse(
                t.Id,
                t.CandidateId,
                t.Name,
                t.Description,
                t.StartsOn,
                t.EndsOn,
                t.ProviderId is { } pid && t.ProviderName is not null
                    ? new NamedReference(pid, t.ProviderName)
                    : null,
                t.Status,
                t.Feedback,
                CanEdit: editable,
                CanDelete: editable,
                CanRecordFeedback: editable
            ))
            .ToList();
    }

    private static async Task<JobOfferResponse?> LoadOfferForCandidateAsync(
        AppDbContext db,
        Access access,
        Candidate candidate,
        DateOnly today,
        CancellationToken ct
    )
    {
        var offer = await db.Set<JobOffer>()
            .AsNoTracking()
            .SingleOrDefaultAsync(o => o.CandidateId == candidate.Id, ct);
        return offer is null
            ? null
            : await BuildOfferResponseAsync(db, access, offer, candidate.IsHired, today, ct);
    }

    private static async Task<JobOfferResponse> BuildOfferResponseAsync(
        AppDbContext db,
        Access access,
        JobOffer offer,
        bool candidateIsHired,
        DateOnly today,
        CancellationToken ct
    )
    {
        var company = await db.Set<Company>()
            .AsNoTracking()
            .Where(c => c.Id == offer.CompanyId)
            .Select(c => new NamedReference(c.Id, c.Name))
            .SingleAsync(ct);
        var department = await LoadDepartmentAsync(db, offer.DepartmentId, ct);
        var actors = await LoadActorsAsync(db, offer, ct);
        var documents = await LoadOfferDocumentsAsync(db, offer.Id, ct);

        var isDraft = offer.Status == JobOfferStatus.Draft && !candidateIsHired;
        var canSeePay = access.CanViewPayOf(Guid.Empty);
        return new JobOfferResponse(
            offer.Id,
            offer.CandidateId,
            offer.JobTitle,
            company,
            department,
            offer.WorkType,
            offer.TimeType,
            offer.JoiningDate,
            offer.ValidUntil,
            offer.Status,
            offer.IsExpired(today),
            offer.ReleasedAt,
            ActorRef(offer.ReleasedBy, actors),
            offer.RespondedAt,
            ActorRef(offer.ResponseRecordedBy, actors),
            offer.ResponseNote,
            documents,
            new JobOfferAccess(
                Edit: isDraft,
                // HIRE-23: offered only when Release would succeed today, so a Draft whose dates
                // no longer allow it shows "Edit offer" instead of a button that is refused.
                Release: !candidateIsHired
                    && HiringRules.CanReleaseOffer(
                        offer.Status,
                        offer.ValidUntil,
                        offer.JoiningDate,
                        today
                    ),
                RecordAnswer: !candidateIsHired
                    && HiringRules.CanRecordOfferAnswer(offer.Status, offer.ValidUntil, today),
                Delete: !candidateIsHired,
                ViewPay: canSeePay,
                EditPay: isDraft && canSeePay,
                ManageDocuments: isDraft
            )
        );
    }

    private static async Task<Dictionary<Guid, string>> LoadActorsAsync(
        AppDbContext db,
        JobOffer offer,
        CancellationToken ct
    )
    {
        Guid[] actorIds =
        [
            .. new[] { offer.ReleasedBy, offer.ResponseRecordedBy }.OfType<Guid>().Distinct(),
        ];
        return actorIds.Length == 0
            ? new Dictionary<Guid, string>()
            : await db.Set<Employee>()
                .AsNoTracking()
                .Where(e => actorIds.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id, e => e.Name, ct);
    }

    private static Task<List<JobOfferDocumentResponse>> LoadOfferDocumentsAsync(
        AppDbContext db,
        Guid offerId,
        CancellationToken ct
    ) =>
        db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.JobOfferDocument && f.OwnerId == offerId)
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .Select(f => new JobOfferDocumentResponse(
                f.Id,
                f.FileName,
                f.ContentType,
                f.SizeBytes,
                FileUrl(f.Id)
            ))
            .ToListAsync(ct);

    private static NamedReference? ActorRef(Guid? id, Dictionary<Guid, string> actors) =>
        id is { } actorId && actors.TryGetValue(actorId, out var name)
            ? new NamedReference(actorId, name)
            : null;
}
