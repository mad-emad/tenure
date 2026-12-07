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
/// <c>DELETE /api/v1/leave-policies/{id}</c>: an Admin deletes a policy no request (in any status)
/// and no adjustment names; one in use is retired with a valid-until date instead (LEAVE-06, X-32).
/// </summary>
public static class DeleteLeavePolicy
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteLeavePolicy))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var policy = await db.RequireAsync<LeavePolicy>(id, ct);
        var references = EntityReferences.Of(
            (
                nameof(LeaveRequest),
                await db.Set<LeaveRequest>().CountAsync(r => r.LeavePolicyId == id, ct)
            ),
            (
                nameof(LeaveBalanceAdjustment),
                await db.Set<LeaveBalanceAdjustment>().CountAsync(a => a.LeavePolicyId == id, ct)
            )
        );
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.Remove(policy);
        activity.Record(ActivityAction.Deleted, policy);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
