using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Documents.EmployeeDocuments;

namespace Tenure.Api.Features.Documents;

internal sealed class WaitingSteps(AppDbContext db, DocumentVerification verification)
    : IWaitingSteps
{
    public async Task TakeOrphanedStepsAsync(CancellationToken ct)
    {
        var rows = await (
            from doc in db.Set<EmployeeDocument>()
            join type in db.Set<DocumentType>() on doc.DocumentTypeId equals type.Id
            where doc.Status == EmployeeDocumentStatus.Waiting
            orderby doc.CreatedAt, doc.Id
            select new { Document = doc, type.Name }
        ).ToListAsync(ct);
        foreach (var row in rows)
            await verification.TryAutoVerifyAsync(row.Document, row.Name, ct);
    }
}
