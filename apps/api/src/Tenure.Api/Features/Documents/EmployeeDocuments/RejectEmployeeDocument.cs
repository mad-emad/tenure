using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.EmployeeDocuments;

public static class RejectEmployeeDocument
{
    public sealed record Request
    {
        [Required, StringLength(EmployeeDocument.RejectionReasonMaxLength)]
        public required string Reason
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/reject", Handle)
            .WithName(nameof(RejectEmployeeDocument))
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<GetEmployeeDocument.Response>> Handle(
        Guid id,
        Request request,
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
        doc.Reject(user.EmployeeId, clock.Now, request.Reason);
        var type = await db.RequireAsync<DocumentType>(doc.DocumentTypeId, ct);
        activity.Record(ActivityAction.Rejected, doc, request.Reason);
        verification.NotifyDecision(doc, type.Name);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetEmployeeDocument.Handle(id, db, access, clock, ct);
    }
}
