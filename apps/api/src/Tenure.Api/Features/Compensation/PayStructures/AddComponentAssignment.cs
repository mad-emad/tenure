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
/// <c>POST /api/v1/pay-structures/{employeeId}/components</c>: a holder assigns an active
/// component to another person, as a flat amount or a percentage of basic salary; a person has a
/// component at most once (COMP-11, COMP-12, X-48).
/// </summary>
public static class AddComponentAssignment
{
    public sealed record Request
    {
        [Required]
        public required Guid? SalaryComponentId { get; init; }

        [Required]
        public required ComponentCalculation? Calculation { get; init; }

        /// <summary>For <c>flat</c>: more than 0, two decimals at most (X-12).</summary>
        [Range(typeof(decimal), "0.01", "9999999999.99")]
        public decimal? Amount { get; init; }

        /// <summary>For <c>percentage</c>: of basic salary, more than 0 and at most 100 (X-14).</summary>
        [Range(typeof(decimal), "0.01", "100")]
        public decimal? Percentage { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{employeeId:guid}/components", Handle)
            .WithName(nameof(AddComponentAssignment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Created<PayStructureResponse>> Handle(
        Guid employeeId,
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
        var component = await db.RequireReferenceAsync<SalaryComponent>(
            request.SalaryComponentId!.Value,
            "salaryComponentId",
            ct
        );
        if (!component.IsActive)
        {
            throw new InvalidRequestException(
                "salaryComponentId",
                "This component is switched off."
            );
        }

        var calculation = request.Calculation!.Value;
        PayStructureEdits.EnsureCalculation(calculation, request.Amount, request.Percentage);

        // The unique index on (employee, component) is the final guard (X-44).
        if (
            await db.Set<PayStructureComponent>()
                .AnyAsync(
                    a => a.EmployeeId == employeeId && a.SalaryComponentId == component.Id,
                    ct
                )
        )
        {
            throw DomainException.Taken("salaryComponentId");
        }

        db.Add(
            calculation == ComponentCalculation.Flat
                ? PayStructureComponent.Flat(employeeId, component.Id, request.Amount!.Value)
                : PayStructureComponent.OfBasicSalary(
                    employeeId,
                    component.Id,
                    request.Percentage!.Value
                )
        );
        PayStructureEdits.Record(activity, employee, $"component {component.Name} added");
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/pay-structures/{employeeId}",
            await PayStructureResponse.LoadAsync(db, access, clock, employeeId, ct)
        );
    }
}
