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
using Tenure.Api.Features.Compensation.Domain;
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
    private static readonly DateOnly EarliestBirthDate = new(1900, 1, 1);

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

        [StringLength(Employee.PhoneMaxLength)]
        public string? Phone
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(255)]
        public string? PersonalEmail
        {
            get;
            init => field = TextInput.Clean(value);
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

        [StringLength(Employee.PhoneMaxLength)]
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
    }

    public sealed record Response(Guid EmployeeId, string EmployeeNumber);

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
        ValidateExtraFields(request, clock.Today);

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
        var employeeId = await directory.CreateEmployeeAsync(
            new NewEmployee(
                request.Name,
                request.WorkEmail,
                request.CompanyId,
                request.DepartmentId,
                request.JobTitle ?? "",
                request.JoiningDate,
                request.ReportingManagerId,
                request.ShiftId,
                offer.BasicSalary
            ),
            ct
        );

        var employeeNumber = ApplyExtraHireFields(db, employeeId, request, offer);
        candidate.MarkHired(employeeId);
        // HIRE-45: audit event on the candidate naming the new employee number.
        activity.Record(ActivityAction.Hired, candidate, $"Hired as employee {employeeNumber}");

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Ok(new Response(employeeId, employeeNumber));
    }

    private static void ValidateExtraFields(Request request, DateOnly today)
    {
        if (request.DateOfBirth is { } dob && (dob < EarliestBirthDate || dob > today))
        {
            throw new InvalidRequestException(
                "dateOfBirth",
                "The date of birth must be between 1900-01-01 and today."
            );
        }

        if (
            !string.IsNullOrEmpty(request.PersonalEmail)
            && !new EmailAddressAttribute().IsValid(request.PersonalEmail)
        )
        {
            throw new InvalidRequestException("personalEmail", "Enter a valid email address.");
        }
    }

    // Interim: NewEmployee currently carries core fields and BasicSalary only. Once the integrator
    // extends NewEmployee and EmployeeDirectory.CreateEmployeeAsync with the remaining Add-person
    // fields and PaymentMethod (WP-17 report request), this helper can be removed.
    private static string ApplyExtraHireFields(
        AppDbContext db,
        Guid employeeId,
        Request request,
        JobOffer offer
    )
    {
        var employee = db
            .ChangeTracker.Entries<Employee>()
            .Single(e => e.Entity.Id == employeeId)
            .Entity;
        employee.ChangeEmployment(
            request.CompanyId,
            request.JobTitle ?? "",
            request.JoiningDate,
            request.WorkType,
            request.TimeType,
            request.NoticePeriod,
            request.WorkLocation ?? ""
        );
        employee.ChangePersonalDetails(
            request.Gender,
            request.DateOfBirth,
            request.Nationality ?? "",
            request.MaritalStatus
        );
        employee.ChangeContactDetails(
            request.Phone ?? "",
            request.PersonalEmail ?? "",
            request.Address ?? "",
            request.EmergencyContactName ?? "",
            request.EmergencyContactPhone ?? "",
            request.EmergencyContactRelation ?? ""
        );

        var pay = db
            .ChangeTracker.Entries<PayStructure>()
            .Single(e => e.Entity.EmployeeId == employeeId)
            .Entity;
        pay.Change(offer.BasicSalary ?? 0m, offer.PaymentMethod);

        return employee.EmployeeNumber;
    }
}
