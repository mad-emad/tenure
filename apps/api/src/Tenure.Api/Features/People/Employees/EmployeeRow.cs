using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// One person with the names the lists show, flat so search, filters and sort keys address it in
/// SQL. The directory, the people list and the export read it; each returns only its own fields
/// (PPL-63).
/// </summary>
public sealed class EmployeeRow
{
    public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public string EmployeeNumber { get; init; } = "";
    public string JobTitle { get; init; } = "";
    public Guid CompanyId { get; init; }
    public string CompanyName { get; init; } = "";
    public Guid? DepartmentId { get; init; }
    public string? DepartmentName { get; init; }
    public Guid? ReportingManagerId { get; init; }
    public string? ReportingManagerName { get; init; }
    public string WorkEmail { get; init; } = "";
    public Guid? PictureFileId { get; init; }
    public AccountKind Kind { get; init; }
    public bool Activated { get; init; }
    public bool AccessSuspended { get; init; }
    public DateOnly JoiningDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public DateTimeOffset? InvitationExpiresAt { get; init; }

    public string? PictureUrl => PictureFileId is { } id ? EmployeeRows.FileUrl(id) : null;

    public LifecycleState StateOn(DateOnly today) => PeopleRules.StateOf(EndDate, Activated, today);
}

public static class EmployeeRows
{
    public static string FileUrl(Guid fileId) => $"/api/v1/files/{fileId}";

    /// <summary>Every person of the organization as a row, unfiltered and unsorted.</summary>
    public static IQueryable<EmployeeRow> Query(AppDbContext db) =>
        from e in db.Set<Employee>()
        join a in db.Set<Account>() on e.Id equals a.Id
        join c in db.Set<Company>() on e.CompanyId equals c.Id
        select new EmployeeRow
        {
            Id = e.Id,
            Name = e.Name,
            EmployeeNumber = e.EmployeeNumber,
            JobTitle = e.JobTitle,
            CompanyId = e.CompanyId,
            CompanyName = c.Name,
            DepartmentId = e.DepartmentId,
            DepartmentName = db.Set<Department>()
                .Where(d => d.Id == e.DepartmentId)
                .Select(d => d.Name)
                .FirstOrDefault(),
            ReportingManagerId = e.ReportingManagerId,
            ReportingManagerName = db.Set<Employee>()
                .Where(m => m.Id == e.ReportingManagerId)
                .Select(m => m.Name)
                .FirstOrDefault(),
            WorkEmail = a.Email ?? "",
            PictureFileId = db.Set<StoredFile>()
                .Where(f => f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == e.Id)
                .Select(f => (Guid?)f.Id)
                .FirstOrDefault(),
            Kind = a.Kind,
            Activated = a.ActivatedAt != null,
            AccessSuspended = a.AccessSuspendedAt != null,
            JoiningDate = e.JoiningDate,
            EndDate = e.EndDate,
            InvitationExpiresAt = db.Set<AccountToken>()
                .Where(t =>
                    t.AccountId == e.Id
                    && t.Purpose == TokenPurpose.Invitation
                    && t.UsedAt == null
                    && t.RevokedAt == null
                )
                .OrderByDescending(t => t.ExpiresAt)
                .Select(t => (DateTimeOffset?)t.ExpiresAt)
                .FirstOrDefault(),
        };

    /// <summary>Keeps the rows in any of the lifecycle states on <paramref name="today"/>.</summary>
    public static IQueryable<EmployeeRow> InStates(
        this IQueryable<EmployeeRow> rows,
        IReadOnlyCollection<LifecycleState> states,
        DateOnly today
    )
    {
        var invited = states.Contains(LifecycleState.Invited);
        var active = states.Contains(LifecycleState.Active);
        var ended = states.Contains(LifecycleState.Ended);
        return rows.Where(r =>
            (ended && r.EndDate != null && r.EndDate < today)
            || (
                (r.EndDate == null || r.EndDate >= today)
                && ((invited && !r.Activated) || (active && r.Activated))
            )
        );
    }

    /// <summary>The filters the people list and its export share (PPL-61).</summary>
    public static IQueryable<EmployeeRow> Filtered(
        this IQueryable<EmployeeRow> rows,
        Guid? companyId,
        Guid? departmentId,
        AccountKind? accountKind
    )
    {
        if (companyId is { } company)
        {
            rows = rows.Where(r => r.CompanyId == company);
        }

        if (departmentId is { } department)
        {
            rows = rows.Where(r => r.DepartmentId == department);
        }

        if (accountKind is { } kind)
        {
            rows = rows.Where(r => r.Kind == kind);
        }

        return rows;
    }
}
