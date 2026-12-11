using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Exits;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Tests.Features.Exits;

[Trait("Kind", "Unit")]
public sealed class ExitsRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Req", "EXIT-32")]
    [Trait("Req", "EXIT-20")]
    public void TabOf_and_EndReasonFor_follow_exits_rules()
    {
        Assert.Equal(ExitTab.Waiting, ExitsRules.TabOf(ExitRequestStatus.Waiting, Today, Today));
        Assert.Equal(
            ExitTab.InExitProcess,
            ExitsRules.TabOf(ExitRequestStatus.Approved, Today, Today)
        );
        Assert.Equal(
            ExitTab.InExitProcess,
            ExitsRules.TabOf(ExitRequestStatus.Approved, new DateOnly(2026, 12, 31), Today)
        );
        Assert.Equal(
            ExitTab.Exited,
            ExitsRules.TabOf(
                ExitRequestStatus.Approved,
                new DateOnly(2026, 12, 31),
                new DateOnly(2027, 1, 1)
            )
        );
        Assert.Equal(ExitTab.Rejected, ExitsRules.TabOf(ExitRequestStatus.Rejected, Today, Today));

        Assert.Equal(EmploymentEndReason.Resigned, ExitsRules.EndReasonFor(ExitKind.Resignation));
        Assert.Equal(EmploymentEndReason.Terminated, ExitsRules.EndReasonFor(ExitKind.Termination));
    }

    [Fact]
    [Trait("Req", "EXIT-03")]
    public void ValidateLastWorkingDate_enforces_today_365_days_and_joining_date()
    {
        var joining = Today.AddDays(5);
        Assert.Throws<InvalidRequestException>(() =>
            ExitsRules.ValidateLastWorkingDate(Today.AddDays(-1), Today.AddDays(-30), Today)
        );
        Assert.Throws<InvalidRequestException>(() =>
            ExitsRules.ValidateLastWorkingDate(Today.AddDays(366), Today.AddDays(-30), Today)
        );
        Assert.Throws<InvalidRequestException>(() =>
            ExitsRules.ValidateLastWorkingDate(Today.AddDays(2), joining, Today)
        );

        ExitsRules.ValidateLastWorkingDate(Today, Today.AddDays(-10), Today);
        ExitsRules.ValidateLastWorkingDate(Today.AddDays(365), Today.AddDays(-10), Today);
        ExitsRules.ValidateLastWorkingDate(joining, joining, Today);
    }

    [Fact]
    [Trait("Req", "EXIT-10")]
    [Trait("Req", "EXIT-11")]
    [Trait("Req", "EXIT-12")]
    [Trait("Req", "AUTHZ-10")]
    public void ExitRequest_blocks_self_and_filer_decisions_past_last_day_and_terminal_edits()
    {
        var employeeId = Guid.NewGuid();
        var filerId = Guid.NewGuid();
        var deciderId = Guid.NewGuid();
        var exit = new ExitRequest(
            employeeId,
            filerId,
            ExitKind.Termination,
            new DateOnly(2026, 12, 31),
            "Restructuring",
            discussedWithEmployee: true
        );

        // Leaver and filer cannot decide (AUTHZ-10 / EXIT-10).
        var selfErr = Assert.Throws<DomainException>(() =>
            exit.Approve(employeeId, Now, Today, null)
        );
        Assert.Equal(AccessErrors.ExitsOwnRequest, selfErr.Error);
        var filerErr = Assert.Throws<DomainException>(() => exit.Reject(filerId, Now, "No"));
        Assert.Equal(AccessErrors.ExitsOwnRequest, filerErr.Error);

        // Approval after the last working day fails with 422 exits.last_day_passed (EXIT-11).
        var pastErr = Assert.Throws<DomainException>(() =>
            exit.Approve(deciderId, Now, new DateOnly(2027, 1, 1), null)
        );
        Assert.Equal(ExitsErrors.LastDayPassed, pastErr.Error);

        // Approval on or before last working day succeeds, and subsequent edits/decisions fail with 409.
        exit.Approve(deciderId, Now, new DateOnly(2026, 12, 8), "Approved.");
        Assert.Equal(ExitRequestStatus.Approved, exit.Status);
        Assert.Equal(deciderId, exit.DecidedBy);

        var editAfterApprove = Assert.Throws<DomainException>(() =>
            exit.Edit(new DateOnly(2027, 1, 10), "New reason", true)
        );
        Assert.Equal(CommonErrors.StateChanged, editAfterApprove.Error);
        var rejectAfterApprove = Assert.Throws<DomainException>(() =>
            exit.Reject(deciderId, Now, "Too late")
        );
        Assert.Equal(CommonErrors.StateChanged, rejectAfterApprove.Error);
    }
}
