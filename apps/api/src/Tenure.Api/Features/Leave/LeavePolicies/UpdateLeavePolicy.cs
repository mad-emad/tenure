using System.Globalization;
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
/// <c>PUT /api/v1/leave-policies/{id}</c>: an Admin edits a policy. Every balance under it is
/// computed from the policy as it now is (LEAVE-05); its type cannot change once a request or an
/// adjustment names it (409 <c>leave.policy_in_use</c>).
/// </summary>
public static class UpdateLeavePolicy
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateLeavePolicy))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PolicyResponse>> Handle(
        Guid id,
        PolicyRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var policy = await db.RequireAsync<LeavePolicy>(id, ct);
        request.Validate();
        var name = request.Name;
        if (await db.Set<LeavePolicy>().AnyAsync(p => p.Id != id && p.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        if (request.Type != policy.Type && await PolicyResponse.IsInUseAsync(db, id, ct))
        {
            throw new DomainException(LeaveErrors.PolicyInUse);
        }

        var before = Snapshot(policy);
        policy.Change(await request.ToSettingsAsync(db, ct));
        var after = Snapshot(policy);
        var changes = before
            .Where(b => !string.Equals(b.Value, after[b.Key], StringComparison.Ordinal))
            .Select(b => new FieldChange(b.Key, b.Value, after[b.Key]))
            .ToList();
        if (changes.Count > 0)
        {
            activity.Record(ActivityAction.Updated, policy, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(await PolicyResponse.LoadAsync(db, policy, ct));
    }

    // The audited fields as text, in a fixed order (ACT-01).
    private static Dictionary<string, string> Snapshot(LeavePolicy p) =>
        new(StringComparer.Ordinal)
        {
            ["name"] = p.Name,
            ["description"] = p.Description,
            ["color"] = p.Color.ToString(),
            ["type"] = p.Type.ToString(),
            ["entitlementDays"] = Text(p.EntitlementDays),
            ["accrualFrequency"] = p.AccrualFrequency?.ToString() ?? "",
            ["grantTiming"] = p.GrantTiming?.ToString() ?? "",
            ["resetFrequency"] = p.ResetFrequency?.ToString() ?? "",
            ["carryForwardDays"] = Text(p.CarryForwardDays),
            ["waitingPeriod"] = $"{p.WaitingPeriodValue} {p.WaitingPeriodUnit}",
            ["validFrom"] = p.ValidFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["validUntil"] = p.ValidUntil?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                ?? "",
            ["audience"] = $"{p.AudienceScope}: {string.Join(", ", p.AudienceIds.Order())}",
        };

    private static string Text(decimal? days) =>
        days?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";
}
