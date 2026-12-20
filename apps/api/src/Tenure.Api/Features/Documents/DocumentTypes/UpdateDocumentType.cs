using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentTypes;

/// <summary>
/// <c>PUT /api/v1/document-types/{id}</c>: updates a document type and its custom field list
/// atomically under a parent row lock with staged name swaps (DOC-02 to DOC-05, X-72).
/// </summary>
public static class UpdateDocumentType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateDocumentType))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<DocumentTypeResponse>> Handle(
        Guid id,
        DocumentTypeRequest request,
        AppDbContext db,
        RowLocks locks,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        request.Validate();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<DocumentType>(id, ct);

        var type = await db.RequireAsync<DocumentType>(id, ct);
        var folder = await db.RequireReferenceAsync<DocumentFolder>(
            request.DocumentFolderId,
            "documentFolderId",
            ct
        );
        if (await db.Set<DocumentType>().AnyAsync(t => t.Id != id && t.Name == request.Name, ct))
        {
            throw DomainException.Taken("name");
        }

        var changes = await request.ApplyAsync(db, type, folder, isNew: false, ct);
        if (changes.Count > 0)
        {
            activity.Record(ActivityAction.Updated, type, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);

        var response = await DocumentTypeResponse.LoadAsync(db, type.Id, ct);
        return TypedResults.Ok(response!);
    }
}
