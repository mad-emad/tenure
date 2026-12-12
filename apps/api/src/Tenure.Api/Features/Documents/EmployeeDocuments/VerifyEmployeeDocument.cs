using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.EmployeeDocuments;

public static class VerifyEmployeeDocument
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/verify", Handle)
            .WithName(nameof(VerifyEmployeeDocument))
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<GetEmployeeDocument.Response>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        RowLocks locks,
        DocumentVerification verification,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<EmployeeDocument>(id, ct);
        var doc = await db.RequireAsync<EmployeeDocument>(id, ct);
        await access.EnsureMayDecideAsync(DecisionKind.Document, doc.EmployeeId, ct);
        doc.Verify(user.EmployeeId, clock.Now);
        var type = await db.RequireAsync<DocumentType>(doc.DocumentTypeId, ct);
        activity.Record(ActivityAction.Verified, doc);
        verification.NotifyDecision(doc, type.Name);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetEmployeeDocument.Handle(id, db, access, clock, ct);
    }
}
