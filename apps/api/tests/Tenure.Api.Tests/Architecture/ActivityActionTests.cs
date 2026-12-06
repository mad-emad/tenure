using System.Text.RegularExpressions;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The audit trail's action names (02-rules/dashboard-and-activity.md ACT-01, ACT-06). The names
/// the rules chapters write are authoritative; every other member keeps its derived
/// <c>&lt;entity&gt;.&lt;verb&gt;</c> name.
/// </summary>
public sealed partial class ActivityActionTests
{
    // Every member in declaration order with the name it gives when recorded on an entity of
    // type "Entity". An explicit name (ActionNameAttribute) ignores the entity.
    private static readonly string[] PinnedNames =
    [
        "Created entity.created",
        "Updated entity.updated",
        "Deleted entity.deleted",
        "Exported entity.exported",
        "Imported entity.imported",
        "SignedIn entity.signed-in",
        "SignedOut entity.signed-out",
        "PasswordChanged entity.password-changed",
        "PasswordReset entity.password-reset",
        "InvitationIssued entity.invitation-issued",
        "InvitationAccepted employee.activated",
        "PasswordResetLinkIssued entity.password-reset-link-issued",
        "InvitationCancelled entity.invitation-cancelled",
        "AccessSuspended entity.access-suspended",
        "AccessRestored entity.access-restored",
        "EmploymentEnded entity.employment-ended",
        "Reactivated entity.reactivated",
        "AccountKindChanged entity.account-kind-changed",
        "CompensationPermissionGranted entity.compensation-permission-granted",
        "CompensationPermissionRevoked entity.compensation-permission-revoked",
        "Approved entity.approved",
        "Rejected entity.rejected",
        "Cancelled entity.cancelled",
        "Withdrawn entity.withdrawn",
        "ResignationWithdrawn resignation.withdrawn",
        "AutoApproved approval.auto-approved",
        "Verified entity.verified",
        "Paid entity.paid",
        "PaidOut entity.paid-out",
        "Completed entity.completed",
        "CheckedIn entity.checked-in",
        "CheckedOut entity.checked-out",
        "FullDayMarked entity.full-day-marked",
        "ShiftChanged entity.shift-changed",
        "CompensationUpdated compensation.updated",
        "ExpenseApproved expense.approved",
        "BalanceAdjusted entity.balance-adjusted",
        "Assigned entity.assigned",
        "Returned entity.returned",
        "StatusChanged entity.status-changed",
        "ConditionChanged entity.condition-changed",
        "SentToMaintenance entity.sent-to-maintenance",
        "BackFromMaintenance entity.back-from-maintenance",
        "Disposed entity.disposed",
        "MarkedLost entity.marked-lost",
        "Released entity.released",
        "Accepted entity.accepted",
        "Declined entity.declined",
        "FeedbackRecorded entity.feedback-recorded",
        "Hired entity.hired",
        "Liked entity.liked",
        "Unliked entity.unliked",
    ];

    // Every action the specification names, with the member and entity that produce it. The
    // rules chapters name all but resignation.withdrawn, which is in 09-demo.md SEED-62.
    public static TheoryData<string, string, ActivityAction> NamedInTheSpecification =>
        new()
        {
            { "approval.auto-approved", nameof(LeaveRequest), ActivityAction.AutoApproved },
            { "asset.returned", nameof(Asset), ActivityAction.Returned },
            { "compensation.updated", nameof(PayStructure), ActivityAction.CompensationUpdated },
            { "employee.activated", nameof(Employee), ActivityAction.InvitationAccepted },
            { "employee.employment-ended", nameof(Employee), ActivityAction.EmploymentEnded },
            {
                "employee.password-reset-link-issued",
                nameof(Employee),
                ActivityAction.PasswordResetLinkIssued
            },
            { "expense.approved", nameof(ExpenseRequest), ActivityAction.ExpenseApproved },
            { "loan-type.deleted", nameof(LoanType), ActivityAction.Deleted },
            { "resignation.withdrawn", nameof(ExitRequest), ActivityAction.ResignationWithdrawn },
        };

    [Fact]
    [Trait("Req", "ACT-06")]
    public void Every_action_gives_its_pinned_name()
    {
        var actual = Enum.GetValues<ActivityAction>()
            .Select(action => $"{action} {ActivityLog.ActionCode("Entity", action)}");

        Assert.Equal(PinnedNames, actual, StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(NamedInTheSpecification))]
    [Trait("Req", "ACT-01")]
    public void The_action_gives_the_name_the_specification_uses(
        string name,
        string entityType,
        ActivityAction action
    ) => Assert.Equal(name, ActivityLog.ActionCode(entityType, action));

    [Fact]
    [Trait("Req", "ACT-01")]
    public void Every_action_name_in_the_rules_chapters_is_produced()
    {
        var produced = NamedInTheSpecification
            .Select(row => row.Data.Item1)
            .ToHashSet(StringComparer.Ordinal);
        var named = Directory
            .EnumerateFiles(Path.Combine(RepositoryPaths.Root, "docs", "spec", "02-rules"), "*.md")
            .SelectMany(file => DottedName().Matches(File.ReadAllText(file)))
            .Select(match => match.Groups["name"].Value)
            .ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(named);
        Assert.Empty(named.Except(produced, StringComparer.Ordinal));
    }

    // A lower-case dotted name in backticks or double quotes, as the rules chapters write actions.
    [GeneratedRegex(
        @"[`""](?<name>[a-z]+(?:-[a-z]+)*\.[a-z]+(?:-[a-z]+)*)[`""]",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex DottedName();
}
