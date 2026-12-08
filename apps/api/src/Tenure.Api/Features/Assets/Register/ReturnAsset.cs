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
/// <c>POST /api/v1/assets/{id}/return</c>: returns an Assigned asset to Available, optionally
/// updating its condition and recording a Returned (and ConditionChanged if changed) entry
/// (02-rules/assets.md AST-22, AST-27).
/// </summary>
public static class ReturnAsset
{
    public sealed record Request
    {
        public AssetCondition? Condition { get; init; }

        [StringLength(AssetHistoryEntry.NoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/return", Handle)
            .WithName(nameof(ReturnAsset))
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
        var (formerHolderId, previousCondition) = asset.Return(request?.Condition);
        var formerName = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.Id == formerHolderId)
            .Select(e => e.Name)
            .SingleOrDefaultAsync(ct);

        var note = request?.Note ?? "";
        var now = clock.Now;
        db.Add(
            new AssetHistoryEntry(
                asset.Id,
                AssetHistoryKind.Returned,
                now,
                user.ActorId,
                formerHolderId,
                oldValue: null,
                newValue: null,
                note
            )
        );
        List<FieldChange> changes = [new("holder", formerName, null)];
        if (asset.Condition != previousCondition)
        {
            db.Add(
                new AssetHistoryEntry(
                    asset.Id,
                    AssetHistoryKind.ConditionChanged,
                    now,
                    user.ActorId,
                    holderId: null,
                    previousCondition.ToString(),
                    asset.Condition.ToString(),
                    note: ""
                )
            );
            changes.Add(
                new FieldChange(
                    "condition",
                    previousCondition.ToString(),
                    asset.Condition.ToString()
                )
            );
        }

        activity.Record(ActivityAction.Returned, asset, new ActivityDetails(changes, note));
        await db.SaveChangesAsync(ct);

        var response = await AssetResponse.LoadAsync(db, clock, asset.Id, ct);
        return TypedResults.Ok(response!);
    }
}
