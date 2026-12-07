using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>A person named on an expense request.</summary>
public sealed record ExpensePerson(Guid Id, string Name);

/// <summary>The category of an item, for its mark and name.</summary>
public sealed record ExpenseItemCategory(Guid Id, string Name, string Icon, TagColor Color);

/// <summary>One custom field value of an item, with the field's current name and type.</summary>
public sealed record ExpenseFieldValueResponse(
    Guid FieldId,
    string Name,
    CustomFieldType FieldType,
    string Value
);

/// <summary>A receipt of an item; it downloads through the files endpoint (X-62).</summary>
public sealed record ExpenseReceiptResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Url
);

/// <summary>One item of a request (EXP-12).</summary>
public sealed record ExpenseItemResponse(
    Guid Id,
    ExpenseItemCategory Category,
    string Title,
    DateOnly SpentOn,
    decimal Amount,
    string BillNumber,
    string Details,
    IReadOnlyList<ExpenseFieldValueResponse> Values,
    IReadOnlyList<ExpenseReceiptResponse> Receipts
);

/// <summary>
/// One expense request with its items, the total computed when read (EXP-13), who decided and
/// paid it, who it waits for, and the actions the caller may take (EXP-14 to EXP-25,
/// 05-architecture.md API-25). <c>PaidOn</c> is the organization-local date of the paid instant
/// (EXP-23, X-06); a decision or payment with no person was taken automatically (X-47).
/// </summary>
public sealed record ExpenseRequestResponse(
    Guid Id,
    ExpensePerson Employee,
    string Title,
    ExpenseRequestStatus Status,
    decimal Total,
    IReadOnlyList<ExpenseItemResponse> Items,
    ExpensePerson? DecidedBy,
    DateTimeOffset? DecidedAt,
    string DecisionNote,
    ExpensePerson? PaidBy,
    DateTimeOffset? PaidAt,
    DateOnly? PaidOn,
    DateTimeOffset CreatedAt,
    DateOnly SubmittedOn,
    IReadOnlyList<ExpensePerson> WaitingFor,
    DateOnly? EmploymentEndsOn,
    ExpenseRequestResponse.Actions Can
)
{
    /// <summary>The caller's actions; receipts change with <see cref="Edit"/>.</summary>
    public sealed record Actions(
        bool Edit,
        bool Withdraw,
        bool Approve,
        bool Reject,
        bool MarkPaid
    );

    public static string FileUrl(Guid fileId) => $"/api/v1/files/{fileId}";

    public static async Task<ExpenseRequestResponse> LoadAsync(
        AppDbContext db,
        Access access,
        OrgClock clock,
        ExpenseRequest r,
        CancellationToken ct
    )
    {
        var deciders = await LoadDecidersAsync(access, r, ct);
        var people = await LoadPeopleAsync(db, r, deciders, ct);
        var items = await ItemsAsync(db, r.Id, ct);
        var actions = await LoadActionsAsync(access, r, ct);

        ExpensePerson Person(Guid id) =>
            new(id, people.TryGetValue(id, out var person) ? person.Name : "");

        return new ExpenseRequestResponse(
            r.Id,
            Person(r.EmployeeId),
            r.Title,
            r.Status,
            ExpensesRules.Total(items.Select(i => i.Amount)),
            items,
            r.DecidedBy is { } by ? Person(by) : null,
            r.DecidedAt,
            r.DecisionNote,
            r.PaidBy is { } paidBy ? Person(paidBy) : null,
            r.PaidAt,
            r.PaidAt is { } paidAt ? clock.ToLocalDate(paidAt) : null,
            r.CreatedAt,
            clock.ToLocalDate(r.CreatedAt),
            [.. deciders.Select(Person).OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)],
            RequestNotes.EmploymentEndsOn(
                access,
                r.EmployeeId,
                r.Status is ExpenseRequestStatus.Waiting or ExpenseRequestStatus.Approved,
                people.TryGetValue(r.EmployeeId, out var requester) ? requester.EndDate : null
            ),
            actions
        );
    }

    private static Task<IReadOnlyList<Guid>> LoadDecidersAsync(
        Access access,
        ExpenseRequest r,
        CancellationToken ct
    ) =>
        r.Status switch
        {
            ExpenseRequestStatus.Waiting => access.EligibleDecidersAsync(
                DecisionKind.ExpenseClaim,
                r.EmployeeId,
                ct
            ),
            ExpenseRequestStatus.Approved => access.EligibleDecidersAsync(
                DecisionKind.ExpensePayment,
                r.EmployeeId,
                ct
            ),
            _ => Task.FromResult<IReadOnlyList<Guid>>([]),
        };

    private static async Task<Dictionary<Guid, (string Name, DateOnly? EndDate)>> LoadPeopleAsync(
        AppDbContext db,
        ExpenseRequest r,
        IReadOnlyList<Guid> deciders,
        CancellationToken ct
    )
    {
        var ids = deciders.Append(r.EmployeeId).ToList();
        if (r.DecidedBy is { } decider)
        {
            ids.Add(decider);
        }

        if (r.PaidBy is { } payer)
        {
            ids.Add(payer);
        }

        var rows = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => ids.Contains(e.Id))
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.EndDate,
            })
            .ToListAsync(ct);
        return rows.ToDictionary(e => e.Id, e => (e.Name, e.EndDate));
    }

    private static async Task<Actions> LoadActionsAsync(
        Access access,
        ExpenseRequest r,
        CancellationToken ct
    )
    {
        var waiting = r.Status == ExpenseRequestStatus.Waiting;
        var mayDecide =
            waiting && await access.CanDecideAsync(DecisionKind.ExpenseClaim, r.EmployeeId, ct);
        var mayPay =
            r.Status == ExpenseRequestStatus.Approved
            && await access.CanDecideAsync(DecisionKind.ExpensePayment, r.EmployeeId, ct);
        var own = waiting && access.IsSelf(r.EmployeeId);
        return new Actions(own, own, mayDecide, mayDecide, mayPay);
    }

    private static async Task<List<ExpenseItemResponse>> ItemsAsync(
        AppDbContext db,
        Guid requestId,
        CancellationToken ct
    )
    {
        var items = await (
            from i in db.Set<ExpenseItem>().AsNoTracking()
            join c in db.Set<ExpenseCategory>() on i.ExpenseCategoryId equals c.Id
            where i.ExpenseRequestId == requestId
            orderby i.SpentOn, i.CreatedAt, i.Id
            select new
            {
                Item = i,
                Category = new ExpenseItemCategory(c.Id, c.Name, c.Icon, c.Color),
            }
        ).ToListAsync(ct);
        var itemIds = items.Select(i => i.Item.Id).ToList();
        var (values, receipts) = await LoadItemAttachmentsAsync(db, itemIds, ct);

        return
        [
            .. items.Select(row => new ExpenseItemResponse(
                row.Item.Id,
                row.Category,
                row.Item.Title,
                row.Item.SpentOn,
                row.Item.Amount,
                row.Item.BillNumber,
                row.Item.Details,
                [.. values[row.Item.Id]],
                [.. receipts[row.Item.Id]]
            )),
        ];
    }

    private static async Task<(
        ILookup<Guid, ExpenseFieldValueResponse> Values,
        ILookup<Guid, ExpenseReceiptResponse> Receipts
    )> LoadItemAttachmentsAsync(AppDbContext db, List<Guid> itemIds, CancellationToken ct)
    {
        var values = (
            await (
                from v in db.Set<ExpenseItemFieldValue>().AsNoTracking()
                join f in db.Set<ExpenseCategoryField>() on v.ExpenseCategoryFieldId equals f.Id
                where itemIds.Contains(v.ExpenseItemId)
                orderby f.Position, f.Id
                select new
                {
                    v.ExpenseItemId,
                    Value = new ExpenseFieldValueResponse(f.Id, f.Name, f.FieldType, v.Value),
                }
            ).ToListAsync(ct)
        ).ToLookup(v => v.ExpenseItemId, v => v.Value);
        var receipts = (
            await db.Set<StoredFile>()
                .AsNoTracking()
                .Where(f =>
                    f.OwnerKind == FileOwnerKind.ExpenseItemAttachment
                    && itemIds.Contains(f.OwnerId)
                )
                .OrderBy(f => f.CreatedAt)
                .ThenBy(f => f.Id)
                .ToListAsync(ct)
        ).ToLookup(
            f => f.OwnerId,
            f => new ExpenseReceiptResponse(
                f.Id,
                f.FileName,
                f.ContentType,
                f.SizeBytes,
                FileUrl(f.Id)
            )
        );
        return (values, receipts);
    }
}
