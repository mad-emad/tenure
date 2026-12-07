using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// <c>PUT /api/v1/pay-structures/{employeeId}/components/{id}</c>: a holder changes the calculation
/// of one of another person's assignments. A switched-off component may stay and be changed
/// (COMP-04, COMP-11, COMP-12).
/// </summary>
public static class UpdateComponentAssignment
{
    public sealed record Request
    {
        [Required]
        public required ComponentCalculation? Calculation { get; init; }

        [Range(typeof(decimal), "0.01", "9999999999.99")]
        public decimal? Amount { get; init; }

        [Range(typeof(decimal), "0.01", "100")]
        public decimal? Percentage { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{employeeId:guid}/components/{id:guid}", Handle)
            .WithName(nameof(UpdateComponentAssignment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Ok<PayStructureResponse>> Handle(
        Guid employeeId,
        Guid id,
        Request request,
        AppDbContext db,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var (employee, _) = await PayStructureEdits.RequireEditableAsync(
            db,
            access,
            clock,
            employeeId,
            ct
        );
        var assignment = await db.Set<PayStructureComponent>()
            .SingleOrDefaultAsync(a => a.Id == id && a.EmployeeId == employeeId, ct)
            ?? throw new DomainException(CommonErrors.NotFound);
        var calculation = request.Calculation!.Value;
        PayStructureEdits.EnsureCalculation(calculation, request.Amount, request.Percentage);

        var amount = calculation == ComponentCalculation.Flat ? request.Amount : null;
        var percentage = calculation == ComponentCalculation.Percentage ? request.Percentage : null;
        if (
            assignment.Calculation != calculation
            || assignment.Amount != amount
            || assignment.Percentage != percentage
        )
        {
            var name = await db.Set<SalaryComponent>()
                .Where(c => c.Id == assignment.SalaryComponentId)
                .Select(c => c.Name)
                .SingleAsync(ct);
            assignment.Change(calculation, amount, percentage);
            PayStructureEdits.Record(activity, employee, $"component {name} changed");
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(
            await PayStructureResponse.LoadAsync(db, access, clock, employeeId, ct)
        );
    }
}
