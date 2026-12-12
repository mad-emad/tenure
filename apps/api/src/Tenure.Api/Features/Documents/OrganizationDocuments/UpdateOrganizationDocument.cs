using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.OrganizationDocuments;

public static class UpdateOrganizationDocument
{
    public sealed record Request
    {
        public required Guid DocumentFolderId { get; init; }

        [Required, StringLength(OrganizationDocument.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(OrganizationDocument.DescriptionMaxLength)]
        public string? Description
        {
            get;
            init => field = TextInput.Clean(value);
        }
        public DateOnly? ExpiresOn { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateOrganizationDocument))
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<CreateOrganizationDocument.Response>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var doc = await db.RequireAsync<OrganizationDocument>(id, ct);
        var folder = await db.RequireReferenceAsync<DocumentFolder>(
            request.DocumentFolderId,
            "documentFolderId",
            ct
        );
        doc.Change(folder, request.Name, request.Description ?? "", request.ExpiresOn);
        activity.Record(ActivityAction.Updated, doc);
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new CreateOrganizationDocument.Response(doc.Id));
    }
}
