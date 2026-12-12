using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.Praise.Domain;

namespace Tenure.Api.Features.Praise;

/// <summary>
/// <c>POST /api/v1/praise</c>: give praise to another active colleague (PRS-01, PRS-02, PRS-05, PRS-06).
/// </summary>
public static class GivePraise
{
    public sealed record Request
    {
        [Required]
        public required Guid? RecipientId { get; init; }

        [Required]
        public required PraiseBadge? Badge { get; init; }

        [Required, StringLength(Domain.Praise.MessageMaxLength)]
        public required string Message
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(GivePraise))
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Created<PraiseItem>> Handle(
        Request request,
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        INotifier notifier,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var recipient = await db.RequireReferenceAsync<Employee>(
            request.RecipientId!.Value,
            "recipientId",
            ct
        );

        if (PraiseRules.IsSelf(user.EmployeeId, recipient.Id))
        {
            throw new InvalidRequestException("recipientId", "You cannot praise yourself.");
        }

        if (recipient.HasEnded(clock.Today))
        {
            throw new InvalidRequestException(
                "recipientId",
                "You cannot praise an employee whose employment has ended."
            );
        }

        var praise = new Domain.Praise(
            user.EmployeeId,
            recipient.Id,
            request.Badge!.Value,
            request.Message
        );
        db.Add(praise);

        notifier.Notify(
            recipient.Id,
            NotificationKind.PraiseReceived,
            new NotificationTarget(
                nameof(Domain.Praise),
                praise.Id,
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["badge"] = praise.Badge.ToString(),
                }
            )
        );
        activity.Record(
            ActivityAction.Created,
            praise,
            $"{praise.Badge}: {recipient.Name}",
            PraiseRules.ActivityLabel(praise.Badge, recipient.Name)
        );
        await db.SaveChangesAsync(ct);

        var response = await PraiseItem.LoadOneAsync(db, access, user, praise, ct);
        return TypedResults.Created($"/api/v1/praise/{praise.Id}", response);
    }
}
