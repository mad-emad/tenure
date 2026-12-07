using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>
/// The one shape of the three request lists (own, team, everyone; 04-security.md AUTHZ-09) with
/// the filters and sorts of EXP-33; each endpoint fixes its scope before calling it.
/// </summary>
public static class ExpenseRequestList
{
    /// <summary>The filters every list takes (EXP-33); the team and organization lists add the person.</summary>
    public sealed record Filters
    {
        public ExpenseRequestStatus? Status { get; init; }

        /// <summary>A request matches when any of its items has this category.</summary>
        public Guid? CategoryId { get; init; }

        /// <summary>Submitted on or after this organization-local date.</summary>
        public DateOnly? From { get; init; }

        /// <summary>Submitted on or before this organization-local date.</summary>
        public DateOnly? To { get; init; }
    }

    public sealed record Item(
        Guid Id,
        ExpensePerson Employee,
        string Title,
        ExpenseRequestStatus Status,
        decimal Total,
        int ItemCount,
        IReadOnlyList<ExpenseItemCategory> Categories,
        DateTimeOffset CreatedAt,
        DateOnly SubmittedOn,
        DateOnly? PaidOn,
        DateOnly? EmploymentEndsOn
    );

    private sealed class Row
    {
        public Guid Id { get; init; }
        public Guid EmployeeId { get; init; }
        public string Name { get; init; } = "";
        public string Title { get; init; } = "";
        public ExpenseRequestStatus Status { get; init; }
        public decimal Total { get; init; }
        public int ItemCount { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
        public DateTimeOffset? PaidAt { get; init; }
        public DateOnly? EndDate { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("-submittedAt")
    {
        ["submittedAt"] = r => r.CreatedAt,
        ["total"] = r => r.Total,
        ["status"] = r => r.Status,
    };

    public const string MineDescription = "`q` searches the request title.";

    public const string Description = "`q` searches the request title and the person's name.";

    public static async Task<PagedResponse<Item>> PageAsync(
        AppDbContext db,
        Access access,
        IQueryable<ExpenseRequest> scoped,
        Filters filters,
        Guid? employeeId,
        bool searchNames,
        PagedRequest paging,
        OrgClock clock,
        CancellationToken ct
    )
    {
        scoped = Filter(scoped, db, filters, employeeId, clock);
        var page = await QueryRows(db, scoped, searchNames, paging)
            .ToPagedResponseAsync(paging, ct);
        var categories = await LoadCategoriesAsync(db, [.. page.Items.Select(r => r.Id)], ct);
        return new PagedResponse<Item>(
            [.. page.Items.Select(r => ToItem(r, access, clock, categories))],
            page.Total,
            page.Page,
            page.PageSize
        );
    }

    private static IQueryable<Row> QueryRows(
        AppDbContext db,
        IQueryable<ExpenseRequest> scoped,
        bool searchNames,
        PagedRequest paging
    )
    {
        var rows =
            from r in scoped.AsNoTracking()
            join e in db.Set<Employee>() on r.EmployeeId equals e.Id
            select new Row
            {
                Id = r.Id,
                EmployeeId = r.EmployeeId,
                Name = e.Name,
                Title = r.Title,
                Status = r.Status,
                Total = db.Set<ExpenseItem>()
                    .Where(i => i.ExpenseRequestId == r.Id)
                    .Sum(i => i.Amount),
                ItemCount = db.Set<ExpenseItem>().Count(i => i.ExpenseRequestId == r.Id),
                CreatedAt = r.CreatedAt,
                PaidAt = r.PaidAt,
                EndDate = e.EndDate,
            };
        return (
            searchNames
                ? rows.WhereSearch(paging.Q, r => r.Title, r => r.Name)
                : rows.WhereSearch(paging.Q, r => r.Title)
        ).SortBy(paging.Sort, Sorts);
    }

    private static async Task<ILookup<Guid, ExpenseItemCategory>> LoadCategoriesAsync(
        AppDbContext db,
        List<Guid> ids,
        CancellationToken ct
    ) =>
        (
            await (
                from i in db.Set<ExpenseItem>().AsNoTracking()
                join c in db.Set<ExpenseCategory>() on i.ExpenseCategoryId equals c.Id
                where ids.Contains(i.ExpenseRequestId)
                select new
                {
                    i.ExpenseRequestId,
                    Category = new ExpenseItemCategory(c.Id, c.Name, c.Icon, c.Color),
                }
            ).ToListAsync(ct)
        ).ToLookup(c => c.ExpenseRequestId, c => c.Category);

    private static Item ToItem(
        Row r,
        Access access,
        OrgClock clock,
        ILookup<Guid, ExpenseItemCategory> categories
    ) =>
        new(
            r.Id,
            new ExpensePerson(r.EmployeeId, r.Name),
            r.Title,
            r.Status,
            r.Total,
            r.ItemCount,
            [
                .. categories[r.Id]
                    .DistinctBy(c => c.Id)
                    .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase),
            ],
            r.CreatedAt,
            clock.ToLocalDate(r.CreatedAt),
            r.PaidAt is { } paidAt ? clock.ToLocalDate(paidAt) : null,
            RequestNotes.EmploymentEndsOn(
                access,
                r.EmployeeId,
                r.Status is ExpenseRequestStatus.Waiting or ExpenseRequestStatus.Approved,
                r.EndDate
            )
        );

    private static IQueryable<ExpenseRequest> Filter(
        IQueryable<ExpenseRequest> query,
        AppDbContext db,
        Filters filters,
        Guid? employeeId,
        OrgClock clock
    )
    {
        if (filters.From is { } from && filters.To is { } to && from > to)
        {
            throw new InvalidRequestException("to", "The end date is before the start date.");
        }

        if (filters.Status is { } status)
        {
            query = query.Where(r => r.Status == status);
        }

        if (filters.CategoryId is { } categoryId)
        {
            query = query.Where(r =>
                db.Set<ExpenseItem>()
                    .Any(i => i.ExpenseRequestId == r.Id && i.ExpenseCategoryId == categoryId)
            );
        }

        if (employeeId is { } person)
        {
            query = query.Where(r => r.EmployeeId == person);
        }

        if (filters.From is { } start)
        {
            var since = clock.ToInstant(start, TimeOnly.MinValue);
            query = query.Where(r => r.CreatedAt >= since);
        }

        if (filters.To is { } end)
        {
            var before = clock.ToInstant(end.AddDays(1), TimeOnly.MinValue);
            query = query.Where(r => r.CreatedAt < before);
        }

        return query;
    }
}
