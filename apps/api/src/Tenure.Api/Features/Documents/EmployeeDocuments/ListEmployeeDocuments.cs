using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Documents.EmployeeDocuments;

public static class ListEmployeeDocuments
{
    public enum Tab
    {
        Waiting,
        Verified,
        Rejected,
        Expiring,
        Expired,
        Required,
    }

    public sealed record Filter(
        Tab? Tab,
        Guid? DocumentFolderId,
        Guid? DocumentTypeId,
        Guid? CompanyId,
        Guid? DepartmentId
    );

    public sealed record Item
    {
        public required Guid Id { get; init; }
        public Guid? DocumentId { get; init; }
        public required Guid EmployeeId { get; init; }
        public required string EmployeeName { get; init; }
        public required string EmployeeNumber { get; init; }
        public required Guid DocumentTypeId { get; init; }
        public required string TypeName { get; init; }
        public EmployeeDocumentStatus? Status { get; init; }
        public DateOnly? ExpiresOn { get; init; }
        public DateTimeOffset? CreatedAt { get; init; }
    }

    // A Required row is a missing document, so it has no expiry and no upload instant to sort by.
    private static SortKeys<Item> Sorts(Tab tab)
    {
        var keys = new SortKeys<Item>(
            tab switch
            {
                Tab.Required => "employeeName",
                Tab.Expired or Tab.Expiring => "expiresOn",
                _ => "-createdAt",
            }
        )
        {
            ["employeeName"] = r => r.EmployeeName,
            ["typeName"] = r => r.TypeName,
        };
        if (tab != Tab.Required)
        {
            keys["expiresOn"] = r => r.ExpiresOn;
            keys["createdAt"] = r => r.CreatedAt;
        }

        return keys;
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListEmployeeDocuments))
            .WithDescription(
                "`q` searches employee name and number. `sort` accepts `employeeName`, `typeName`, `expiresOn` or `createdAt`, and on the Required tab only the first two."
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
        var tab = filter.Tab ?? Tab.Waiting;
        var today = clock.Today;
        var people = db.Set<Employee>()
            .AsNoTracking()
            .WhereSearch(paging.Q, p => p.Name, p => p.EmployeeNumber);
        if (filter.CompanyId is { } company)
            people = people.Where(p => p.CompanyId == company);
        if (filter.DepartmentId is { } department)
            people = people.Where(p => p.DepartmentId == department);
        var types = db.Set<DocumentType>().AsNoTracking();
        if (filter.DocumentFolderId is { } folder)
            types = types.Where(t => t.DocumentFolderId == folder);
        if (filter.DocumentTypeId is { } type)
            types = types.Where(t => t.Id == type);
        if (tab is Tab.Required or Tab.Expiring or Tab.Expired)
            people = people.Where(p => p.EndDate == null || p.EndDate >= today);
        var docs = db.Set<EmployeeDocument>().AsNoTracking();
        var items =
            tab == Tab.Required
                ? Outstanding(people, types, docs, today)
                : History(people, types, docs, today, tab);
        var page = await items
            .SortBy(paging.Sort, Sorts(tab))
            .ThenBy(item => item.DocumentTypeId)
            .ToPagedResponseAsync(paging, ct);
        return TypedResults.Ok(page);
    }

    private static IQueryable<Item> History(
        IQueryable<Employee> people,
        IQueryable<DocumentType> types,
        IQueryable<EmployeeDocument> docs,
        DateOnly today,
        Tab tab
    )
    {
        var end = today.AddDays(DocumentsRules.ExpiringWindowDays);
        var rows = tab switch
        {
            Tab.Verified => docs.Where(d => d.Status == EmployeeDocumentStatus.Verified),
            Tab.Rejected => docs.Where(d => d.Status == EmployeeDocumentStatus.Rejected),
            Tab.Expired or Tab.Expiring => docs.Where(d =>
                d.Status != EmployeeDocumentStatus.Rejected
                && (
                    tab == Tab.Expired
                        ? d.ExpiresOn < today
                        : d.ExpiresOn >= today && d.ExpiresOn <= end
                )
                && d.Id
                    == docs.Where(other =>
                            other.EmployeeId == d.EmployeeId
                            && other.DocumentTypeId == d.DocumentTypeId
                        )
                        .OrderByDescending(other => other.CreatedAt)
                        .ThenByDescending(other => other.Id)
                        .Select(other => other.Id)
                        .First()
            ),
            _ => docs.Where(d => d.Status == EmployeeDocumentStatus.Waiting),
        };
        return from d in rows
            join p in people on d.EmployeeId equals p.Id
            join t in types on d.DocumentTypeId equals t.Id
            select new Item
            {
                Id = d.Id,
                DocumentId = d.Id,
                EmployeeId = p.Id,
                EmployeeName = p.Name,
                EmployeeNumber = p.EmployeeNumber,
                DocumentTypeId = t.Id,
                TypeName = t.Name,
                Status = d.Status,
                ExpiresOn = d.ExpiresOn,
                CreatedAt = d.CreatedAt,
            };
    }

    private static IQueryable<Item> Outstanding(
        IQueryable<Employee> people,
        IQueryable<DocumentType> types,
        IQueryable<EmployeeDocument> docs,
        DateOnly today
    ) =>
        from p in people
        from t in types
        where
            t.IsMandatory
            && !docs.Where(d => d.EmployeeId == p.Id && d.DocumentTypeId == t.Id)
                .OrderByDescending(d => d.CreatedAt)
                .ThenByDescending(d => d.Id)
                .Take(1)
                .Any(d =>
                    d.Status != EmployeeDocumentStatus.Rejected
                    && (d.ExpiresOn == null || d.ExpiresOn >= today)
                )
        select new Item
        {
            Id = p.Id,
            EmployeeId = p.Id,
            EmployeeName = p.Name,
            EmployeeNumber = p.EmployeeNumber,
            DocumentTypeId = t.Id,
            TypeName = t.Name,
        };
}
