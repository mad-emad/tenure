using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Exits;

/// <summary>Server-computed tabs of the Admin exit list (02-rules/exits.md EXIT-32).</summary>
public enum ExitTab
{
    Waiting,
    InExitProcess,
    Exited,
    Rejected,
}

/// <summary>Pure calculations and limits for Exits (02-rules/exits.md, API-09).</summary>
public static class ExitsRules
{
    public const int MaxAttachments = 5;
    public const int MaxDaysAhead = 365;
    public const string AutoApprovalNote = "Approved automatically (no other approver).";

    /// <summary>Derives the Admin exit list tab from status and last working day (EXIT-32).</summary>
    public static ExitTab TabOf(
        ExitRequestStatus status,
        DateOnly lastWorkingDate,
        DateOnly today
    ) =>
        status switch
        {
            ExitRequestStatus.Waiting => ExitTab.Waiting,
            ExitRequestStatus.Rejected => ExitTab.Rejected,
            ExitRequestStatus.Approved when lastWorkingDate >= today => ExitTab.InExitProcess,
            _ => ExitTab.Exited,
        };

    /// <summary>Maps an exit request kind to the employee end reason applied on approval (EXIT-20).</summary>
    public static EmploymentEndReason EndReasonFor(ExitKind kind) =>
        kind == ExitKind.Resignation
            ? EmploymentEndReason.Resigned
            : EmploymentEndReason.Terminated;

    /// <summary>EXIT-03: today &lt;= last working day &lt;= today + 365 and &gt;= joining date.</summary>
    public static bool IsValidLastWorkingDate(
        DateOnly lastWorkingDate,
        DateOnly joiningDate,
        DateOnly today
    ) =>
        lastWorkingDate >= today
        && lastWorkingDate <= today.AddDays(MaxDaysAhead)
        && lastWorkingDate >= joiningDate;

    /// <summary>Throws a validation error naming <c>lastWorkingDate</c> when EXIT-03 fails.</summary>
    public static void ValidateLastWorkingDate(
        DateOnly lastWorkingDate,
        DateOnly joiningDate,
        DateOnly today
    )
    {
        if (lastWorkingDate < today)
        {
            throw new InvalidRequestException(
                "lastWorkingDate",
                "The last working day must be today or later."
            );
        }

        if (lastWorkingDate > today.AddDays(MaxDaysAhead))
        {
            throw new InvalidRequestException(
                "lastWorkingDate",
                $"The last working day must be within {MaxDaysAhead} days from today."
            );
        }

        if (lastWorkingDate < joiningDate)
        {
            throw new InvalidRequestException(
                "lastWorkingDate",
                "The last working day must be on or after the employee's joining date."
            );
        }
    }

    /// <summary>EXIT-11: approval is allowed only while the last working day is today or later.</summary>
    public static bool CanApproveOnDate(DateOnly lastWorkingDate, DateOnly today) =>
        lastWorkingDate >= today;
}
