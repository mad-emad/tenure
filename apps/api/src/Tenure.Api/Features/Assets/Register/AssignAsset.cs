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
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>POST /api/v1/assets/{id}/assign</c>: assigns an Available asset to an Invited or Active
/// employee, records history and notifies the new holder (02-rules/assets.md AST-21, AST-27).
/// </summary>
public static class AssignAsset
{
    public sealed record Request
    {
        [Required]
        public required Guid HolderId { get; init; }

        [StringLength(AssetHistoryEntry.NoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/assign", Handle)
            .WithName(nameof(AssignAsset))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AssetResponse>> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        OrgClock clock,
        CurrentUser user,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        var asset = await db.RequireAsync<Asset>(id, ct);
        var holder = await db.RequireReferenceAsync<Employee>(request.HolderId, "holderId", ct);
        if (!AssetsRules.IsEligibleHolder(holder.EndDate, clock.Today))
        {
            throw new InvalidRequestException(
                "holderId",
                "Cannot assign an asset to an employee whose employment has ended."
            );
        }

        asset.Assign(holder);
        var note = request.Note ?? "";
        db.Add(
            new AssetHistoryEntry(
                asset.Id,
                AssetHistoryKind.Assigned,
                clock.Now,
                user.ActorId,
                holder.Id,
                oldValue: null,
                newValue: null,
                note
            )
        );
        activity.Record(
            ActivityAction.Assigned,
            asset,
            new ActivityDetails([new FieldChange("holder", null, holder.Name)], note)
        );
        notifier.Notify(
            holder.Id,
            NotificationKind.AssetAssigned,
            new NotificationTarget(
                nameof(Asset),
                asset.Id,
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["name"] = asset.Name,
                    ["tag"] = asset.Tag,
                }
            )
        );
        await db.SaveChangesAsync(ct);

        var response = await AssetResponse.LoadAsync(db, clock, asset.Id, ct);
        return TypedResults.Ok(response!);
    }
}
