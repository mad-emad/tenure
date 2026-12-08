using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>POST /api/v1/assets/{id}/send-to-maintenance</c>: moves an Available or Assigned asset to
/// UnderMaintenance, auto-returning it first if held (02-rules/assets.md AST-23, AST-27).
/// </summary>
public static class SendAssetToMaintenance
{
    public sealed record Request
    {
        [StringLength(AssetHistoryEntry.NoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/send-to-maintenance", Handle)
            .WithName(nameof(SendAssetToMaintenance))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AssetResponse>> Handle(
        Guid id,
        Request? request,
        AppDbContext db,
        OrgClock clock,
        CurrentUser user,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var asset = await db.RequireAsync<Asset>(id, ct);
        var (previousStatus, formerHolderId) = asset.SendToMaintenance();
        await AssetTransitions.RecordStatusChangeAsync(
            db,
            clock,
            user,
            activity,
            asset,
            previousStatus,
            AssetStatus.UnderMaintenance,
            formerHolderId,
            ActivityAction.SentToMaintenance,
            request?.Note ?? "",
            ct
        );
        await db.SaveChangesAsync(ct);

        var response = await AssetResponse.LoadAsync(db, clock, asset.Id, ct);
        return TypedResults.Ok(response!);
    }
}

internal static class AssetTransitions
{
    public static async Task RecordStatusChangeAsync(
        AppDbContext db,
        OrgClock clock,
        CurrentUser user,
        IActivityLog activity,
        Asset asset,
        AssetStatus previousStatus,
        AssetStatus newStatus,
        Guid? formerHolderId,
        ActivityAction action,
        string note,
        CancellationToken ct
    )
    {
        var now = clock.Now;
        if (formerHolderId is { } former)
        {
            var formerName = await db.Set<Employee>()
                .AsNoTracking()
                .Where(e => e.Id == former)
                .Select(e => e.Name)
                .SingleOrDefaultAsync(ct);
            db.Add(
                new AssetHistoryEntry(
                    asset.Id,
                    AssetHistoryKind.Returned,
                    now,
                    user.ActorId,
                    former,
                    oldValue: null,
                    newValue: null,
                    note
                )
            );
            activity.Record(
                ActivityAction.Returned,
                asset,
                new ActivityDetails([new FieldChange("holder", formerName, null)], note)
            );
        }

        db.Add(
            new AssetHistoryEntry(
                asset.Id,
                AssetHistoryKind.StatusChanged,
                now,
                user.ActorId,
                formerHolderId,
                previousStatus.ToString(),
                newStatus.ToString(),
                note
            )
        );
        activity.Record(
            action,
            asset,
            new ActivityDetails(
                [new FieldChange("status", previousStatus.ToString(), newStatus.ToString())],
                note
            )
        );
    }
}
