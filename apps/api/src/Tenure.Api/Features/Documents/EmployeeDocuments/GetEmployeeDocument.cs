using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Documents.EmployeeDocuments;

public static class GetEmployeeDocument
{
    /// <summary>A field value with its field's type, so a Date shows as a date (UI-46).</summary>
    public sealed record Field(Guid Id, string Name, CustomFieldType FieldType, string Value);

    public sealed record FileInfo(Guid Id, string Name, string Url);

    public sealed record Response(
        Guid Id,
        Guid EmployeeId,
        string EmployeeName,
        Guid DocumentTypeId,
        string TypeName,
        EmployeeDocumentStatus Status,
        DateOnly? ExpiresOn,
        DocumentsRules.ExpiryState Expiry,
        DateTimeOffset CreatedAt,
        DateTimeOffset? DecidedAt,
        string? DecidedBy,
        string? RejectionReason,
        IReadOnlyList<Field> Fields,
        FileInfo? File,
        bool CanDecide,
        bool CanDelete
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetEmployeeDocument))
            .ProducesProblem(403)
            .ProducesProblem(404)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var doc = await db.RequireAsync<EmployeeDocument>(id, ct);
        var self = access.IsSelf(doc.EmployeeId);
        if (!self && !access.IsAdmin)
            throw new DomainException(CommonErrors.Forbidden);
        var employee = await db.RequireAsync<Employee>(doc.EmployeeId, ct);
        var type = await db.RequireAsync<DocumentType>(doc.DocumentTypeId, ct);
        var decider = await db.Set<Employee>()
            .Where(p => p.Id == doc.DecidedBy)
            .Select(p => p.Name)
            .SingleOrDefaultAsync(ct);
        var fields = await (
            from v in db.Set<EmployeeDocumentFieldValue>()
            join f in db.Set<DocumentTypeField>() on v.DocumentTypeFieldId equals f.Id
            where v.EmployeeDocumentId == id
            orderby f.Position
            select new Field(f.Id, f.Name, f.FieldType, v.Value)
        ).ToListAsync(ct);
        var file = await db.Set<StoredFile>()
            .Where(f => f.OwnerKind == FileOwnerKind.EmployeeDocumentFile && f.OwnerId == id)
            .Select(f => new FileInfo(f.Id, f.FileName, $"/api/v1/files/{f.Id}"))
            .SingleOrDefaultAsync(ct);
        var decide =
            doc.Status == EmployeeDocumentStatus.Waiting
            && await access.CanDecideAsync(DecisionKind.Document, doc.EmployeeId, ct);
        return TypedResults.Ok(
            new Response(
                id,
                employee.Id,
                employee.Name,
                type.Id,
                type.Name,
                doc.Status,
                doc.ExpiresOn,
                DocumentsRules.GetExpiryState(doc.ExpiresOn, clock.Today),
                doc.CreatedAt,
                doc.DecidedAt,
                decider,
                doc.RejectionReason,
                fields,
                file,
                decide,
                DocumentsRules.CanDelete(doc.Status, access.IsAdmin, self)
            )
        );
    }
}
