using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// The correction's own transition guards, which hold even when a handler skips the access
/// service (04-security.md AUTHZ-10): only a Waiting correction is decided, and never by its
/// requester. The other request entities have the same guards.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class AttendanceCorrectionTests
{
    private static readonly Guid Requester = Guid.CreateVersion7();
    private static readonly Guid Manager = Guid.CreateVersion7();
    private static readonly DateTimeOffset At = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    public enum Decision
    {
        Approve,
        ApproveAutomatically,
        Reject,
    }

    [Theory]
    [Trait("Req", "ATT-54")]
    [InlineData(Decision.Approve, AttendanceCorrectionStatus.Approved)]
    [InlineData(Decision.ApproveAutomatically, AttendanceCorrectionStatus.Approved)]
    [InlineData(Decision.Reject, AttendanceCorrectionStatus.Rejected)]
    public void A_waiting_correction_is_decided(
        Decision decision,
        AttendanceCorrectionStatus status
    )
    {
        var correction = Waiting();

        Decide(correction, decision, Manager);

        Assert.Equal(status, correction.Status);
        Assert.Equal(At, correction.DecidedAt);
        Assert.Equal(
            decision == Decision.ApproveAutomatically ? null : Manager,
            correction.DecidedBy
        );
    }

    [Theory]
    [Trait("Req", "AUTHZ-10")]
    [InlineData(Decision.Approve, Decision.Approve)]
    [InlineData(Decision.Approve, Decision.Reject)]
    [InlineData(Decision.Approve, Decision.ApproveAutomatically)]
    [InlineData(Decision.Reject, Decision.Approve)]
    [InlineData(Decision.Reject, Decision.Reject)]
    [InlineData(Decision.Reject, Decision.ApproveAutomatically)]
    [InlineData(Decision.ApproveAutomatically, Decision.Approve)]
    [InlineData(Decision.ApproveAutomatically, Decision.Reject)]
    [InlineData(Decision.ApproveAutomatically, Decision.ApproveAutomatically)]
    public void A_decided_correction_is_never_decided_again(Decision first, Decision second)
    {
        var correction = Waiting();
        Decide(correction, first, Manager);
        var status = correction.Status;
        var decidedBy = correction.DecidedBy;

        var error = Assert.Throws<DomainException>(() => Decide(correction, second, Manager));

        Assert.Equal(CommonErrors.StateChanged, error.Error);
        Assert.Equal(status, error.Extensions["currentStatus"]);
        Assert.Equal(status, correction.Status);
        Assert.Equal(decidedBy, correction.DecidedBy);
    }

    [Theory]
    [Trait("Req", "AUTHZ-10")]
    [InlineData(Decision.Approve)]
    [InlineData(Decision.Reject)]
    public void The_requester_never_decides_their_own_correction(Decision decision)
    {
        var correction = Waiting();

        var error = Assert.Throws<DomainException>(() => Decide(correction, decision, Requester));

        Assert.Equal(AccessErrors.AttendanceOwnRequest, error.Error);
        Assert.Equal(AttendanceCorrectionStatus.Waiting, correction.Status);
        Assert.Null(correction.DecidedAt);
    }

    private static AttendanceCorrection Waiting() =>
        new(
            Requester,
            new DateOnly(2026, 12, 7),
            "Forgot to check out",
            new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 7, 17, 0, 0, TimeSpan.Zero)
        );

    private static void Decide(AttendanceCorrection correction, Decision decision, Guid decider)
    {
        switch (decision)
        {
            case Decision.Approve:
                correction.Approve(decider, At, null);
                break;
            case Decision.ApproveAutomatically:
                correction.ApproveAutomatically(At, "Approved automatically: no other approver");
                break;
            case Decision.Reject:
                correction.Reject(decider, At, "Times do not match the badge log");
                break;
        }
    }
}
