using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Tests.Features.Expenses;

[Trait("Kind", "Unit")]
public sealed class ExpenseRequestTests
{
    private static readonly DateTimeOffset At = new(2026, 4, 2, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Only_waiting_request_can_be_edited_or_decided_and_only_once()
    {
        var request = new ExpenseRequest(Guid.NewGuid(), "Trip");
        var decider = Guid.NewGuid();
        request.Retitle("Client visit");
        request.Approve(decider, At, "Approved");
        Assert.Equal(
            (ExpenseRequestStatus.Approved, decider, At, "Approved"),
            (request.Status, request.DecidedBy, request.DecidedAt, request.DecisionNote)
        );
        Assert.Throws<DomainException>(() => request.Retitle("Change"));
        Assert.Throws<DomainException>(() => request.Approve(decider, At, null));
        Assert.Throws<DomainException>(() => request.Reject(decider, At, "Too late"));
        request.MarkPaid(decider, At);
        Assert.Equal(
            (ExpenseRequestStatus.Paid, decider, At),
            (request.Status, request.PaidBy, request.PaidAt)
        );
        Assert.Throws<DomainException>(() => request.MarkPaid(decider, At.AddMinutes(1)));
        Assert.Equal(At, request.PaidAt);
    }

    [Fact]
    public void Rejection_is_final_and_nobody_decides_their_own_expense()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var request = new ExpenseRequest(owner, "Trip");
        Assert.Throws<DomainException>(() => request.Approve(owner, At, null));
        Assert.Throws<DomainException>(() => request.Reject(owner, At, "No"));
        Assert.Throws<DomainException>(() => request.MarkPaid(other, At));
        request.Reject(other, At, "Duplicate");
        Assert.Equal(
            (ExpenseRequestStatus.Rejected, "Duplicate"),
            (request.Status, request.DecisionNote)
        );
        Assert.Throws<DomainException>(() => request.MarkPaid(other, At));
        Assert.Throws<DomainException>(() => request.Approve(other, At, null));
    }

    [Fact]
    public void Automatic_steps_record_the_instant_without_a_person()
    {
        var request = new ExpenseRequest(Guid.NewGuid(), "Trip");
        Assert.Throws<DomainException>(() => request.MarkPaidAutomatically(At));
        request.ApproveAutomatically(At, "No other approver");
        Assert.Null(request.DecidedBy);
        Assert.Equal(At, request.DecidedAt);
        Assert.Throws<DomainException>(() => request.MarkPaid(request.EmployeeId, At));
        request.MarkPaidAutomatically(At);
        Assert.Null(request.PaidBy);
        Assert.Equal(At, request.PaidAt);
    }
}
