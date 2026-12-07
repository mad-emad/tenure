using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.RecordComments;

/// <summary>
/// <c>PUT /api/v1/record-comments/{id}</c>: the author edits their own record comment; the edit
/// time is shown (PPL-72). Anyone else is refused with 403.
/// </summary>
public static class UpdateRecordComment
{
    public sealed record Request
    {
        [Required, StringLength(Comment.BodyMaxLength, MinimumLength = 1)]
        public required string Body
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateRecordComment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<RecordCommentResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        CurrentUser user,
        RecordCommentWriter writer,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var comment = await db.RequireAsync<Comment>(id, ct);
        if (comment.AuthorId != user.EmployeeId)
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        if (!string.Equals(comment.Body, request.Body, StringComparison.Ordinal))
        {
            comment.Edit(request.Body);
            await writer.SyncMentionsAsync(comment, ct);
            activity.Record(ActivityAction.Updated, comment);
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(await writer.ReadAsync(comment.Id, user.EmployeeId, ct));
    }
}
