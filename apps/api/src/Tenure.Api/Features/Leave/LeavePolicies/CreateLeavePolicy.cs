using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.LeavePolicies;

/// <summary>
/// <c>POST /api/v1/leave-policies</c>: an Admin adds a leave policy whose name is not yet used,
/// ignoring letter case (02-rules/leave.md LEAVE-01 to LEAVE-04, LEAVE-10).
/// </summary>
public static class CreateLeavePolicy
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateLeavePolicy))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<PolicyResponse>> Handle(
        PolicyRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        request.Validate();
        var name = request.Name;
        // The column's collation makes this comparison case-insensitive, like the unique index.
        if (await db.Set<LeavePolicy>().AnyAsync(p => p.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var policy = LeavePolicy.Create(await request.ToSettingsAsync(db, ct));
        db.Add(policy);
        activity.Record(ActivityAction.Created, policy);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/leave-policies/{policy.Id}",
            await PolicyResponse.LoadAsync(db, policy, ct)
        );
    }
}
