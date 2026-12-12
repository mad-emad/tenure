using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentTypes;

public static class CreateDocumentType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateDocumentType))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<DocumentTypeResponse>> Handle(
        DocumentTypeRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        request.Validate();
        var folder = await db.RequireReferenceAsync<DocumentFolder>(
            request.DocumentFolderId,
            "documentFolderId",
            ct
        );
        if (await db.Set<DocumentType>().AnyAsync(t => t.Name == request.Name, ct))
        {
            throw DomainException.Taken("name");
        }

        var type = new DocumentType(folder.Id, request.Name, request.Description ?? "");
        db.Add(type);
        await request.ApplyAsync(db, type, folder, isNew: true, ct);
        activity.Record(ActivityAction.Created, type);
        await db.SaveChangesAsync(ct);

        var response = await DocumentTypeResponse.LoadAsync(db, type.Id, ct);
        return TypedResults.Created($"/api/v1/document-types/{type.Id}", response!);
    }
}
