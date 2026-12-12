using System.ComponentModel.DataAnnotations;
using System.Globalization;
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
        var description = request.Description ?? "";
        // The audit event lists each changed field with its old and new value (X-45, ACT-01).
        List<FieldChange> changes = [];
        Compare(changes, "documentFolderId", doc.DocumentFolderId.ToString(), folder.Id.ToString());
        Compare(changes, "name", doc.Name, request.Name);
        Compare(changes, "description", doc.Description, description);
        Compare(changes, "expiresOn", Format(doc.ExpiresOn), Format(request.ExpiresOn));
        if (changes.Count > 0)
        {
            doc.Change(folder, request.Name, description, request.ExpiresOn);
            activity.Record(ActivityAction.Updated, doc, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(new CreateOrganizationDocument.Response(doc.Id));
    }

    private static string? Format(DateOnly? date) =>
        date?.ToString("O", CultureInfo.InvariantCulture);

    private static void Compare(List<FieldChange> changes, string field, string? from, string? to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }
}
