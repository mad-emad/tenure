using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Exits.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>
/// <c>DELETE /api/v1/exits/{id}/attachments/{attachmentId}</c>: the filer removes a file while
/// the exit request is Waiting; sample bytes stay untouched (EXIT-05, X-64).
/// </summary>
public static class DeleteExitAttachment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/attachments/{attachmentId:guid}", Handle)
            .WithName(nameof(DeleteExitAttachment))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        Guid attachmentId,
        AppDbContext db,
        RowLocks locks,
        Access access,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<ExitRequest>(id, ct);
        var exit = await db.RequireAsync<ExitRequest>(id, ct);

        if (!access.IsSelf(exit.FiledById))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        exit.EnsureWaiting();
        var stored = await db.Set<StoredFile>()
            .SingleOrDefaultAsync(
                f =>
                    f.Id == attachmentId
                    && f.OwnerKind == FileOwnerKind.ExitRequestAttachment
                    && f.OwnerId == exit.Id,
                ct
            )
            ?? throw new DomainException(CommonErrors.NotFound);

        uploads.Delete(stored);
        // The request row is written, so a concurrent decision fails this save (X-43).
        db.Entry(exit).Property(e => e.Reason).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            exit,
            new ActivityDetails([new FieldChange("attachmentRemoved", stored.FileName, null)])
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);

        return TypedResults.NoContent();
    }
}
