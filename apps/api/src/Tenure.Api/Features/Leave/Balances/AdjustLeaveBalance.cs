using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Balances;

public static class AdjustLeaveBalance
{
    public sealed record Request
    {
        [Required, Range(-366, 366)]
        public required decimal? BalanceDays { get; init; }

        public DateOnly? EffectiveOn { get; init; }

        [Required, StringLength(LeaveBalanceAdjustment.ReasonMaxLength)]
        public required string Reason
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}/{leavePolicyId:guid}", Handle)
            .WithName(nameof(AdjustLeaveBalance))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<LeavePolicyBalance>> Handle(
        Guid id,
        Guid leavePolicyId,
        Request input,
        AppDbContext db,
        IWorkCalendar calendar,
        Access access,
        RowLocks locks,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await locks.LockAsync<Employee>(id, ct);
        await db.RequireAsync<Employee>(id, ct);
        var policy = await db.RequireAsync<LeavePolicy>(leavePolicyId, ct);
        access.EnsureNotSelf(id);

        var today = clock.Today;
        var effective = input.EffectiveOn ?? today;
        Validate(input.BalanceDays!.Value, effective, today);
        var leave = await PersonLeave.LoadAsync(db, calendar, id, ct);
        var terms = PolicyTerms.Of(policy)
            ?? throw new InvalidRequestException(
                "leavePolicyId",
                "Unpaid leave has no balance to adjust."
            );
        if (LeaveBalances.InScope([policy], leave.Person).Count == 0)
        {
            throw new InvalidRequestException(
                "leavePolicyId",
                "This policy does not apply to the person."
            );
        }

        await SaveAdjustmentAsync(db, leave, policy, terms, effective, input, activity, ct);
        await transaction.CommitAsync(ct);
        var updated = await PersonLeave.LoadAsync(db, calendar, id, ct);
        return TypedResults.Ok(LeaveBalances.For(updated, [policy], today)[0]);
    }

    private static void Validate(decimal balance, DateOnly effective, DateOnly today)
    {
        if (!LeaveRules.HasAtMostTwoDecimals(balance))
        {
            throw new InvalidRequestException("balanceDays", "Use at most two decimals.");
        }

        if (effective.Year != today.Year || effective > today)
        {
            throw new InvalidRequestException(
                "effectiveOn",
                "Choose a date in the current leave year through today."
            );
        }
    }

    private static async Task SaveAdjustmentAsync(
        AppDbContext db,
        PersonLeave leave,
        LeavePolicy policy,
        PolicyTerms terms,
        DateOnly effective,
        Request input,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var statement = new BalanceStatement(input.BalanceDays!.Value, effective);
        var days = leave.LiveDays(policy.Id);
        decimal Calculate(BalanceStatement? adjustment) =>
            LeaveRules.BalanceAt(
                LeaveRules.Ledger(
                    terms,
                    leave.Person.Employment,
                    adjustment,
                    days,
                    effective,
                    withWaiting: false
                ),
                effective
            );
        var before = Calculate(leave.Statement(policy.Id));
        var after = Calculate(statement);
        var current = await db.Set<LeaveBalanceAdjustment>()
            .SingleOrDefaultAsync(
                row => row.EmployeeId == leave.Person.Id && row.LeavePolicyId == policy.Id,
                ct
            );
        var details = new ActivityDetails(
            [
                new FieldChange(
                    "balanceDays",
                    FormattableString.Invariant($"{before:0.00}"),
                    FormattableString.Invariant($"{after:0.00}")
                ),
                new FieldChange(
                    "effectiveOn",
                    FormattableString.Invariant($"{current?.EffectiveOn:yyyy-MM-dd}"),
                    FormattableString.Invariant($"{effective:yyyy-MM-dd}")
                ),
                new FieldChange("reason", current?.Reason, input.Reason),
            ],
            input.Reason
        );
        if (current is null)
        {
            current = new LeaveBalanceAdjustment(
                leave.Person.Id,
                policy.Id,
                statement.Balance,
                effective,
                input.Reason
            );
            db.Add(current);
        }
        else
        {
            current.Change(statement.Balance, effective, input.Reason);
        }

        activity.Record(ActivityAction.BalanceAdjusted, current, details);
        await db.SaveChangesAsync(ct);
    }
}
