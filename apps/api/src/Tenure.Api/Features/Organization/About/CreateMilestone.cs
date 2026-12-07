using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary><c>POST /api/v1/about/milestones</c>: an Admin adds a milestone (ORG-40, ORG-42).</summary>
public static class CreateMilestone
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/milestones", Handle)
            .WithName(nameof(CreateMilestone))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<MilestoneResponse>> Handle(
        MilestoneRequest request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        request.EnsureYearAllowed(clock.Today);
        var milestone = new Milestone(request.Year, request.Title, request.Description ?? "");
        db.Add(milestone);
        activity.Record(ActivityAction.Created, milestone);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created(
            $"/api/v1/about/milestones/{milestone.Id}",
            MilestoneResponse.From(milestone, null)
        );
    }
}
