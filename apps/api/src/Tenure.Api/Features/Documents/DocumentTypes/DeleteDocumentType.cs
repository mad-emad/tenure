using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentTypes;

public static class DeleteDocumentType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteDocumentType))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var type = await db.RequireAsync<DocumentType>(id, ct);
        var documents = await db.Set<EmployeeDocument>()
            .CountAsync(d => d.DocumentTypeId == id, ct);
        if (documents > 0)
        {
            throw DomainException.InUse(EntityReferences.Of((nameof(EmployeeDocument), documents)));
        }

        db.Remove(type);
        activity.Record(ActivityAction.Deleted, type);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
