using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.People;

/// <summary>The People codes of the catalogue (05-architecture.md §3.5).</summary>
public static class PeopleErrors
{
    public static readonly ErrorCode HierarchyCycle = ErrorCode.Rule(
        "people.hierarchy_cycle",
        "This reporting manager would create a loop in the reporting line."
    );

    public static readonly ErrorCode ManagerEnded = ErrorCode.Rule(
        "people.manager_ended",
        "This person's employment has ended, so they cannot be a reporting manager."
    );

    public static readonly ErrorCode HasHistory = ErrorCode.Conflict(
        "people.has_history",
        "This person already has records. End their employment instead."
    );

    public static readonly ErrorCode JoiningDateAfterRecords = ErrorCode.Rule(
        "people.joining_date_after_records",
        "This person has records dated before the new joining date."
    );

    public static readonly ErrorCode RecordsAfterEndDate = ErrorCode.Rule(
        "people.records_after_end_date",
        "This person has check-ins dated after the end date."
    );

    public static readonly ErrorCode LastAdmin = ErrorCode.Conflict(
        "people.last_admin",
        "The organization needs at least one Admin who can sign in."
    );

    public static readonly ErrorCode LastCompensationHolder = ErrorCode.Conflict(
        "people.last_compensation_holder",
        "The organization needs at least one Admin who holds the compensation permission."
    );
}
