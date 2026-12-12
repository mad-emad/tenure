using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentFolders;

public static class CreateDocumentFolder
{
    public sealed record Request
    {
        [Required]
        public required DocumentFolderKind? Kind { get; init; }

        [Required, StringLength(DocumentFolder.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(DocumentFolder.DescriptionMaxLength)]
        public string? Description
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateDocumentFolder))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<DocumentFolderResponse>> Handle(
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var kind = request.Kind!.Value;
        if (
            await db.Set<DocumentFolder>()
                .AnyAsync(f => f.Kind == kind && f.Name == request.Name, ct)
        )
        {
            throw DomainException.Taken("name");
        }

        var folder = new DocumentFolder(kind, request.Name, request.Description ?? "");
        db.Add(folder);
        activity.Record(ActivityAction.Created, folder);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/document-folders/{folder.Id}",
            new DocumentFolderResponse(folder.Id, folder.Kind, folder.Name, folder.Description, 0)
        );
    }
}
