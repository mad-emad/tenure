using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring.Candidates;

/// <summary>
/// <c>POST /api/v1/candidates/{id}/hire</c>: an Admin hires a candidate whose offer is Accepted
/// (HIRE-40 to HIRE-45). Locks the candidate row first, creates the employee through
/// <see cref="IEmployeeDirectory"/>, links the candidate in the same transaction, and copies the
/// offer's pay server-side even when the Admin does not hold the compensation permission.
/// </summary>
public static class HireCandidate
{
    // People's PeopleRules.PhonePattern and PersonalEmailMaxLength (PPL-02). Hiring may use
    // only People's Domain types (API-07), so they are repeated here, and
    // HireCandidateRequestTests fails when this request's rules drift from PersonDetailsRequest's.
    private const string PhonePattern = @"^[0-9 +\-()]*$";
    private const int PersonalEmailMaxLength = 255;

    /// <summary>
    /// The fields of "Add person" (PersonDetailsRequest plus the work email, shift and invitation),
    /// with exactly its limits (HIRE-42).
    /// </summary>
    public sealed record Request
    {
        [Required, StringLength(Employee.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(Account.EmailMaxLength), EmailAddress]
        public required string WorkEmail
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public required Guid CompanyId { get; init; }
        public Guid? DepartmentId { get; init; }
        public Guid? ReportingManagerId { get; init; }

        [StringLength(Employee.JobTitleMaxLength)]
        public string? JobTitle
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public required DateOnly JoiningDate { get; init; }
        public required Guid ShiftId { get; init; }

        public WorkType WorkType { get; init; } = WorkType.Permanent;
        public TimeType TimeType { get; init; } = TimeType.FullTime;
        public NoticePeriod NoticePeriod { get; init; } = NoticePeriod.None;

        [StringLength(Employee.WorkLocationMaxLength)]
        public string? WorkLocation
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public Gender? Gender { get; init; }
        public DateOnly? DateOfBirth { get; init; }

        [StringLength(Employee.NationalityMaxLength)]
        public string? Nationality
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public MaritalStatus? MaritalStatus { get; init; }

        [StringLength(Employee.PhoneMaxLength), RegularExpression(PhonePattern)]
        public string? Phone
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(PersonalEmailMaxLength), EmailAddress]
        public string? PersonalEmail
        {
            get;
            // Null when empty, so [EmailAddress] checks only a value that was given (PPL-02).
            init => field = TextInput.Clean(value) is { Length: > 0 } email ? email : null;
        }

        [StringLength(Employee.AddressMaxLength)]
        public string? Address
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Employee.EmergencyContactNameMaxLength)]
        public string? EmergencyContactName
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Employee.PhoneMaxLength), RegularExpression(PhonePattern)]
        public string? EmergencyContactPhone
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Employee.EmergencyContactRelationMaxLength)]
        public string? EmergencyContactRelation
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public bool SendInvitation { get; init; } = true;

        public PersonFields ToFields() =>
            new()
            {
                Name = Name,
                WorkEmail = WorkEmail,
                CompanyId = CompanyId,
                DepartmentId = DepartmentId,
                ReportingManagerId = ReportingManagerId,
                JobTitle = JobTitle ?? "",
                JoiningDate = JoiningDate,
                WorkType = WorkType,
                TimeType = TimeType,
                NoticePeriod = NoticePeriod,
                WorkLocation = WorkLocation ?? "",
                Gender = Gender,
                DateOfBirth = DateOfBirth,
                Nationality = Nationality ?? "",
                MaritalStatus = MaritalStatus,
                Phone = Phone ?? "",
                PersonalEmail = PersonalEmail ?? "",
                Address = Address ?? "",
                EmergencyContactName = EmergencyContactName ?? "",
                EmergencyContactPhone = EmergencyContactPhone ?? "",
                EmergencyContactRelation = EmergencyContactRelation ?? "",
            };
    }

    public sealed record Response(Guid EmployeeId, string EmployeeNumber, LinkDelivery? Invitation);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/hire", Handle)
            .WithName(nameof(HireCandidate))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        RowLocks locks,
        IEmployeeDirectory directory,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // HIRE-44: lock the candidate row first and re-read it so concurrent hires produce one employee.
        await locks.LockAsync<Candidate>(id, ct);
        var candidate = await db.RequireAsync<Candidate>(id, ct);
        candidate.EnsureNotHired();

        var offer = await db.Set<JobOffer>()
            .AsNoTracking()
            .SingleOrDefaultAsync(o => o.CandidateId == id, ct);
        if (offer is null)
        {
            var hasTasks = await db.Set<CandidateTask>().AnyAsync(t => t.CandidateId == id, ct);
            throw DomainException.StateChanged(
                HiringRules.StageOf(null, null, null, hasTasks, clock.Today)
            );
        }

        if (offer.Status != JobOfferStatus.Accepted)
        {
            throw DomainException.StateChanged(
                HiringRules.StageOf(null, offer.Status, offer.ValidUntil, false, clock.Today)
            );
        }

        // HIRE-42: creates the employee via People's directory contract and copies the offer's pay.
        var created = await directory.CreateEmployeeAsync(
            new NewEmployee(
                request.ToFields(),
                request.ShiftId,
                offer.BasicSalary,
                offer.PaymentMethod,
                request.SendInvitation
            ),
            ct
        );
        candidate.MarkHired(created.Id);
        // HIRE-45: audit event on the candidate naming the new employee number.
        activity.Record(
            ActivityAction.Hired,
            candidate,
            $"Hired as employee {created.EmployeeNumber}"
        );

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Ok(
            new Response(
                created.Id,
                created.EmployeeNumber,
                await directory.DeliverInvitationAsync(created, ct)
            )
        );
    }
}
