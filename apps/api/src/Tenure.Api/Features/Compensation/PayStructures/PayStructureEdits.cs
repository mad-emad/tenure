using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// The checks and the audit event every change to a pay structure shares (COMP-12 to COMP-14,
/// X-48), in the order of 04-security.md AUTHZ-05: the person (404), not one's own record (403
/// <c>people.self_change</c>), then employment not ended (409).
/// </summary>
internal static class PayStructureEdits
{
    public static async Task<(Employee Employee, PayStructure Structure)> RequireEditableAsync(
        AppDbContext db,
        Access access,
        OrgClock clock,
        Guid employeeId,
        CancellationToken ct
    )
    {
        var employee = await db.RequireAsync<Employee>(employeeId, ct);
        access.EnsureNotSelf(employeeId);
        if (employee.EndDate is { } end && end < clock.Today)
        {
            throw DomainException.StateChanged(LifecycleState.Ended);
        }

        var structure = await db.Set<PayStructure>()
            .SingleAsync(p => p.EmployeeId == employeeId, ct);
        return (employee, structure);
    }

    /// <summary>
    /// Records <c>compensation.updated</c> on the employee, naming what changed and never an
    /// amount, percentage or previous value (COMP-14, ACT-05, ACT-07).
    /// </summary>
    public static void Record(IActivityLog activity, Employee employee, params string[] changed) =>
        activity.Record(
            ActivityAction.CompensationUpdated,
            employee,
            new ActivityDetails([
                .. changed.Select(field => new FieldChange(field, null, null, true)),
            ])
        );

    /// <summary>
    /// The calculation of an assignment: a flat amount or a percentage, two decimals at most
    /// (COMP-11, X-12, X-14). The ranges are checked by the request's annotations.
    /// </summary>
    public static void EnsureCalculation(
        ComponentCalculation calculation,
        decimal? amount,
        decimal? percentage
    )
    {
        var (field, value) =
            calculation == ComponentCalculation.Flat
                ? ("amount", amount)
                : ("percentage", percentage);
        if (value is not { } given)
        {
            throw new InvalidRequestException(field, $"Enter the {field}.");
        }

        if (!CompensationRules.HasAtMostTwoDecimals(given))
        {
            throw new InvalidRequestException(field, "Use at most two decimals.");
        }
    }
}
