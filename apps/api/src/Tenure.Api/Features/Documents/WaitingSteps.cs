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
        var waiting = await db.Set<EmployeeDocument>()
            .Where(doc => doc.Status == EmployeeDocumentStatus.Waiting)
            .OrderBy(doc => doc.CreatedAt)
            .ThenBy(doc => doc.Id)
            .ToListAsync(ct);
        foreach (var document in waiting)
            await verification.TryAutoVerifyAsync(document, ct);
    }
}
