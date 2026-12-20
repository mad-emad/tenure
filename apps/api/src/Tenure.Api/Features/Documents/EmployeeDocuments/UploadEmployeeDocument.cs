using System.ComponentModel.DataAnnotations;
using System.Text.Json;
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
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Documents.EmployeeDocuments;

public static class UploadEmployeeDocument
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(UploadEmployeeDocument))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<GetEmployeeDocument.Response>> Handle(
        [FromForm] Guid documentTypeId,
        [FromForm] Guid? employeeId,
        [FromForm] DateOnly? expiresOn,
        [FromForm, StringLength(DocumentsRules.FieldValuesJsonMaxLength)] string? fieldValues,
        [FromForm, StringLength(DocumentsRules.SampleKeyMaxLength)] string? sampleKey,
        IFormFile? file,
        AppDbContext db,
        Access access,
        CurrentUser user,
        RowLocks locks,
        OrgClock clock,
        FileUploads uploads,
        DocumentVerification verification,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var owner = employeeId ?? user.EmployeeId;
        if (!access.IsSelf(owner) && !access.IsAdmin)
            throw new DomainException(CommonErrors.Forbidden);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Employee>(owner, ct);
        var employee = await db.RequireReferenceAsync<Employee>(owner, "employeeId", ct);
        if (employee.HasEnded(clock.Today))
            throw DomainException.StateChanged("ended");
        await locks.LockAsync<DocumentType>(documentTypeId, ct);
        var type = await db.RequireReferenceAsync<DocumentType>(
            documentTypeId,
            "documentTypeId",
            ct
        );
        if (
            await db.Set<EmployeeDocument>()
                .AnyAsync(
                    d =>
                        d.DocumentTypeId == documentTypeId
                        && d.EmployeeId == owner
                        && d.Status == EmployeeDocumentStatus.Waiting,
                    ct
                )
        )
            throw new DomainException(CommonErrors.Conflict, DocumentsRules.AlreadyWaitingMessage);
        var problem = DocumentsRules.ValidateExpiryInput(type.HasExpiry, expiresOn, clock.Today);
        if (problem is not null)
            throw new InvalidRequestException("expiresOn", problem);
        var doc = new EmployeeDocument(owner, type.Id, expiresOn);
        db.Add(doc);
        await AddFieldsAsync(db, doc, fieldValues, ct);
        if (type.RequiresFile || file is not null || !string.IsNullOrWhiteSpace(sampleKey))
            await uploads.AttachAsync(
                file,
                TextInput.Clean(sampleKey),
                FileOwnerKind.EmployeeDocumentFile,
                doc.Id,
                FilePurpose.Document,
                "file",
                ct
            );
        activity.Record(ActivityAction.Created, doc);
        await verification.SubmittedAsync(doc, type, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        var result = await GetEmployeeDocument.Handle(doc.Id, db, access, clock, ct);
        return TypedResults.Created($"/api/v1/employee-documents/{doc.Id}", result.Value!);
    }

    private static async Task AddFieldsAsync(
        AppDbContext db,
        EmployeeDocument doc,
        string? json,
        CancellationToken ct
    )
    {
        var definitions = await db.Set<DocumentTypeField>()
            .Where(f => f.DocumentTypeId == doc.DocumentTypeId)
            .OrderBy(f => f.Position)
            .Select(f => new DocumentsRules.FieldDefinition(
                f.Id,
                f.Name,
                f.FieldType,
                f.IsMandatory
            ))
            .ToListAsync(ct);
        List<DocumentsRules.FieldInput?>? inputs;
        try
        {
            inputs = JsonSerializer.Deserialize<List<DocumentsRules.FieldInput?>>(
                string.IsNullOrWhiteSpace(json) ? "[]" : json,
                JsonSerializerOptions.Web
            );
        }
        catch (JsonException)
        {
            throw new InvalidRequestException("fieldValues", "Send a list of document fields.");
        }
        if (inputs is null || inputs.Count > DocumentsRules.MaxFields || inputs.Contains(null))
            throw new InvalidRequestException(
                "fieldValues",
                $"Send a list of up to {DocumentsRules.MaxFields} document fields."
            );
        var (values, problems) = DocumentsRules.CheckFieldValues(
            definitions,
            inputs.OfType<DocumentsRules.FieldInput>().ToList()
        );
        if (problems.Count > 0)
        {
            // Name the value's own input (X-71), as the form's fieldValues.{i}.{member} path.
            var first = problems[0];
            throw new InvalidRequestException(
                first.Index < 0 ? "fieldValues" : $"fieldValues[{first.Index}].{first.Member}",
                first.Message
            );
        }
        foreach (var (fieldId, value) in values)
            db.Add(new EmployeeDocumentFieldValue(doc.Id, fieldId, value));
    }
}
