using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.RecordComments;

/// <summary>
/// <c>DELETE /api/v1/record-comments/{id}</c>: the author or any Admin deletes a record comment
/// (PPL-72). Record comments are Admin-only, so every caller allowed here may delete.
/// </summary>
public static class DeleteRecordComment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteRecordComment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var comment = await db.RequireAsync<Comment>(id, ct);
        db.RemoveRange(
            await db.Set<CommentMention>().Where(m => m.CommentId == id).ToListAsync(ct)
        );
        db.Remove(comment);
        activity.Record(ActivityAction.Deleted, comment);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
