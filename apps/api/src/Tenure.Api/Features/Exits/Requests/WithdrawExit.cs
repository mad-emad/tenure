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
/// <c>POST /api/v1/exits/{id}/withdraw</c>: the filer withdraws a Waiting exit request, deleting
/// it and its attachments and writing <c>exit-request.withdrawn</c> (EXIT-05, EXIT-14, X-41, X-63).
/// </summary>
public static class WithdrawExit
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/withdraw", Handle)
            .WithName(nameof(WithdrawExit))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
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
        var files = await db.Set<StoredFile>()
            .Where(f => f.OwnerKind == FileOwnerKind.ExitRequestAttachment && f.OwnerId == exit.Id)
            .ToListAsync(ct);
        foreach (var file in files)
        {
            uploads.Delete(file);
        }

        db.Remove(exit);
        activity.Record(ActivityAction.Withdrawn, exit);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await uploads.RemoveReleasedBytesAsync(ct);

        return TypedResults.NoContent();
    }
}
