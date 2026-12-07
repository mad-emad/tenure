using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Balances;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Requests;

/// <summary>A leave request's policy, as lists and the detail name it.</summary>
public sealed record LeavePolicyRef(Guid Id, string Name, TagColor Color, LeavePolicyType Type);

/// <summary>The filters of the Organization list (LEAVE-82); the other lists take only the status.</summary>
public sealed record RequestFilters
{
    public LeaveRequestStatus? Status { get; init; }

    public Guid? LeavePolicyId { get; init; }

    public Guid? CompanyId { get; init; }

    public Guid? DepartmentId { get; init; }

    public Guid? EmployeeId { get; init; }

    /// <summary>Requests whose range ends on or after this date (X-07).</summary>
    public DateOnly? From { get; init; }

    /// <summary>Requests whose range starts on or before this date (X-07).</summary>
    public DateOnly? To { get; init; }
}

/// <summary>
/// The one shape of the leave request lists (own, team, everyone; 04-security.md AUTHZ-09); each
/// endpoint fixes its scope before calling it. The days are the request's halves × 0.5 as filed
/// (DM-82); the detail reads their cost now.
/// </summary>
public static class RequestList
{
    public sealed record Item(
        Guid Id,
        LeaveEmployee Employee,
        LeavePolicyRef Policy,
        DateOnly StartDate,
        DateOnly EndDate,
        DateOnly? FirstDay,
        decimal Days,
        LeaveRequestStatus Status,
        DateTimeOffset CreatedAt,
        DateOnly? EmploymentEndsOn
    );

    // A class with init members, because EF Core translates sorts on members it set.
    private sealed class Row
    {
        public Guid Id { get; init; }
        public Guid EmployeeId { get; init; }
        public string Name { get; init; } = "";
        public Guid PolicyId { get; init; }
        public string PolicyName { get; init; } = "";
        public TagColor Color { get; init; }
        public LeavePolicyType Type { get; init; }
        public DateOnly StartDate { get; init; }
        public DateOnly EndDate { get; init; }
        public DateOnly? FirstDay { get; init; }
        public int Halves { get; init; }
        public LeaveRequestStatus Status { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
        public DateOnly? EndOfEmployment { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("-firstDay")
    {
        ["firstDay"] = r => r.FirstDay,
        ["createdAt"] = r => r.CreatedAt,
        ["name"] = r => r.Name,
    };

    public const string Description =
        "`q` searches the person's name. The default sort is the first leave day, latest first.";

    public static async Task<PagedResponse<Item>> PageAsync(
        AppDbContext db,
        Access access,
        IQueryable<LeaveRequest> scoped,
        RequestFilters filters,
        PagedRequest paging,
        CancellationToken ct
    )
    {
        var page = await Rows(db, scoped, filters)
            .WhereSearch(paging.Q, r => r.Name)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);
        return new PagedResponse<Item>(
            [.. page.Items.Select(r => ToItem(access, r))],
            page.Total,
            page.Page,
            page.PageSize
        );
    }

    /// <summary>
    /// A person's requests of today's leave year and the next, newest first, for their profile:
    /// a request covers at most these two years (LEAVE-51), so the list stays short.
    /// </summary>
    public static async Task<IReadOnlyList<Item>> OfPersonAsync(
        AppDbContext db,
        Access access,
        Guid employeeId,
        DateOnly today,
        CancellationToken ct
    )
    {
        var rows = await Rows(
                db,
                db.Set<LeaveRequest>().Where(r => r.EmployeeId == employeeId),
                new RequestFilters { From = new DateOnly(today.Year, 1, 1) }
            )
            .OrderByDescending(r => r.FirstDay)
            .ThenByDescending(r => r.Id)
            .ToListAsync(ct);
        return [.. rows.Select(r => ToItem(access, r))];
    }

    private static IQueryable<Row> Rows(
        AppDbContext db,
        IQueryable<LeaveRequest> scoped,
        RequestFilters f
    )
    {
        if (f.Status is { } status)
        {
            scoped = scoped.Where(r => r.Status == status);
        }

        if (f.LeavePolicyId is { } policyId)
        {
            scoped = scoped.Where(r => r.LeavePolicyId == policyId);
        }

        if (f.EmployeeId is { } employeeId)
        {
            scoped = scoped.Where(r => r.EmployeeId == employeeId);
        }

        if (f.From is { } from)
        {
            scoped = scoped.Where(r => r.EndDate >= from);
        }

        if (f.To is { } to)
        {
            scoped = scoped.Where(r => r.StartDate <= to);
        }

        var people = db.Set<Employee>().AsQueryable();
        if (f.CompanyId is { } companyId)
        {
            people = people.Where(e => e.CompanyId == companyId);
        }

        if (f.DepartmentId is { } departmentId)
        {
            people = people.Where(e => e.DepartmentId == departmentId);
        }

        return from r in scoped.AsNoTracking()
            join e in people on r.EmployeeId equals e.Id
            join p in db.Set<LeavePolicy>() on r.LeavePolicyId equals p.Id
            select new Row
            {
                Id = r.Id,
                EmployeeId = r.EmployeeId,
                Name = e.Name,
                PolicyId = p.Id,
                PolicyName = p.Name,
                Color = p.Color,
                Type = p.Type,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                FirstDay = db.Set<LeaveRequestDay>()
                    .Where(d => d.LeaveRequestId == r.Id)
                    .Min(d => (DateOnly?)d.Date),
                Halves = db.Set<LeaveRequestDay>().Count(d => d.LeaveRequestId == r.Id),
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                EndOfEmployment = e.EndDate,
            };
    }

    private static Item ToItem(Access access, Row r) =>
        new(
            r.Id,
            new LeaveEmployee(r.EmployeeId, r.Name),
            new LeavePolicyRef(r.PolicyId, r.PolicyName, r.Color, r.Type),
            r.StartDate,
            r.EndDate,
            r.FirstDay,
            r.Halves * LeaveRules.HalfDayCost,
            r.Status,
            r.CreatedAt,
            RequestNotes.EmploymentEndsOn(
                access,
                r.EmployeeId,
                r.Status == LeaveRequestStatus.Waiting,
                r.EndOfEmployment
            )
        );
}
