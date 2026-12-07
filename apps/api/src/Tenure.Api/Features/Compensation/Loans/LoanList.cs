using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// The one shape of the loan lists (own and everyone's, 04-security.md AUTHZ-09) and of the export,
/// with the search, filters and sorts of LOAN-21; each endpoint fixes its scope first.
/// </summary>
public static class LoanList
{
    public sealed record Item(
        Guid Id,
        LoanResponse.Person Employee,
        Guid LoanTypeId,
        string LoanTypeName,
        decimal Amount,
        LoanStatus Status,
        DateTimeOffset SubmittedAt,
        DateTimeOffset? DecidedAt,
        bool ApprovedAutomatically,
        DateOnly? PaidOutOn,
        DateOnly? CompletedOn,
        DateOnly? EmploymentEndsOn
    );

    /// <summary>The filters of LOAN-21, from the query.</summary>
    public sealed record Filters(LoanStatus? Status, Guid? LoanTypeId, Guid? EmployeeId);

    // A class with init members, because EF Core translates sorts on members it set.
    internal sealed class Row
    {
        public Guid Id { get; init; }
        public Guid EmployeeId { get; init; }
        public string Name { get; init; } = "";
        public string EmployeeNumber { get; init; } = "";
        public Guid LoanTypeId { get; init; }
        public string LoanTypeName { get; init; } = "";
        public decimal Amount { get; init; }
        public LoanStatus Status { get; init; }
        public DateTimeOffset SubmittedAt { get; init; }
        public DateTimeOffset? DecidedAt { get; init; }
        public Guid? DecidedBy { get; init; }
        public DateOnly? PaidOutOn { get; init; }
        public DateOnly? CompletedOn { get; init; }
        public DateOnly? EndDate { get; init; }
    }

    internal static readonly SortKeys<Row> Sorts = new("-submittedAt")
    {
        ["submittedAt"] = r => r.SubmittedAt,
        ["amount"] = r => r.Amount,
        ["status"] = r => r.Status,
    };

    public const string Description = "`q` searches the person's name and employee number.";

    /// <summary>The matching rows, searched, filtered and sorted, not yet paged.</summary>
    internal static IQueryable<Row> Query(
        AppDbContext db,
        IQueryable<Loan> scoped,
        Filters filters,
        PagedRequest paging
    )
    {
        if (filters.Status is { } status)
        {
            scoped = scoped.Where(l => l.Status == status);
        }

        if (filters.LoanTypeId is { } type)
        {
            scoped = scoped.Where(l => l.LoanTypeId == type);
        }

        if (filters.EmployeeId is { } person)
        {
            scoped = scoped.Where(l => l.EmployeeId == person);
        }

        return (
            from l in scoped.AsNoTracking()
            join e in db.Set<Employee>() on l.EmployeeId equals e.Id
            join t in db.Set<LoanType>() on l.LoanTypeId equals t.Id
            select new Row
            {
                Id = l.Id,
                EmployeeId = l.EmployeeId,
                Name = e.Name,
                EmployeeNumber = e.EmployeeNumber,
                LoanTypeId = l.LoanTypeId,
                LoanTypeName = t.Name,
                Amount = l.Amount,
                Status = l.Status,
                SubmittedAt = l.CreatedAt,
                DecidedAt = l.DecidedAt,
                DecidedBy = l.DecidedBy,
                PaidOutOn = l.PaidOutOn,
                CompletedOn = l.CompletedOn,
                EndDate = e.EndDate,
            }
        )
            .WhereSearch(paging.Q, r => r.Name, r => r.EmployeeNumber)
            .SortBy(paging.Sort, Sorts);
    }

    internal static Item ToItem(Access access, Row r) =>
        new(
            r.Id,
            new LoanResponse.Person(r.EmployeeId, r.Name, r.EmployeeNumber),
            r.LoanTypeId,
            r.LoanTypeName,
            r.Amount,
            r.Status,
            r.SubmittedAt,
            r.DecidedAt,
            r.DecidedAt is not null && r.DecidedBy is null && r.Status != LoanStatus.Rejected,
            r.PaidOutOn,
            r.CompletedOn,
            RequestNotes.EmploymentEndsOn(
                access,
                r.EmployeeId,
                r.Status == LoanStatus.Waiting,
                r.EndDate
            )
        );

    public static async Task<PagedResponse<Item>> PageAsync(
        AppDbContext db,
        Access access,
        IQueryable<Loan> scoped,
        Filters filters,
        PagedRequest paging,
        CancellationToken ct
    )
    {
        var page = await Query(db, scoped, filters, paging).ToPagedResponseAsync(paging, ct);
        return new PagedResponse<Item>(
            [.. page.Items.Select(r => ToItem(access, r))],
            page.Total,
            page.Page,
            page.PageSize
        );
    }
}
