using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.OrganizationDocuments;

public static class AddOrganizationDocumentFile
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/files", Handle)
            .WithName(nameof(AddOrganizationDocumentFile))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<ListOrganizationDocuments.FileInfo>> Handle(
        Guid id,
        IFormFile? file,
        [FromForm, StringLength(DocumentsRules.SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        RowLocks locks,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<OrganizationDocument>(id, ct);
        var doc = await db.RequireAsync<OrganizationDocument>(id, ct);
        if (
            await db.Set<StoredFile>()
                .CountAsync(
                    f => f.OwnerKind == FileOwnerKind.OrganizationDocumentFile && f.OwnerId == id,
                    ct
                ) >= DocumentsRules.MaxOrganizationDocumentFiles
        )
        {
            throw new InvalidRequestException(
                "file",
                $"A document may contain at most {DocumentsRules.MaxOrganizationDocumentFiles} files."
            );
        }

        var stored = await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.OrganizationDocumentFile,
            id,
            FilePurpose.Document,
            "file",
            ct
        );
        db.Entry(doc).Property(d => d.Name).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            doc,
            new ActivityDetails([new FieldChange("attachmentAdded", null, stored.FileName)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        var url = $"/api/v1/files/{stored.Id}";
        return TypedResults.Created(
            url,
            new ListOrganizationDocuments.FileInfo(stored.Id, stored.FileName, url)
        );
    }
}
