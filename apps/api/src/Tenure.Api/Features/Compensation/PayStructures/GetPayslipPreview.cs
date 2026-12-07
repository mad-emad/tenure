using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// <c>GET /api/v1/pay-structures/{employeeId}/payslip-preview</c>: anyone's preview of the current
/// month, for holders of the compensation permission (COMP-37).
/// </summary>
public static class GetPayslipPreview
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{employeeId:guid}/payslip-preview", Handle)
            .WithName(nameof(GetPayslipPreview))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Ok<PayslipPreviewResponse>> Handle(
        Guid employeeId,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    ) => TypedResults.Ok(await PayslipPreviewResponse.LoadAsync(db, clock, employeeId, ct));
}
