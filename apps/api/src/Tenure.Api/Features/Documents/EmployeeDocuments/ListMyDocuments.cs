using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Documents.EmployeeDocuments;

public static class ListMyDocuments
{
    public sealed record History(
        Guid Id,
        EmployeeDocumentStatus Status,
        DateOnly? ExpiresOn,
        string? RejectionReason,
        DateTimeOffset CreatedAt
    );

    public sealed record Item(
        Guid DocumentTypeId,
        string TypeName,
        string FolderName,
        bool Mandatory,
        bool Required,
        DocumentsRules.TypeComplianceState State,
        DocumentsRules.ExpiryState Expiry,
        bool CanUpload,
        IReadOnlyList<History> History
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListMyDocuments))
            .ProducesProblem(403)
            .ProducesProblem(404)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<List<Item>>> Handle(
        Guid? employeeId,
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var owner = employeeId ?? user.EmployeeId;
        if (!access.IsSelf(owner) && !access.IsAdmin)
            throw new DomainException(CommonErrors.Forbidden);
        var employee = await db.RequireAsync<Employee>(owner, ct);
        var today = clock.Today;
        var active = !employee.HasEnded(today);
        var types = await (
            from type in db.Set<DocumentType>().AsNoTracking()
            join folder in db.Set<DocumentFolder>() on type.DocumentFolderId equals folder.Id
            orderby type.Name
            select new { Type = type, FolderName = folder.Name }
        ).ToListAsync(ct);
        var all = await db.Set<EmployeeDocument>()
            .AsNoTracking()
            .Where(d => d.EmployeeId == owner)
            .OrderByDescending(d => d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .ToListAsync(ct);
        var byType = all.ToLookup(d => d.DocumentTypeId);
        var items = types
            .Select(row =>
            {
                var type = row.Type;
                var docs = byType[type.Id].ToList();
                var current = docs.FirstOrDefault();
                var state = DocumentsRules.EvaluateTypeState(
                    current?.Status,
                    current?.ExpiresOn,
                    today
                );
                var required =
                    active
                    && type.IsMandatory
                    && state.State == DocumentsRules.TypeComplianceState.Missing;
                return new Item(
                    type.Id,
                    type.Name,
                    row.FolderName,
                    type.IsMandatory,
                    required,
                    state.State,
                    state.Expiry,
                    active && !docs.Any(d => d.Status == EmployeeDocumentStatus.Waiting),
                    docs.Select(d => new History(
                            d.Id,
                            d.Status,
                            d.ExpiresOn,
                            d.RejectionReason,
                            d.CreatedAt
                        ))
                        .ToList()
                );
            })
            .OrderByDescending(item => item.Required)
            .ToList();
        return TypedResults.Ok(items);
    }
}
