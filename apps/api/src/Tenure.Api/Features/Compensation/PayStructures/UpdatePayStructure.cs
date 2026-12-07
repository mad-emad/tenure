using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// <c>PUT /api/v1/pay-structures/{employeeId}</c>: a holder of the compensation permission sets
/// another person's basic salary and payment method; it applies at once and keeps no past figure
/// (COMP-10, COMP-12, COMP-13, X-48).
/// </summary>
public static class UpdatePayStructure
{
    public sealed record Request
    {
        /// <summary>Monthly, at least 0.00 (zero means not set yet), two decimals at most (COMP-10).</summary>
        [Required, Range(typeof(decimal), "0", "9999999999.99")]
        public required decimal? BasicSalary { get; init; }

        [Required]
        public required PaymentMethod? PaymentMethod { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{employeeId:guid}", Handle)
            .WithName(nameof(UpdatePayStructure))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Ok<PayStructureResponse>> Handle(
        Guid employeeId,
        Request request,
        AppDbContext db,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var (employee, structure) = await PayStructureEdits.RequireEditableAsync(
            db,
            access,
            clock,
            employeeId,
            ct
        );
        var basicSalary = request.BasicSalary!.Value;
        var paymentMethod = request.PaymentMethod!.Value;
        if (!CompensationRules.HasAtMostTwoDecimals(basicSalary))
        {
            throw new InvalidRequestException("basicSalary", "Use at most two decimals.");
        }

        List<string> changed = [];
        if (structure.BasicSalary != basicSalary)
        {
            changed.Add("basic salary");
        }

        if (structure.PaymentMethod != paymentMethod)
        {
            changed.Add("payment method");
        }

        if (changed.Count > 0)
        {
            structure.Change(basicSalary, paymentMethod);
            PayStructureEdits.Record(activity, employee, [.. changed]);
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(
            await PayStructureResponse.LoadAsync(db, access, clock, employeeId, ct)
        );
    }
}
