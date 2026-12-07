using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.RecordComments;

/// <summary>
/// <c>POST /api/v1/record-comments</c>: an Admin writes a record comment on a person or a company
/// (PPL-70, PPL-71, ORG-15). Mentions are Admins only and notify them.
/// </summary>
public static class CreateRecordComment
{
    public sealed record Request
    {
        public Guid? EmployeeId { get; init; }

        public Guid? CompanyId { get; init; }

        [Required, StringLength(Comment.BodyMaxLength, MinimumLength = 1)]
        public required string Body
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateRecordComment))
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<RecordCommentResponse>> Handle(
        Request request,
        AppDbContext db,
        CurrentUser user,
        RecordCommentWriter writer,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await RecordOwner.EnsureAsync(db, request.EmployeeId, request.CompanyId, ct);
        var comment = request.EmployeeId is { } person
            ? Comment.OnEmployee(person, user.EmployeeId, request.Body)
            : Comment.OnCompany(request.CompanyId!.Value, user.EmployeeId, request.Body);
        db.Add(comment);
        await writer.SyncMentionsAsync(comment, ct);

        // The event names the comment only; its text stays out of the audit trail (PPL-70).
        activity.Record(ActivityAction.Created, comment);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/record-comments/{comment.Id}",
            await writer.ReadAsync(comment.Id, user.EmployeeId, ct)
        );
    }
}
