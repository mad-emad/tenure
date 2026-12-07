using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>
/// The loan entity's own transition and self-decision guards (LOAN-11 to LOAN-19, AUTHZ-10, D64).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class LoanTests
{
    private static readonly Guid Owner = Guid.CreateVersion7();
    private static readonly Guid Admin = Guid.CreateVersion7();
    private static readonly Guid LoanTypeId = Guid.CreateVersion7();
    private static readonly DateTimeOffset At = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 8);

    public enum LoanAction
    {
        Edit,
        Approve,
        ApproveAutomatically,
        Reject,
        MarkPaidOut,
        MarkCompleted,
    }

    [Fact]
    [Trait("Req", "LOAN-15")]
    public void Fixed_sequence_progresses_waiting_to_approved_to_paid_out_to_completed()
    {
        var loan = Waiting();

        loan.Approve(Admin, At, "Approved");
        Assert.Equal(LoanStatus.Approved, loan.Status);
        Assert.Equal(Admin, loan.DecidedBy);

        loan.MarkPaidOut(Admin, Today, noOtherAdmin: false);
        Assert.Equal(LoanStatus.PaidOut, loan.Status);
        Assert.Equal(Today, loan.PaidOutOn);

        loan.MarkCompleted(Admin, Today.AddDays(30), noOtherAdmin: false);
        Assert.Equal(LoanStatus.Completed, loan.Status);
        Assert.Equal(Today.AddDays(30), loan.CompletedOn);
    }

    [Theory]
    [Trait("Req", "LOAN-19")]
    [InlineData(LoanStatus.Waiting, LoanAction.MarkPaidOut)]
    [InlineData(LoanStatus.Waiting, LoanAction.MarkCompleted)]
    [InlineData(LoanStatus.Approved, LoanAction.Edit)]
    [InlineData(LoanStatus.Approved, LoanAction.Approve)]
    [InlineData(LoanStatus.Approved, LoanAction.Reject)]
    [InlineData(LoanStatus.Approved, LoanAction.MarkCompleted)]
    [InlineData(LoanStatus.PaidOut, LoanAction.Edit)]
    [InlineData(LoanStatus.PaidOut, LoanAction.Approve)]
    [InlineData(LoanStatus.PaidOut, LoanAction.Reject)]
    [InlineData(LoanStatus.PaidOut, LoanAction.MarkPaidOut)]
    [InlineData(LoanStatus.Completed, LoanAction.Edit)]
    [InlineData(LoanStatus.Completed, LoanAction.Approve)]
    [InlineData(LoanStatus.Completed, LoanAction.Reject)]
    [InlineData(LoanStatus.Completed, LoanAction.MarkPaidOut)]
    [InlineData(LoanStatus.Completed, LoanAction.MarkCompleted)]
    [InlineData(LoanStatus.Rejected, LoanAction.Edit)]
    [InlineData(LoanStatus.Rejected, LoanAction.Approve)]
    [InlineData(LoanStatus.Rejected, LoanAction.Reject)]
    [InlineData(LoanStatus.Rejected, LoanAction.MarkPaidOut)]
    [InlineData(LoanStatus.Rejected, LoanAction.MarkCompleted)]
    public void Disallowed_transitions_throw_state_changed(LoanStatus from, LoanAction step)
    {
        var loan = InStatus(from);

        var error = Assert.Throws<DomainException>(() =>
            Apply(loan, step, Admin, noOtherAdmin: false)
        );

        Assert.Equal(CommonErrors.StateChanged, error.Error);
        Assert.Equal(from, error.Extensions["currentStatus"]);
        Assert.Equal(from, loan.Status);
    }

    [Theory]
    [Trait("Req", "AUTHZ-10")]
    [InlineData(LoanStatus.Waiting, LoanAction.Approve)]
    [InlineData(LoanStatus.Waiting, LoanAction.Reject)]
    [InlineData(LoanStatus.Approved, LoanAction.MarkPaidOut)]
    [InlineData(LoanStatus.PaidOut, LoanAction.MarkCompleted)]
    public void The_owner_never_decides_or_progresses_a_normally_approved_loan(
        LoanStatus from,
        LoanAction step
    )
    {
        var loan = InStatus(from);

        var error = Assert.Throws<DomainException>(() =>
            Apply(loan, step, Owner, noOtherAdmin: false)
        );

        Assert.Equal(AccessErrors.CompensationOwnRequest, error.Error);
        Assert.Equal(from, loan.Status);
    }

    [Fact]
    [Trait("Req", "LOAN-17")]
    public void Sole_admin_records_payment_steps_only_when_auto_approved_and_alone()
    {
        var manual = InStatus(LoanStatus.Approved);
        Assert.Throws<DomainException>(() => manual.MarkPaidOut(Owner, Today, noOtherAdmin: true));

        var auto = Waiting();
        auto.ApproveAutomatically(At, "Approved automatically: no other approver");
        Assert.True(auto.WasApprovedAutomatically);

        // When another Admin exists, even an auto-approved loan refuses the owner.
        Assert.Throws<DomainException>(() => auto.MarkPaidOut(Owner, Today, noOtherAdmin: false));

        auto.MarkPaidOut(Owner, Today, noOtherAdmin: true);
        Assert.Equal(LoanStatus.PaidOut, auto.Status);
        auto.MarkCompleted(Owner, Today, noOtherAdmin: true);
        Assert.Equal(LoanStatus.Completed, auto.Status);
    }

    private static Loan Waiting() => new(Owner, LoanTypeId, 1_500m, "Moving costs");

    private static Loan InStatus(LoanStatus status)
    {
        var loan = Waiting();
        switch (status)
        {
            case LoanStatus.Waiting:
                return loan;
            case LoanStatus.Rejected:
                loan.Reject(Admin, At, "Over limit");
                return loan;
            case LoanStatus.Approved:
                loan.Approve(Admin, At, null);
                return loan;
            case LoanStatus.PaidOut:
                loan.Approve(Admin, At, null);
                loan.MarkPaidOut(Admin, Today, false);
                return loan;
            case LoanStatus.Completed:
                loan.Approve(Admin, At, null);
                loan.MarkPaidOut(Admin, Today, false);
                loan.MarkCompleted(Admin, Today, false);
                return loan;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, null);
        }
    }

    private static void Apply(Loan loan, LoanAction step, Guid actor, bool noOtherAdmin)
    {
        switch (step)
        {
            case LoanAction.Edit:
                loan.Edit(LoanTypeId, 2_000m, "Updated");
                break;
            case LoanAction.Approve:
                loan.Approve(actor, At, null);
                break;
            case LoanAction.ApproveAutomatically:
                loan.ApproveAutomatically(At, "Approved automatically: no other approver");
                break;
            case LoanAction.Reject:
                loan.Reject(actor, At, "No");
                break;
            case LoanAction.MarkPaidOut:
                loan.MarkPaidOut(actor, Today, noOtherAdmin);
                break;
            case LoanAction.MarkCompleted:
                loan.MarkCompleted(actor, Today, noOtherAdmin);
                break;
        }
    }
}
