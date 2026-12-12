using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Documents.DocumentTypes;

public static class GetDocumentType
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetDocumentType))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<DocumentTypeResponse>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var type = await DocumentTypeResponse.LoadAsync(db, id, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        return TypedResults.Ok(type);
    }
}
