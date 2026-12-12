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

public static class UpdateDocumentFolder
{
    public sealed record Request
    {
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
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateDocumentFolder))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<DocumentFolderResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var folder = await db.RequireAsync<DocumentFolder>(id, ct);
        if (
            await db.Set<DocumentFolder>()
                .AnyAsync(f => f.Id != id && f.Kind == folder.Kind && f.Name == request.Name, ct)
        )
        {
            throw DomainException.Taken("name");
        }

        var description = request.Description ?? "";
        List<FieldChange> changes = [];
        if (!string.Equals(folder.Name, request.Name, StringComparison.Ordinal))
        {
            changes.Add(new("name", folder.Name, request.Name));
        }

        if (!string.Equals(folder.Description, description, StringComparison.Ordinal))
        {
            changes.Add(new("description", folder.Description, description));
        }

        if (changes.Count > 0)
        {
            folder.Change(request.Name, description);
            activity.Record(ActivityAction.Updated, folder, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        var count =
            folder.Kind == DocumentFolderKind.Employee
                ? await db.Set<DocumentType>().CountAsync(t => t.DocumentFolderId == folder.Id, ct)
                : await db.Set<OrganizationDocument>()
                    .CountAsync(d => d.DocumentFolderId == folder.Id, ct);

        return TypedResults.Ok(
            new DocumentFolderResponse(
                folder.Id,
                folder.Kind,
                folder.Name,
                folder.Description,
                count
            )
        );
    }
}
