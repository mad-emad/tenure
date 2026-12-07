using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary><c>PUT /api/v1/about/milestones/{id}</c>: an Admin edits a milestone (ORG-42).</summary>
public static class UpdateMilestone
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/milestones/{id:guid}", Handle)
            .WithName(nameof(UpdateMilestone))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<MilestoneResponse>> Handle(
        Guid id,
        MilestoneRequest request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var milestone = await db.RequireAsync<Milestone>(id, ct);
        request.EnsureYearAllowed(clock.Today);
        var description = request.Description ?? "";

        List<FieldChange> changes = [];
        if (milestone.Year != request.Year)
        {
            changes.Add(
                new FieldChange(
                    "year",
                    milestone.Year.ToString(CultureInfo.InvariantCulture),
                    request.Year.ToString(CultureInfo.InvariantCulture)
                )
            );
        }

        if (!string.Equals(milestone.Title, request.Title, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("title", milestone.Title, request.Title));
        }

        if (!string.Equals(milestone.Description, description, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("description", milestone.Description, description));
        }

        if (changes.Count > 0)
        {
            milestone.Change(request.Year, request.Title, description);
            activity.Record(ActivityAction.Updated, milestone, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        var image = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.MilestoneImage && f.OwnerId == id)
            .Select(f => (Guid?)f.Id)
            .FirstOrDefaultAsync(ct);
        return TypedResults.Ok(MilestoneResponse.From(milestone, image));
    }
}
