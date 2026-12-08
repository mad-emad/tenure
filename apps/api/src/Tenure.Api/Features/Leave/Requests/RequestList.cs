using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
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
/// The one shape of the leave request lists (own, team, everyone; 04-security.md AUTHZ-09); each endpoint fixes its scope before calling it. The current working calendar determines the day cost.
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
        public DateOnly JoiningDate { get; init; }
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
        "`q` searches the person and policy names. The default sort is the first leave day, latest first.";

    public static async Task<PagedResponse<Item>> PageAsync(
        AppDbContext db,
        Access access,
        IWorkCalendar calendar,
        IQueryable<LeaveRequest> scoped,
        RequestFilters filters,
        PagedRequest paging,
        CancellationToken ct
    )
    {
        if (filters.From > filters.To)
        {
            throw new InvalidRequestException("to", "The end date is before the start date.");
        }

        var page = await Rows(db, scoped, filters)
            .WhereSearch(paging.Q, r => r.Name, r => r.PolicyName)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);
        var days = await CostsAsync(db, calendar, page.Items, ct);
        return new PagedResponse<Item>(
            [.. page.Items.Select(r => ToItem(access, r, days.GetValueOrDefault(r.Id)))],
            page.Total,
            page.Page,
            page.PageSize
        );
    }

    private static async Task<Dictionary<Guid, decimal>> CostsAsync(
        AppDbContext db,
        IWorkCalendar calendar,
        IReadOnlyList<Row> rows,
        CancellationToken ct
    )
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var ids = rows.Select(row => row.Id).ToList();
        var halves = (
            await db.Set<LeaveRequestDay>()
                .AsNoTracking()
                .Where(day => ids.Contains(day.LeaveRequestId))
                .Select(day => new { day.LeaveRequestId, day.Date })
                .ToListAsync(ct)
        ).ToLookup(day => day.LeaveRequestId, day => day.Date);
        var result = new Dictionary<Guid, decimal>();
        foreach (var group in rows.GroupBy(row => row.EmployeeId))
        {
            var person = group.First();
            var schedule = await calendar.GetDaysAsync(
                group.Key,
                group.Min(row => row.StartDate),
                group.Max(row => row.EndDate),
                ct
            );
            var employment = new EmploymentWindow(person.JoiningDate, person.EndOfEmployment);
            var working = schedule
                .Where(day => LeaveRules.IsWorkingDay(day.Kind, day.Date, employment))
                .Select(day => day.Date)
                .ToHashSet();
            foreach (var row in group)
            {
                result[row.Id] = LeaveRules.Cost(
                    halves[row.Id].Count(working.Contains),
                    isWorkingDay: true
                );
            }
        }

        return result;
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
                JoiningDate = e.JoiningDate,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                EndOfEmployment = e.EndDate,
            };
    }

    private static Item ToItem(Access access, Row r, decimal days) =>
        new(
            r.Id,
            new LeaveEmployee(r.EmployeeId, r.Name),
            new LeavePolicyRef(r.PolicyId, r.PolicyName, r.Color, r.Type),
            r.StartDate,
            r.EndDate,
            r.FirstDay,
            days,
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
