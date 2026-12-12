using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.OrganizationDocuments;

public static class CreateOrganizationDocument
{
    public sealed record Response(Guid Id);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateOrganizationDocument))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(422)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<Response>> Handle(
        [FromForm] Guid documentFolderId,
        [FromForm, StringLength(OrganizationDocument.NameMaxLength)] string name,
        [FromForm, StringLength(OrganizationDocument.DescriptionMaxLength)] string? description,
        [FromForm] DateOnly? expiresOn,
        IFormFile? file,
        [FromForm, StringLength(DocumentsRules.SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var folder = await db.RequireReferenceAsync<DocumentFolder>(
            documentFolderId,
            "documentFolderId",
            ct
        );
        var cleaned = TextInput.Clean(name);
        if (string.IsNullOrWhiteSpace(cleaned))
            throw new InvalidRequestException("name", "Enter a document name.");
        if (folder.Kind != DocumentFolderKind.Organization)
            throw new InvalidRequestException(
                "documentFolderId",
                "Choose an organization document folder."
            );
        var doc = new OrganizationDocument(
            documentFolderId,
            cleaned,
            TextInput.Clean(description) ?? "",
            expiresOn
        );
        db.Add(doc);
        await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.OrganizationDocumentFile,
            doc.Id,
            FilePurpose.Document,
            "file",
            ct
        );
        activity.Record(ActivityAction.Created, doc);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created(
            $"/api/v1/organization-documents/{doc.Id}",
            new Response(doc.Id)
        );
    }
}
