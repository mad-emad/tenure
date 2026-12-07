using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary><c>GET /api/v1/me/payslip-preview</c>: the caller's own preview of the current month (COMP-20, COMP-37).</summary>
public static class GetMyPayslipPreview
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetMyPayslipPreview))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PayslipPreviewResponse>> Handle(
        AppDbContext db,
        CurrentUser user,
        OrgClock clock,
        CancellationToken ct
    ) => TypedResults.Ok(await PayslipPreviewResponse.LoadAsync(db, clock, user.EmployeeId, ct));
}
